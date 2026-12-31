using Milvasoft.Components.Rest.Enums;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Exceptions;
using Milvasoft.Interception.Interceptors.ActivityScope;
using Milvasoft.Middlewares.ExceptionHandling;
using Npgsql;
using Storeasy.Application.Utils.Constants;
using Storeasy.Domain;
using Storeasy.Domain.JsonModels;

namespace Storeasy.Api.Utils;

/// <summary>
/// What this application decides about an exception that escapes the pipeline: the status code and the message of the answer, and the log
/// entry. The exception handling of Milvasoft.Middlewares (see <c>AddExceptionHandling</c>) calls it.
/// </summary>
public static class ExceptionHandlingRules
{
    private static readonly string _emptyExceptionMessage = new MilvaUserFriendlyException().Message;

    // The answers of the endpoints marked [MilvaIdempotent] about their key carry only the translated text, not its message key.
    private static readonly string[] _keylessMessages = [MessageKey.InvalidIdempotencyKey, MessageKey.IdempotencyKeyReused, MessageKey.RequestInProgress];

    /// <summary>
    /// Resolves the status code and the message key <paramref name="exception"/> is answered with.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="exception"></param>
    /// <returns></returns>
    public static ExceptionMapping Resolve(HttpContext context, Exception exception)
    {
        context.Items[nameof(Exception)] = exception;

        if (exception is MilvaUserFriendlyException userFriendlyException)
            return ResolveUserFriendly(context, userFriendlyException);

        // Never null: the default rules would answer a BadHttpRequestException with its own status code.
        return FindPostgresException(exception) is { } postgresException
            ? ResolvePostgres(postgresException)
            : new ExceptionMapping(StatusCodes.Status500InternalServerError);
    }

    /// <summary>
    /// Writes the envelope of a failed request.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="response"></param>
    /// <returns></returns>
    public static Task WriteResponseAsync(HttpContext context, Response response)
    {
        foreach (var message in response.Messages.Where(m => _keylessMessages.Contains(m.Key)))
            message.Key = string.Empty;

        return context.Response.WriteAsJsonAsync(response);
    }

    /// <summary>
    /// Logs the exceptions that are not the caller's fault (500) with the request. Business failures and constraint violations are not logged.
    /// </summary>
    /// <param name="log"></param>
    public static void WriteLog(ExceptionLogContext log)
    {
        if (log.Exception is MilvaUserFriendlyException || log.Mapping.StatusCode < StatusCodes.Status500InternalServerError || !log.Logger.IsEnabled(LogLevel.Error))
            return;

        var exception = FindPostgresException(log.Exception) ?? log.Exception;
        var request = log.HttpContext.Request;

        var requestInfo = new RequestInfo
        {
            Method = request.Method,
            Headers = log.Headers,
            ContentLength = request.ContentLength ?? 0,
            AbsoluteUri = string.Concat(request.Scheme,
                                        GlobalConstant.UrlStartSegment,
                                        request.Host.ToUriComponent(),
                                        request.PathBase.ToUriComponent(),
                                        request.Path.ToUriComponent(),
                                        request.QueryString.ToUriComponent()),
            QueryString = request.QueryString.ToUriComponent()
        };

        log.Logger.LogError(LogTemplate.ExceptionWithRequest,
                            exception.Message,
                            ActivityHelper.Id,
                            LogLevel.Information.ToString(),
                            DateTimeOffset.UtcNow,
                            request.Method,
                            request.Path,
                            requestInfo,
                            User.GetCurrentUser(log.HttpContext.RequestServices),
                            // ToString, not ToJson: System.Text.Json refuses to serialize Exception (TargetSite).
                            exception.ToString());
    }

    private static ExceptionMapping ResolveUserFriendly(HttpContext context, MilvaUserFriendlyException exception)
    {
        var statusCode = context.Response.StatusCode;

        return statusCode switch
        {
            // ThrowWithUnauthorized / ThrowWithForbidden of Milvasoft.Middlewares throw without a message when no key is passed.
            StatusCodes.Status401Unauthorized => new ExceptionMapping(statusCode, MessageOr(exception, MessageKey.Unauthorized)),
            StatusCodes.Status403Forbidden => new ExceptionMapping(statusCode, MessageOr(exception, MessageKey.Forbidden)),
            StatusCodes.Status419AuthenticationTimeout => new ExceptionMapping(statusCode, MessageKey.SessionTimeout),

            // A user-friendly exception is a business failure: same envelope as a handler error, real status code.
            _ => new ExceptionMapping(ResponseStatusCodes.FromKey(exception.Message), exception.Message) { MessageArguments = exception.ExceptionObject }
        };
    }

    private static string MessageOr(MilvaUserFriendlyException exception, string messageKey) => exception.Message != _emptyExceptionMessage ? exception.Message : messageKey;

    // Constraint violations are caused by the request (409); anything else is a server-side failure (500).
    private static ExceptionMapping ResolvePostgres(PostgresException exception) => exception.SqlState switch
    {
        MessageConstant.DefaultDataCannotModifyPgCode when exception.Message.Contains(MessageConstant.DefaultDataCannotModifyPgMessage) => new ExceptionMapping(StatusCodes.Status409Conflict, MessageKey.DefaultValueCannotModify),
        MessageConstant.DuplicateDataViolationPgCode => new ExceptionMapping(StatusCodes.Status409Conflict, MessageKey.PostgreDuplicateDataException),
        MessageConstant.ForeignKeyViolationPgCode => new ExceptionMapping(StatusCodes.Status409Conflict, MessageKey.PostgreBasedException),
        _ => new ExceptionMapping(StatusCodes.Status500InternalServerError, MessageKey.PostgreBasedException) { MessageType = MessageType.Warning }
    };

    // Not DbException: an unreachable database (NpgsqlException) is an unhandled exception. EF Core wraps the provider's exception once.
    private static PostgresException FindPostgresException(Exception exception) => exception as PostgresException ?? exception.InnerException as PostgresException;
}
