using FluentValidation;
using Microsoft.AspNetCore.Http;
using Milvasoft.Core.Exceptions;
using Milvasoft.Middlewares.Http;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace Storeasy.Application.Utils.Extensions;

/// <summary>
/// Contains extension methods for the Opsiyon.
/// </summary>
public static partial class StoreasyExtensions
{
    /// <summary>
    /// Checks whether the current user is the user whose name is given as a parameter via HttpContext.
    /// </summary>
    /// <param name="httpContextAccessor"></param>
    /// <param name="userName"></param>
    /// <returns></returns>
    public static bool IsCurrentUser(this IHttpContextAccessor httpContextAccessor, string userName)
        => httpContextAccessor.HttpContext.User.Identity.Name == userName;

    /// <summary>
    /// Gets current user name via HttpContextAccessor.
    /// </summary>
    /// <param name="httpContext"></param>
    /// <returns></returns>
    public static string CurrentUserName(this HttpContext httpContext) => httpContext.User.Identity.Name;

    /// <summary>
    /// Gets the current user's id from the token, or null when anonymous / not present (a CI or upload token has no user).
    /// </summary>
    /// <param name="currentUser"></param>
    /// <returns></returns>
    public static int? GetUserId(this ICurrentUser currentUser) => currentUser.TryGetUserId<int>(out var userId) ? userId : null;

    /// <summary>
    /// Gets the current user's type from the token, or null when anonymous / not present.
    /// </summary>
    /// <param name="currentUser"></param>
    /// <returns></returns>
    public static UserType? GetUserType(this ICurrentUser currentUser)
        => Enum.TryParse<UserType>(currentUser.FindClaimValue(GlobalConstant.UserTypeClaimName), out var userType) ? userType : null;

    /// <summary>
    /// Get current user type from claims.
    /// </summary>
    /// <param name="httpContext"></param>
    /// <returns></returns>
    public static UserType? GetCurrentUserType(this HttpContext httpContext)
    {
        var claims = httpContext.GetCurrentUserClaims();

        var userType = claims.FirstOrDefault(p => p.Type == GlobalConstant.UserTypeClaimName);

        return userType != null ? Enum.Parse<UserType>(userType.Value) : null;
    }

    /// <summary>
    /// Get current user permissions from claims.
    /// </summary>
    /// <param name="httpContext"></param>
    /// <returns></returns>
    public static IEnumerable<string> GetCurrentUserPermissions(this HttpContext httpContext)
    {
        var claims = httpContext.GetCurrentUserClaims();

        var permissions = claims.Where(p => p.Type == ClaimTypes.Role).Select(i => i.Value);

        return permissions;
    }

    /// <summary>
    /// Checks whether the current user is the user whose name is given as a parameter via HttpContext.
    /// </summary>
    /// <param name="httpContext"></param>
    /// <returns></returns>
    public static IEnumerable<Claim> GetCurrentUserClaims(this HttpContext httpContext)
    {
        // The JWT bearer middleware already validated the token (signature, lifetime, issuer);
        // re-parsing the header would only repeat that work.
        if (httpContext.User?.Identity?.IsAuthenticated != true)
            return [];

        return httpContext.User.Claims;
    }

    /// <summary>
    /// Throws an exception if the current user does not have the required permissions.
    /// </summary>
    /// <param name="httpContext"></param>
    /// <param name="permissions"></param>
    /// <returns></returns>
    public static void ThrowIfCurrentUserNotAuthorized(this HttpContext httpContext, params List<string> permissions)
    {
        // Permissions travel as role claims in the validated token (the same source [Auth(permission)] uses);
        // nothing ever populated a per-request Items entry, so reading one there denied everybody.
        var currentUserPermissons = httpContext.GetCurrentUserPermissions().ToList();

        if (currentUserPermissons.Count == 0)
            httpContext.Response.ThrowWithForbidden();

        // Never mutate the caller's list (ExportRequest hands out its static permission lists).
        var required = permissions.Append(PermissionCatalog.App.SuperAdmin).ToList();

        var hasPermission = currentUserPermissons.Any(required.Contains);

        if (!hasPermission)
            httpContext.Response.ThrowWithForbidden();
    }

    /// <summary>
    /// Makes reques url from requested params.For more detailed information of URL Sections, please refer to the remarks section where the method is described.
    /// </summary>
    /// <param name="protocol"></param>
    /// <param name="hostName"></param>
    /// <param name="port"></param>
    /// <param name="pathName"></param>
    /// <param name="query"></param>
    /// <param name="hash"></param>
    /// <returns></returns>
    public static string CreateRequestUrl(string protocol, string hostName, string port, string pathName, string query = "", string hash = "")
    {
        query = query == "" ? query : "?" + query;
        hash = hash == "" ? hash : "#" + hash;
        var text = $"{protocol}://{hostName}:{port}/{pathName}{query}{hash}";

        Match match = UrlRegex().Match(text);

        if (!match.Success)
            throw new MilvaDeveloperException("Invalid url");

        return text;
    }
}
