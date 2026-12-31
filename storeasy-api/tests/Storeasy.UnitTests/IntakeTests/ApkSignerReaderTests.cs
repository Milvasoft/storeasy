using FluentAssertions;
using Storeasy.Infrastructure.Intake.Packages;
using Storeasy.IntegrationTests.TestBase;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Storeasy.UnitTests.IntakeTests;

[Trait("Intake Unit Tests", "Which certificates an APK is signed with.")]
public class ApkSignerReaderTests
{
    private static string Hash(byte[] certificate) => Convert.ToHexStringLower(SHA256.HashData(certificate));

    private static Task<List<string>> ReadAsync(byte[] apk) => ApkSignerReader.ReadAsync(new MemoryStream(apk), CancellationToken.None);

    [Fact]
    public async Task SigningBlock_ShouldGiveTheCertificateAndTheReplacedOnes()
    {
        var current = ApkFactory.Certificate();
        var replaced = ApkFactory.Certificate();

        (await ReadAsync(ApkFactory.Apk("com.kuzey.a", 1, current))).Should().Equal(Hash(current));
        (await ReadAsync(ApkFactory.Apk("com.kuzey.a", 1, current, replaced: replaced))).Should().Equal(Hash(current), Hash(replaced));
    }

    [Fact]
    public async Task UnsignedPackage_ShouldGiveNothing() => (await ReadAsync(ApkFactory.Apk("com.kuzey.a", 1, null))).Should().BeEmpty();

    [Fact]
    public async Task JarSignature_ShouldGiveItsCertificate()
    {
        // Arrange
        var certificate = ApkFactory.Certificate();
        using var x509 = X509CertificateLoader.LoadCertificate(certificate);
        var pkcs7 = new X509Certificate2Collection(x509).Export(X509ContentType.Pkcs7);
        using var buffer = new MemoryStream();

        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = archive.CreateEntry("META-INF/CERT.RSA").Open();

            entry.Write(pkcs7);
        }

        // Act
        var signers = await ReadAsync(buffer.ToArray());

        // Assert
        signers.Should().Equal(Hash(certificate));
    }

    [Fact]
    public async Task DamagedPackage_ShouldBeInvalidData()
    {
        var apk = ApkFactory.Apk("com.kuzey.a", 1, ApkFactory.Certificate());
        var magic = apk.AsSpan().LastIndexOf("APK Sig Block 42"u8);
        var broken = apk.ToArray();

        // The lengths inside the block point outside of it.
        broken[apk.AsSpan().IndexOf(BitConverter.GetBytes(0xf05368c0)) + 5] = 0xFF;

        magic.Should().BePositive();
        await FluentActions.Awaiting(() => ReadAsync(broken)).Should().ThrowAsync<InvalidDataException>();
        await FluentActions.Awaiting(() => ReadAsync([.. "not a zip"u8])).Should().ThrowAsync<InvalidDataException>();
    }
}
