using FluentAssertions;
using Storeasy.Api.AppStartup;

namespace Storeasy.UnitTests.ArchitectureTests;

/// <summary>
/// <see cref="ResxKeyCheck"/>: every localization key the application uses exists in every resx file.
/// </summary>
[Trait("Api Unit Tests", "Resx keys.")]
public class ResxTests
{
    [Fact]
    public async Task FindMissingKeysAsync_ShouldReturnNoMissingKeys_ForAllResxFiles()
    {
        // Arrange & Act
        var missingKeys = await ResxKeyCheck.FindMissingKeysAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = string.Join(Environment.NewLine, missingKeys.GroupBy(missingKey => missingKey.Culture).Select(culture => $"{culture.Key}: {string.Join(", ", culture.Select(missingKey => missingKey.Key))}"));

        missingKeys.Should().BeEmpty($"every localization key must exist in every resx file, missing:{Environment.NewLine}{report}{Environment.NewLine}");
    }
}
