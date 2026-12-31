using Microsoft.AspNetCore.Mvc.Abstractions;
using Milvasoft.Middlewares.Idempotency;
using System.Security.Cryptography;
using System.Text;

namespace Storeasy.Infrastructure.Utils;

/// <summary>
/// How a request with an <c>Idempotency-Key</c> header is identified in the <c>IdempotencyKeys</c> table. The formats are part of the
/// stored rows: a change makes the keys that were claimed before a deployment unknown, so their retries would create a second record.
/// </summary>
public static class IdempotentRequest
{
    /// <summary>Bytes of the request body that go into the fingerprint; the guarded endpoints send far less.</summary>
    public const int MaxHashedBodyBytes = 256 * 1024;

    private const int _maxEndpointLength = 120;
    private const int _bodyBufferSize = 8 * 1024;
    private const char _keySeparator = ':';

    /// <summary>
    /// Keys are opaque to the server; only the shape is checked so a stray header cannot become a huge column value.
    /// </summary>
    /// <param name="clientKey"></param>
    /// <returns></returns>
    public static bool IsWellFormed(string clientKey) => clientKey.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    /// <summary>
    /// Creates the key of the store, <c>{user id}:{client key}</c>. Keys belong to the caller, so one user's key can never replay another's
    /// response. Null (the request runs without protection) when the caller has no user id, as CI and upload tokens.
    /// </summary>
    /// <param name="context"></param>
    /// <returns></returns>
    public static string CreateKey(IdempotencyRequestContext context)
        => int.TryParse(context.UserId, out var userId) ? $"{userId}{_keySeparator}{context.ClientKey}" : null;

    /// <summary>
    /// Splits a key created by <see cref="CreateKey"/> into the columns of the primary key.
    /// </summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public static (int UserId, string ClientKey) SplitKey(string key)
    {
        var separator = key.IndexOf(_keySeparator);

        return (int.Parse(key[..separator]), key[(separator + 1)..]);
    }

    /// <summary>
    /// Creates the fingerprint, the hex SHA-256 of the endpoint and the body. It pins the key to its request: the same key with a different
    /// body is a client bug, not a retry.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public static async Task<string> CreateFingerprintAsync(IdempotencyRequestContext context, CancellationToken cancellationToken)
    {
        var request = context.HttpContext.Request;

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        hash.AppendData(Encoding.UTF8.GetBytes(GetEndpointName(request.Method, context.ActionDescriptor)));

        if (request.ContentLength is > 0 || request.Headers.TransferEncoding.Count > 0)
        {
            var buffer = new byte[_bodyBufferSize];
            var hashed = 0;
            int read;

            while (hashed < MaxHashedBodyBytes && (read = await request.Body.ReadAsync(buffer, cancellationToken)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                hashed += read;
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>
    /// Name of the endpoint the key was used on, the method and the route template.
    /// </summary>
    /// <param name="method"></param>
    /// <param name="actionDescriptor"></param>
    /// <returns></returns>
    public static string GetEndpointName(string method, ActionDescriptor actionDescriptor)
    {
        var name = $"{method} {actionDescriptor?.AttributeRouteInfo?.Template ?? actionDescriptor?.DisplayName}";

        return name.Length <= _maxEndpointLength ? name : name[.._maxEndpointLength];
    }
}
