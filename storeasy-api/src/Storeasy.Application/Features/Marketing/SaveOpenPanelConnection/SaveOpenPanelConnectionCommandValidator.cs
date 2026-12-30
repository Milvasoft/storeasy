using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.Analytics;

namespace Storeasy.Application.Features.Marketing.SaveOpenPanelConnection;

/// <summary>
/// Validations of <see cref="SaveOpenPanelConnectionCommand"/>.
/// </summary>
public sealed class SaveOpenPanelConnectionCommandValidator : AbstractValidator<SaveOpenPanelConnectionCommand>
{
    /// <summary>
    /// Longest client secret accepted.
    /// </summary>
    public const int SecretMaxLength = 500;

    ///<inheritdoc cref="SaveOpenPanelConnectionCommandValidator"/>
    public SaveOpenPanelConnectionCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.BaseUrl)
            .Must(url => OpenPanelRules.NormalizeBaseUrl(url) is { Length: <= OpenPanelConnection.BaseUrlMaxLength })
            .WithMessage(localizer[MessageKey.OpenPanelAddressInvalid]);

        RuleFor(command => command.ClientId)
            .Must(id => IsHeaderValue(id, OpenPanelConnection.ClientIdMaxLength))
            .WithMessage(localizer[MessageKey.OpenPanelClientInvalid]);

        RuleFor(command => command.ClientSecret)
            .Must(secret => string.IsNullOrWhiteSpace(secret) || IsHeaderValue(secret, SecretMaxLength))
            .WithMessage(localizer[MessageKey.OpenPanelClientInvalid]);
    }

    /// <summary>
    /// Both values travel as HTTP headers: printable ASCII without spaces.
    /// </summary>
    private static bool IsHeaderValue(string value, int maxLength)
        => value?.Trim() is { Length: > 0 } trimmed && trimmed.Length <= maxLength && trimmed.All(c => c is > ' ' and <= '~');
}
