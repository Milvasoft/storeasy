using FluentAssertions;
using Storeasy.Domain.Storefronts;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "Addresses and signers of the own store.")]
public class StorefrontRulesTests
{
    [Theory]
    [InlineData("kuzey", true)]
    [InlineData("kuzey-2", true)]
    [InlineData("ab", false)]
    [InlineData("-kuzey", false)]
    [InlineData("kuzey-", false)]
    [InlineData("ku--zey", false)]
    [InlineData("Kuzey", false)]
    [InlineData("kuzeyı", false)]
    [InlineData("a/b", false)]
    [InlineData(null, false)]
    public void IsSlug_ShouldTakeLowerCaseLettersDigitsAndSingleHyphens(string slug, bool valid) => StorefrontRules.IsSlug(slug).Should().Be(valid);

    [Fact]
    public void AppSlug_ShouldBeReadableAndFree()
    {
        StorefrontRules.AppSlug("Çağrı Defteri", []).Should().Be("cagri-defteri");
        StorefrontRules.AppSlug("Mola", ["mola", "mola-2"]).Should().Be("mola-3");
        StorefrontRules.AppSlug("日本", []).Should().Be("app");
        StorefrontRules.AppSlug(new string('a', 90), []).Length.Should().BeLessThanOrEqualTo(StorefrontRules.SlugMaxLength);
    }

    [Fact]
    public void SameSigner_ShouldNeedACommonCertificate()
    {
        StorefrontRules.SameSigner(["a"], ["b", "A"]).Should().BeTrue();
        StorefrontRules.SameSigner(["a"], ["b"]).Should().BeFalse();
        StorefrontRules.SameSigner(["a"], []).Should().BeFalse();
    }
}
