using Storeasy.Application.Interfaces;
using System.Buffers.Binary;
using System.Formats.Asn1;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Storeasy.Infrastructure.Intake.Packages;

/// <summary>
/// Reads which certificates an APK is signed with: the APK Signature Scheme v2, v3 and v3.1 blocks in front of the zip's
/// central directory, with the certificates a rotated key replaced, or the JAR signature (v1) when there is no such block.
/// The signature itself is not verified: the phone does that when it installs. This only tells apart packages phones would
/// not accept as an update of each other.
/// </summary>
public sealed partial class ApkSignerReader(IArtifactStorage storage)
{
    private const uint _endOfCentralDirectory = 0x06054b50;
    private const int _endOfCentralDirectorySize = 22;
    private const int _maxComment = ushort.MaxValue;
    private const int _blockFooterSize = 24;
    private const long _maxBlockSize = 32 * 1024 * 1024;
    private const long _maxSignatureEntry = 4 * 1024 * 1024;
    private const uint _schemeV2 = 0x7109871a;
    private const uint _schemeV3 = 0xf05368c0;
    private const uint _schemeV31 = 0x1b93ad61;
    private const uint _rotationAttribute = 0x3ba06f8c;

    private static readonly byte[] _blockMagic = "APK Sig Block 42"u8.ToArray();

    private readonly IArtifactStorage _storage = storage;

    [GeneratedRegex(@"^META-INF/[^/]+\.(RSA|DSA|EC)$", RegexOptions.IgnoreCase)]
    private static partial Regex JarSignature();

    /// <summary>
    /// SHA-256 (lower case hex) of the signing certificates of the stored package; empty when it is not signed.
    /// </summary>
    /// <param name="objectKey"></param>
    /// <param name="size"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<List<string>> ReadAsync(string objectKey, long size, CancellationToken cancellationToken)
    {
        await using var stream = new RangeReadStream(_storage, objectKey, size);

        return await ReadAsync(stream, cancellationToken);
    }

    /// <summary>
    /// SHA-256 (lower case hex) of the signing certificates of the package; empty when it is not signed.
    /// </summary>
    /// <param name="stream"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    /// <exception cref="InvalidDataException">The file or its signing block is damaged.</exception>
    public static async Task<List<string>> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var certificates = new List<byte[]>();

        try
        {
            if (await ReadSigningBlockAsync(stream, cancellationToken) is { } block)
                CollectFromBlock(block, certificates);

            if (certificates.Count == 0)
                await CollectFromJarAsync(stream, certificates, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or AsnContentException or OverflowException)
        {
            throw new InvalidDataException("The signature of the APK cannot be read.", ex);
        }

        return [.. certificates.Select(c => Convert.ToHexStringLower(SHA256.HashData(c))).Distinct()];
    }

    private static async Task<byte[]> ReadSigningBlockAsync(Stream stream, CancellationToken cancellationToken)
    {
        var directory = await FindCentralDirectoryAsync(stream, cancellationToken);

        if (directory < _blockFooterSize + 8)
            return null;

        var footer = await ReadAtAsync(stream, directory - _blockFooterSize, _blockFooterSize, cancellationToken);

        if (!footer.AsSpan(8).SequenceEqual(_blockMagic))
            return null;

        // The size counts everything after its first copy at the start of the block.
        var size = BinaryPrimitives.ReadInt64LittleEndian(footer);

        if (size < _blockFooterSize || size > _maxBlockSize || directory - size < 8)
            throw new InvalidDataException("The signing block of the APK is damaged.");

        return await ReadAtAsync(stream, directory - size, (int)(size - _blockFooterSize), cancellationToken);
    }

