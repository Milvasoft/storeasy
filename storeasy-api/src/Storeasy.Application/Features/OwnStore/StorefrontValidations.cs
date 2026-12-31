using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;

namespace Storeasy.Application.Features.OwnStore;

/// <summary>
/// Validations the requests of the own store share.
/// </summary>
public static class StorefrontValidations
{
    /// <summary>
    /// An optional text of at most <paramref name="maxLength"/> characters.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="rule"></param>
    /// <param name="maxLength"></param>
    /// <param name="localizer"></param>
    /// <returns></returns>
    public static IRuleBuilderOptions<T, string> OptionalText<T>(this IRuleBuilder<T, string> rule, int maxLength, IMilvaLocalizer localizer)
        => rule.Must(text => text == null || text.Trim().Length <= maxLength).WithMessage(localizer[MessageKey.StorefrontTextTooLong]);
}
