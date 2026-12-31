using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Storeasy.IntegrationTests.TestBase;

/// <summary>
/// Builds small APK packages for the own store tests: a binary XML manifest and, for a signed one, an APK Signature Scheme
/// v3 block with the certificate it is signed with and the ones a rotated key replaced. The digests and the signature are
/// left empty: storeasy compares certificates, the phone verifies them.
/// </summary>
public static class ApkFactory
{
    /// <summary>
    /// A new signing certificate (DER).
    /// </summary>
    public static byte[] Certificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        return new CertificateRequest($"CN=Kuzey {Guid.NewGuid():N}", key, HashAlgorithmName.SHA256).CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(30)).RawData;
    }

    /// <summary>
    /// An APK of <paramref name="package"/> signed with <paramref name="certificate"/>; unsigned when it is null.
    /// </summary>
    public static byte[] Apk(string package, int versionCode, byte[] certificate, string versionName = "1.0.0", int targetSdk = 34, int minSdk = 24, params byte[][] replaced)
    {
        using var buffer = new MemoryStream();

        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(archive, "AndroidManifest.xml", Manifest(package, versionCode, versionName, minSdk, targetSdk));
            Add(archive, "classes.dex", RandomNumberGenerator.GetBytes(4096));
        }

        var zip = buffer.ToArray();

        return certificate == null ? zip : Sign(zip, SigningBlock(0xf05368c0, V3(certificate, replaced)));
    }

    private static void Add(ZipArchive archive, string name, byte[] content)
    {
        using var stream = archive.CreateEntry(name, CompressionLevel.Fastest).Open();

        stream.Write(content);
    }

    private static byte[] Sign(byte[] zip, byte[] block)
    {
        var end = zip.Length - 22;
        var directory = BinaryPrimitives.ReadInt32LittleEndian(zip.AsSpan(end + 16));
        byte[] signed = [.. zip[..directory], .. block, .. zip[directory..]];

        BinaryPrimitives.WriteInt32LittleEndian(signed.AsSpan(end + block.Length + 16), directory + block.Length);

        return signed;
    }

    private static byte[] SigningBlock(uint id, byte[] value)
    {
        byte[] pair = [.. BitConverter.GetBytes(value.Length + 4L), .. BitConverter.GetBytes(id), .. value];
        var size = BitConverter.GetBytes(pair.Length + 24L);

        return [.. size, .. pair, .. size, .. "APK Sig Block 42"u8];
    }

    private static byte[] V3(byte[] certificate, byte[][] replaced)
    {
        byte[] sdks = [.. BitConverter.GetBytes(28), .. BitConverter.GetBytes(int.MaxValue)];
        byte[] lineage = [.. BitConverter.GetBytes(1), .. replaced.SelectMany(c => Sized([.. Sized([.. Sized(c), .. BitConverter.GetBytes(0x0103)]), .. new byte[8], .. Sized([])]))];
        var attributes = replaced.Length == 0 ? [] : Sized([.. BitConverter.GetBytes(0x3ba06f8c), .. lineage]);
        byte[] data = [.. Sized([]), .. Sized(Sized(certificate)), .. sdks, .. Sized(attributes)];

        return Sized(Sized([.. Sized(data), .. sdks, .. Sized([]), .. Sized([])]));
    }

    private static byte[] Sized(byte[] value) => [.. BitConverter.GetBytes(value.Length), .. value];

    private static byte[] Manifest(string package, int versionCode, string versionName, int minSdk, int targetSdk)
    {
        string[] strings = ["manifest", "package", "versionCode", "versionName", "uses-sdk", "minSdkVersion", "targetSdkVersion", package, versionName];
        var offsets = new List<byte>();
        var data = new List<byte>();

        foreach (var text in strings)
        {
            offsets.AddRange(BitConverter.GetBytes(data.Count));
            data.AddRange([(byte)text.Length, (byte)Encoding.UTF8.GetByteCount(text), .. Encoding.UTF8.GetBytes(text), 0]);
        }

        while (data.Count % 4 != 0)
            data.Add(0);

        byte[] pool = Chunk(0x0001, 28, [.. BitConverter.GetBytes(strings.Length), .. new byte[4], .. BitConverter.GetBytes(0x100), .. BitConverter.GetBytes(28 + offsets.Count), .. new byte[4], .. offsets, .. data]);

        return Chunk(0x0003, 8,
        [
            .. pool,
            .. Element(0, Attribute(1, 0x03, 7), Attribute(2, 0x10, versionCode), Attribute(3, 0x03, 8)),
            .. Element(4, Attribute(5, 0x10, minSdk), Attribute(6, 0x10, targetSdk)),
        ]);
    }

    private static byte[] Element(int name, params byte[][] attributes)
        => Chunk(0x0102, 16,
        [
            .. new byte[8],
            .. BitConverter.GetBytes(-1),
            .. BitConverter.GetBytes(name),
            .. BitConverter.GetBytes((short)20),
            .. BitConverter.GetBytes((short)20),
            .. BitConverter.GetBytes((short)attributes.Length),
            .. new byte[6],
            .. attributes.SelectMany(a => a),
        ]);

    private static byte[] Attribute(int name, byte type, int value)
        => [.. BitConverter.GetBytes(-1), .. BitConverter.GetBytes(name), .. BitConverter.GetBytes(-1), .. BitConverter.GetBytes((short)8), 0, type, .. BitConverter.GetBytes(value)];

    private static byte[] Chunk(short type, short headerSize, byte[] rest) => [.. BitConverter.GetBytes(type), .. BitConverter.GetBytes(headerSize), .. BitConverter.GetBytes(rest.Length + 8), .. rest];
}