    private static async Task<long> FindCentralDirectoryAsync(Stream stream, CancellationToken cancellationToken)
    {
        var length = (int)Math.Min(stream.Length, _endOfCentralDirectorySize + _maxComment);
        var tail = await ReadAtAsync(stream, stream.Length - length, length, cancellationToken);

        for (var position = tail.Length - _endOfCentralDirectorySize; position >= 0; position--)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(position)) == _endOfCentralDirectory
                && BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(position + 20)) == tail.Length - position - _endOfCentralDirectorySize)
                return BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(position + 16));
        }

        throw new InvalidDataException("The file is not a zip archive.");
    }

    private static async Task<byte[]> ReadAtAsync(Stream stream, long offset, int length, CancellationToken cancellationToken)
    {
        var buffer = new byte[length];

        stream.Position = offset;

        try
        {
            await stream.ReadExactlyAsync(buffer, cancellationToken);
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException("The file ends too early.", ex);
        }

        return buffer;
    }

    private static void CollectFromBlock(ReadOnlySpan<byte> pairs, List<byte[]> certificates)
    {
        while (pairs.Length >= 12)
        {
            var length = checked((int)BinaryPrimitives.ReadInt64LittleEndian(pairs));
            var id = BinaryPrimitives.ReadUInt32LittleEndian(pairs[8..]);

            if (id is _schemeV2 or _schemeV3 or _schemeV31)
                CollectSigners(pairs[12..(8 + length)], id != _schemeV2, certificates);

            pairs = pairs[(8 + length)..];
        }
    }

    private static void CollectSigners(ReadOnlySpan<byte> value, bool rotates, List<byte[]> certificates)
    {
        var signers = Take(ref value);

        while (signers.Length > 0)
        {
            var signer = Take(ref signers);
            var signed = Take(ref signer);

            Take(ref signed); // digests

            var chain = Take(ref signed);

            // The first certificate is the one it is signed with; the others are its chain.
            if (chain.Length > 0)
                certificates.Add(Take(ref chain).ToArray());

            if (!rotates)
                continue;

            signed = signed[8..]; // lowest and highest Android version

            var attributes = Take(ref signed);

            while (attributes.Length > 0)
            {
                var attribute = Take(ref attributes);

                if (BinaryPrimitives.ReadUInt32LittleEndian(attribute) == _rotationAttribute)
                    CollectLineage(attribute[8..], certificates);
            }
        }
    }

    private static void CollectLineage(ReadOnlySpan<byte> nodes, List<byte[]> certificates)
    {
        while (nodes.Length > 0)
        {
            var node = Take(ref nodes);
            var signed = Take(ref node);

            certificates.Add(Take(ref signed).ToArray());
        }
    }

    /// <summary>
    /// The next length prefixed value; <paramref name="data"/> moves behind it.
    /// </summary>
    private static ReadOnlySpan<byte> Take(ref ReadOnlySpan<byte> data)
    {
        var length = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(data));
        var value = data.Slice(4, length);

        data = data[(4 + length)..];

        return value;
    }

    private static async Task CollectFromJarAsync(Stream stream, List<byte[]> certificates, CancellationToken cancellationToken)
    {
        stream.Position = 0;

        await using var archive = await ZipArchive.CreateAsync(stream, ZipArchiveMode.Read, leaveOpen: true, entryNameEncoding: null, cancellationToken);

        foreach (var entry in archive.Entries.Where(e => JarSignature().IsMatch(e.FullName) && e.Length <= _maxSignatureEntry))
        {
            await using var content = await entry.OpenAsync(cancellationToken);
            using var buffer = new MemoryStream();

            await content.CopyToAsync(buffer, cancellationToken);

            if (FirstCertificateOf(buffer.ToArray()) is { } certificate)
                certificates.Add(certificate);
        }
    }

    /// <summary>
    /// The first certificate of a PKCS #7 signed data file.
    /// </summary>
    private static byte[] FirstCertificateOf(byte[] pkcs7)
    {
        var context = new Asn1Tag(TagClass.ContextSpecific, 0, isConstructed: true);
        var content = new AsnReader(pkcs7, AsnEncodingRules.BER).ReadSequence();

        content.ReadObjectIdentifier();

        var signed = content.ReadSequence(context).ReadSequence();

        signed.ReadInteger();
        signed.ReadSetOf(skipSortOrderValidation: true);
        signed.ReadSequence();

        if (!signed.HasData || !signed.PeekTag().HasSameClassAndValue(context))
            return null;

        var set = signed.ReadSetOf(skipSortOrderValidation: true, context);

        return set.HasData ? set.ReadEncodedValue().ToArray() : null;
    }
}
