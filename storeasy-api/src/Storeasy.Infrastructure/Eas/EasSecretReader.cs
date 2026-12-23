using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Eas;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Models;
using Storeasy.Application.Utils.Registries;
using Storeasy.Domain.Eas;
using Storeasy.Domain.Enums;
using Storeasy.Domain.Registries;
using System.Text;

namespace Storeasy.Infrastructure.Eas;

/// <summary>
/// Opens the sealed tokens the EAS features call Expo and GitHub with. The values stay in the calling request.
/// </summary>
/// <param name="connectionRepository"></param>
/// <param name="registryConnectionRepository"></param>
/// <param name="secretProtector"></param>
public sealed class EasSecretReader(IStoreasyRepositoryBase<ExpoConnection> connectionRepository, IStoreasyRepositoryBase<RegistryConnection> registryConnectionRepository, ISecretProtector secretProtector)
{
    private readonly IStoreasyRepositoryBase<ExpoConnection> _connectionRepository = connectionRepository;
    private readonly IStoreasyRepositoryBase<RegistryConnection> _registryConnectionRepository = registryConnectionRepository;
    private readonly ISecretProtector _secretProtector = secretProtector;

    /// <summary>
    /// The organization's Expo token, or null without a connection.
    /// </summary>
    public async Task<string> OpenExpoAsync(int organizationId, CancellationToken cancellationToken)
    {
        var connection = await _connectionRepository.GetFirstOrDefaultAsync(c => c.OrganizationId == organizationId,
                                                                            projection: c => new ExpoConnection { EncryptedSecret = c.EncryptedSecret, EncryptedDataKey = c.EncryptedDataKey, KeyVersion = c.KeyVersion },
                                                                            cancellationToken: cancellationToken);

        return connection == null ? null : Open(organizationId, connection);
    }

    /// <summary>
    /// The token of a loaded connection.
    /// </summary>
    public string Open(int organizationId, ExpoConnection connection)
        => Encoding.UTF8.GetString(_secretProtector.Unprotect(new ProtectedSecret(connection.EncryptedSecret, connection.EncryptedDataKey, connection.KeyVersion), EasRules.Context(organizationId)));

    /// <summary>
    /// The organization's GitHub token of the package registries, or null without one.
    /// </summary>
    public async Task<string> OpenGitHubAsync(int organizationId, CancellationToken cancellationToken)
    {
        var connection = await _registryConnectionRepository.GetFirstOrDefaultAsync(c => c.OrganizationId == organizationId && c.Kind == RegistryConnectionKind.GitHub,
                                                                                    projection: c => new RegistryConnection { EncryptedSecret = c.EncryptedSecret, EncryptedDataKey = c.EncryptedDataKey, KeyVersion = c.KeyVersion },
                                                                                    cancellationToken: cancellationToken);

        return connection == null
            ? null
            : Encoding.UTF8.GetString(_secretProtector.Unprotect(new ProtectedSecret(connection.EncryptedSecret, connection.EncryptedDataKey, connection.KeyVersion), RegistrySecrets.Context(organizationId, RegistryConnectionKind.GitHub)));
    }
}
