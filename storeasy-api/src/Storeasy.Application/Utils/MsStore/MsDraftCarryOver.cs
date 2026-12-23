using Storeasy.Application.Dtos.MsStoreDtos;
using System.Text.Json.Nodes;

namespace Storeasy.Application.Utils.MsStore;

/// <summary>
/// Takes the content of a deleted draft over into the draft created in its place. The new draft is a copy of the last
/// published submission, so published images and packages are already in it by reference; files only the old draft had are
/// written as new uploads when storeasy has them. Writing is repeatable: a retried job gets the same document. Pure: the
/// plan runs it on a copy of the published submission to show the outcome, the job runs it on the real draft.
/// </summary>
public static class MsDraftCarryOver
{
    /// <summary>Diff group: the deleted draft itself.</summary>
    public const string Submission = "submission";

    /// <summary>Diff group: the new draft has the old draft's value.</summary>
    public const string Kept = "kept";

    /// <summary>Diff group: the file is uploaded again from storeasy's storage.</summary>
    public const string Reuploaded = "reuploaded";

    /// <summary>Diff group: the image or package is not in the new draft on purpose.</summary>
    public const string Removed = "removed";

    /// <summary>Diff group: the old draft's value is not in the new draft.</summary>
    public const string Lost = "lost";

    private const string _listings = "listings";
    private const string _baseListing = "baseListing";
    private const string _overrides = "platformOverrides";
    private const string _images = "images";
    private const string _icon = "icon";
    private const string _pricing = "pricing";
    private const string _visibility = "visibility";
    private const string _trailers = "trailers";
    private const string _notes = "notesForCertification";
    private const string _publishMode = "targetPublishMode";
    private const string _pendingDelete = "PendingDelete";
    private const string _pendingUpload = "PendingUpload";

    /// <summary>
    /// Top level fields that are not "other settings": handled on their own, or set by Partner Center.
    /// </summary>
    private static readonly HashSet<string> _notMetadata =
    [
        "id", "friendlyName", "status", "statusDetails", "fileUploadUrl", "fileStatus", _listings, "applicationPackages", "flightPackages",
        "packageDeliveryOptions", _pricing, _visibility, _trailers, _publishMode, "targetPublishDate",
    ];

    /// <summary>
    /// The files of <paramref name="draft"/> that <paramref name="published"/> does not have, to be looked up in storeasy's
    /// storage.
    /// </summary>
    /// <param name="draft"></param>
    /// <param name="published">The last published submission; null when there is none.</param>
    /// <param name="target"></param>
    /// <param name="choice"></param>
    /// <returns></returns>
    public static List<MsDraftFile> UnpublishedFiles(JsonObject draft, JsonObject published, MsSubmissionTarget target, MsRecreateDraftDto choice)
    {
        var files = new List<MsDraftFile>();

        if (target == MsSubmissionTarget.Addon)
            return files;

        if (choice.Packages)
        {
            var (packages, original) = (Packages(draft, target).ToList(), Packages(published, target).ToList());
            var sharesIds = SharesIds(packages, original);

            files.AddRange(packages.Where(p => !IsDeleted(p) && !IsUnwanted(p, choice) && Match(p, original, sharesIds) == null).Select(p => new MsDraftFile
            {
                FileName = Name(p),
                IsPackage = true,
                Version = MsSubmissionJson.String(p, "version"),
                Architecture = MsSubmissionJson.String(p, "architecture"),
            }));
        }

        if (choice.Images)
        {
            var original = ImagesByList(published);
            var sharesIds = SharesIds(AllImages(draft), AllImages(published));

            files.AddRange(ImagesByList(draft).SelectMany(l => l.Value.Where(i => !IsDeleted(i) && Match(i, original.GetValueOrDefault(l.Key) ?? [], sharesIds) == null))
                                              .Select(i => new MsDraftFile { FileName = Name(i) }));
        }

        return [.. files.Where(f => f.FileName != null).DistinctBy(f => (f.IsPackage, f.FileName))];
    }

    /// <summary>
    /// The new draft as the job will write it: a copy of <paramref name="published"/> with the content taken over.
    /// </summary>
    /// <param name="draft"></param>
    /// <param name="published"></param>
    /// <param name="target"></param>
    /// <param name="choice"></param>
    /// <param name="files"></param>
    /// <returns></returns>
    public static JsonObject Preview(JsonObject draft, JsonObject published, MsSubmissionTarget target, MsRecreateDraftDto choice, IReadOnlyCollection<MsDraftFile> files)
    {
        var result = published?.DeepClone().AsObject() ?? [];

        MsSubmissionJson.WritePublishImmediately(result);
        Write(result, draft, target, choice, files);

        return result;
    }

    /// <summary>
    /// Writes the chosen parts of <paramref name="draft"/> into <paramref name="submission"/>.
    /// </summary>
    /// <param name="submission">The new draft, as created or as a former attempt left it.</param>
    /// <param name="draft">The old draft.</param>
    /// <param name="target"></param>
    /// <param name="choice"></param>
    /// <param name="files">Unpublished files with where storeasy has them.</param>
    public static void Write(JsonObject submission, JsonObject draft, MsSubmissionTarget target, MsRecreateDraftDto choice, IReadOnlyCollection<MsDraftFile> files)
    {
        if (target != MsSubmissionTarget.Flight && choice.Listings)
            WriteTexts(submission, draft, target);

        if (target == MsSubmissionTarget.App && choice.Images)
            WriteImages(submission, draft, files);

        if (choice.Pricing)
        {
            if (CanWritePrice(draft, submission))
                CopyField(submission, draft, _pricing);

            CopyField(submission, draft, _visibility);
        }

        if (choice.Metadata)
        {
            foreach (var name in MetadataFields(draft, submission))
                CopyField(submission, draft, name);
        }

        if (target != MsSubmissionTarget.Addon)
            WritePackages(submission, draft, target, choice, files);
    }

    /// <summary>
    /// What happens to every part of the old draft, one item per difference: <c>Before</c> is the value in the old draft,
    /// <c>After</c> the value in the new one, <c>Group</c> the outcome. Every package is listed; texts, images and settings
    /// that equal the published ones are left out, nothing happens to them.
    /// </summary>
    /// <param name="draft"></param>
    /// <param name="published"></param>
    /// <param name="result"><see cref="Preview"/>.</param>
    /// <param name="target"></param>
    /// <param name="choice"></param>
    /// <param name="files"></param>
    /// <returns></returns>
    public static List<MsPlanItemDto> Items(JsonObject draft, JsonObject published, JsonObject result, MsSubmissionTarget target, MsRecreateDraftDto choice, IReadOnlyCollection<MsDraftFile> files)
    {
        var items = new List<MsPlanItemDto>();

        if (target != MsSubmissionTarget.Flight)
            AddListingItems(items, draft, published, result, target);

        if (target == MsSubmissionTarget.App)
            AddImageItems(items, draft, published, result, files);

        if (target != MsSubmissionTarget.Addon)
            AddPackageItems(items, draft, published, result, target, choice, files);

        foreach (var name in FieldNames(draft?[_pricing], published?[_pricing]))
            Compare(items, null, name, draft[_pricing]?[name], published?[_pricing]?[name], result[_pricing]?[name]);

        Compare(items, null, _visibility, draft[_visibility], published?[_visibility], result[_visibility]);

        foreach (var name in MetadataFields(draft, published))
            Compare(items, null, name, draft[name], published?[name], result[name]);

        Compare(items, null, _trailers, draft[_trailers], published?[_trailers], result[_trailers]);

        // storeasy's drafts always publish once certified, so another mode of the old draft is not taken over.
        if (!Same(draft[_publishMode], result[_publishMode]))
            Compare(items, null, _publishMode, draft[_publishMode], null, result[_publishMode]);

        return items;
    }

    /// <summary>
    /// Whether the price of <paramref name="draft"/> differs from the published one but cannot be written, because one of
    /// them is on Pricing Version 2.
    /// </summary>
    /// <param name="draft"></param>
    /// <param name="published"></param>
    /// <returns></returns>
    public static bool LosesPrice(JsonObject draft, JsonObject published) => !Same(draft?[_pricing], published?[_pricing]) && !CanWritePrice(draft, published);

    /// <summary>
    /// Packages <paramref name="submission"/> ships (not marked for removal).
    /// </summary>
    /// <param name="submission"></param>
    /// <param name="target"></param>
    /// <returns></returns>
    public static int ActivePackages(JsonObject submission, MsSubmissionTarget target) => Packages(submission, target).Count(p => !IsDeleted(p));

    /// <summary>
    /// Whether a pending draft is an untouched copy of the published submission, as Partner Center creates it: a job that
    /// stopped before it could note the new draft's id recognizes its own draft by this.
    /// </summary>
    /// <param name="pending"></param>
    /// <param name="published"></param>
    /// <returns></returns>
    public static bool IsUntouchedCopy(JsonObject pending, JsonObject published)
    {
        static string Fingerprint(JsonObject submission)
        {
            var copy = submission?.DeepClone().AsObject() ?? [];

            // The rollout of the published packages and its publish date are not content of the copy.
            foreach (var name in new[] { "packageDeliveryOptions", _publishMode, "targetPublishDate" })
                copy.Remove(name);

            return MsSubmissionJson.ContentHash(copy);
        }

        return pending != null && (published == null ? ActivePackages(pending, MsSubmissionTarget.Flight) == 0 && pending[_listings] is not JsonObject { Count: > 0 } : Fingerprint(pending) == Fingerprint(published));
    }

    #region Writing

    private static void WriteTexts(JsonObject submission, JsonObject draft, MsSubmissionTarget target)
    {
        if (draft[_listings] is not JsonObject { Count: > 0 } source)
            return;

        var listings = Child(submission, _listings);

        foreach (var locale in listings.Select(l => l.Key).Where(l => Find(source, l) == null).ToList())
            listings.Remove(locale);

        foreach (var (locale, listing) in source)
        {
            var written = Child(listings, KeyOf(listings, locale) ?? locale);

            if (target == MsSubmissionTarget.Addon)
            {
                CopyTexts(written, listing, _icon);
                continue;
            }

            CopyListing(written, _baseListing, listing?[_baseListing]);

            var overrides = Child(written, _overrides);
            var wanted = listing?[_overrides] as JsonObject ?? [];

            foreach (var platform in overrides.Select(o => o.Key).Where(p => !wanted.ContainsKey(p)).ToList())
                overrides.Remove(platform);

            foreach (var (platform, texts) in wanted)
                CopyListing(overrides, platform, texts);
        }
    }

    private static void CopyListing(JsonObject parent, string name, JsonNode source)
    {
        var listing = Child(parent, name);

        CopyTexts(listing, source, _images);

        if (listing[_images] is not JsonArray)
            listing[_images] = new JsonArray();
    }

    private static void CopyTexts(JsonObject listing, JsonNode source, string fileField)
    {
        foreach (var name in FieldNames(source, listing).Where(n => n != fileField))
            CopyField(listing, source as JsonObject, name);
    }

    private static void WriteImages(JsonObject submission, JsonObject draft, IReadOnlyCollection<MsDraftFile> files)
    {
        var sharesIds = SharesIds(AllImages(draft), AllImages(submission));
        var written = ImageLists(submission).ToDictionary(l => l.Key, l => l.Owner);

        foreach (var (key, owner) in ImageLists(draft))
        {
            // A language or platform the new draft does not have (its texts were not taken over) has no place for images.
            if (!written.TryGetValue(key, out var listing))
                continue;

            listing[_images] = Merge(Objects(listing[_images]), Objects(owner[_images]), sharesIds, files, isPackage: false, (image, entryName) => new JsonObject
            {
                ["fileName"] = entryName,
                ["fileStatus"] = _pendingUpload,
                ["imageType"] = image["imageType"]?.DeepClone(),
                ["description"] = MsSubmissionJson.String(image, "description") ?? string.Empty,
            });
        }
    }

    private static void WritePackages(JsonObject submission, JsonObject draft, MsSubmissionTarget target, MsRecreateDraftDto choice, IReadOnlyCollection<MsDraftFile> files)
    {
        var field = MsSubmissionJson.PackagesField(target);

        if (choice.Packages)
        {
            var wanted = Packages(draft, target).ToList();

            submission[field] = Merge(Packages(submission, target), wanted, SharesIds(wanted, Packages(submission, target)), files, isPackage: true, (package, entryName) => new JsonObject
            {
                ["fileName"] = entryName,
                ["fileStatus"] = _pendingUpload,
                ["minimumDirectXVersion"] = MsSubmissionJson.String(package, "minimumDirectXVersion") ?? "None",
                ["minimumSystemRam"] = MsSubmissionJson.String(package, "minimumSystemRam") ?? "None",
            });

            var rollout = MsSubmissionJson.ReadRollout(draft);
            var current = MsSubmissionJson.ReadRollout(submission);

            if (rollout != null && RolloutOf(rollout) != RolloutOf(current))
                MsSubmissionJson.WriteRollout(submission, RolloutOf(rollout));
        }

        foreach (var package in Packages(submission, target).Where(p => IsUnwanted(p, choice)))
            package["fileStatus"] = _pendingDelete;
    }

    /// <summary>
    /// The images or packages of the new draft in the old draft's order: known ones by reference, files storeasy has as new
    /// uploads, and the ones the old draft no longer had marked for removal.
    /// </summary>
    private static JsonArray Merge(IEnumerable<JsonObject> current,
                                   IEnumerable<JsonObject> wanted,
                                   bool sharesIds,
                                   IReadOnlyCollection<MsDraftFile> files,
                                   bool isPackage,
                                   Func<JsonObject, string, JsonObject> upload)
    {
        var existing = current.ToList();
        var used = new HashSet<JsonObject>(ReferenceEqualityComparer.Instance);
        var merged = new JsonArray();

        foreach (var item in wanted)
        {
            var entryName = EntryNameOf(item, files, isPackage);
            var known = Match(item, existing, sharesIds) ?? existing.FirstOrDefault(e => entryName != null && Name(e) == entryName);

            if (known != null)
            {
                if (!used.Add(known))
                    continue;

                var copy = known.DeepClone().AsObject();

                if (IsDeleted(item))
                    copy["fileStatus"] = _pendingDelete;

                if (!isPackage && item["description"] != null)
                    copy["description"] = item["description"].DeepClone();

                merged.Add(copy);
            }
            else if (!IsDeleted(item) && entryName != null)
            {
                merged.Add(upload(item, entryName));
            }
        }

        foreach (var item in existing.Where(e => !used.Contains(e) && MsSubmissionJson.String(e, "fileStatus") != _pendingUpload))
        {
            var copy = item.DeepClone().AsObject();

            copy["fileStatus"] = _pendingDelete;
            merged.Add(copy);
        }

        return merged;
    }

    private static void CopyField(JsonObject submission, JsonObject draft, string name)
    {
        if (draft != null && draft.TryGetPropertyValue(name, out var value))
            submission[name] = value?.DeepClone();
        else
            submission.Remove(name);
    }

    private static bool CanWritePrice(JsonObject draft, JsonObject submission)
        => MsSubmissionJson.IsKnownPriceTier(MsSubmissionJson.String(draft?[_pricing], "priceId"))
           && (submission?[_pricing] == null || MsSubmissionJson.IsKnownPriceTier(MsSubmissionJson.String(submission[_pricing], "priceId")));

    #endregion

    #region Diff

    private static void AddListingItems(List<MsPlanItemDto> items, JsonObject draft, JsonObject published, JsonObject result, MsSubmissionTarget target)
    {
        var fileField = target == MsSubmissionTarget.Addon ? _icon : _images;
        var (before, original, after) = (draft[_listings] as JsonObject ?? [], published?[_listings] as JsonObject ?? [], result[_listings] as JsonObject ?? []);

        foreach (var locale in FieldNames(before, original).Select(l => l.ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal))
        {
            var (d, p, r) = (Find(before, locale), Find(original, locale), Find(after, locale));

            if (d == null)
            {
                // The old draft dropped the language.
                Compare(items, locale, "language", null, locale, r == null ? null : locale);
                continue;
            }

            if (target == MsSubmissionTarget.Addon)
            {
                CompareTexts(items, locale, d, p, r, _icon);
                Compare(items, locale, _icon, d[_icon]?["fileName"], p?[_icon]?["fileName"], r?[_icon]?["fileName"]);
                continue;
            }

            CompareTexts(items, locale, d[_baseListing], p?[_baseListing], r?[_baseListing], fileField);

            foreach (var platform in FieldNames(d[_overrides], p?[_overrides]))
                Compare(items, locale, $"{_overrides}.{platform}", TextsOf(d[_overrides]?[platform]), TextsOf(p?[_overrides]?[platform]), TextsOf(r?[_overrides]?[platform]));
        }
    }

    private static void CompareTexts(List<MsPlanItemDto> items, string locale, JsonNode draft, JsonNode published, JsonNode result, string fileField)
    {
        foreach (var name in FieldNames(draft, published).Where(n => n != fileField))
            Compare(items, locale, name switch { "releaseNotes" => "whatsNew", "keywords" => "searchTerms", _ => name }, draft?[name], published?[name], result?[name]);
    }

    private static JsonNode TextsOf(JsonNode listing)
    {
        if (listing?.DeepClone() is not JsonObject texts)
            return null;

        texts.Remove(_images);

        return texts;
    }

    private static void AddImageItems(List<MsPlanItemDto> items, JsonObject draft, JsonObject published, JsonObject result, IReadOnlyCollection<MsDraftFile> files)
    {
        var sharesIds = SharesIds(AllImages(draft), AllImages(published));
        var original = ImagesByList(published);
        var after = ImagesByList(result);

        foreach (var (key, images) in ImagesByList(draft))
        {
            var locale = key.Split('|')[0];
            var had = original.GetValueOrDefault(key) ?? [];
            var has = after.GetValueOrDefault(key) ?? [];
            var seen = new HashSet<JsonObject>(ReferenceEqualityComparer.Instance);

            foreach (var image in images)
            {
                var known = Match(image, had, sharesIds);

                if (known != null)
                {
                    seen.Add(known);

                    if (!IsDeleted(image))
                    {
                        Compare(items, locale, "imageCaption", image["description"], known["description"], has.FirstOrDefault(i => SameFile(i, known))?["description"]);
                        continue;
                    }

                    AddRemoval(items, locale, ImageType(image), known, has);
                }
                else if (!IsDeleted(image))
                {
                    AddFile(items, locale, ImageType(image), image, has, files, isPackage: false);
                }
            }

            foreach (var image in had.Where(i => !seen.Contains(i)))
                AddRemoval(items, locale, ImageType(image), image, has);
        }
    }

    private static void AddPackageItems(List<MsPlanItemDto> items, JsonObject draft, JsonObject published, JsonObject result, MsSubmissionTarget target, MsRecreateDraftDto choice, IReadOnlyCollection<MsDraftFile> files)
    {
        var packages = Packages(draft, target).ToList();
        var original = Packages(published, target).ToList();
        var after = Packages(result, target).ToList();
        var sharesIds = SharesIds(packages, original);
        var shipped = packages.Where(p => !IsDeleted(p)).Select(p => Match(p, original, sharesIds)).Where(p => p != null).ToHashSet(ReferenceEqualityComparer.Instance);

        foreach (var package in original)
        {
            if (shipped.Contains(package) && after.Any(p => SameFile(p, package) && !IsDeleted(p)))
                items.Add(Item(Kept, null, "package", Label(package), Label(package), "update"));
            else
                AddRemoval(items, null, "package", package, after, label: true);
        }

        foreach (var package in packages.Where(p => !IsDeleted(p) && Match(p, original, sharesIds) == null))
        {
            if (IsUnwanted(package, choice))
                items.Add(Item(Removed, null, "package", Label(package), null, "remove"));
            else
                AddFile(items, null, "package", package, after, files, isPackage: true);
        }

        var (before, was, now) = (RolloutOf(MsSubmissionJson.ReadRollout(draft)), RolloutOf(MsSubmissionJson.ReadRollout(published)), RolloutOf(MsSubmissionJson.ReadRollout(result)));

        Compare(items, null, "packageRolloutPercentage", before, was, now);
    }

    /// <summary>
    /// An image or package the old draft no longer had: gone from the new draft too, or back because that part is not taken
    /// over.
    /// </summary>
    private static void AddRemoval(List<MsPlanItemDto> items, string locale, string field, JsonObject file, List<JsonObject> after, bool label = false)
    {
        var name = label ? Label(file) : Name(file);

        items.Add(after.Any(f => SameFile(f, file) && !IsDeleted(f))
            ? Item(Lost, locale, field, null, name, "add")
            : Item(Removed, locale, field, name, null, "remove"));
    }

    private static void AddFile(List<MsPlanItemDto> items, string locale, string field, JsonObject file, List<JsonObject> after, IReadOnlyCollection<MsDraftFile> files, bool isPackage)
    {
        var entryName = EntryNameOf(file, files, isPackage);

        items.Add(entryName != null && after.Any(f => Name(f) == entryName)
            ? Item(Reuploaded, locale, field, Label(file), entryName, "update")
            : Item(Lost, locale, field, Label(file), null, "remove"));
    }

    private static void Compare(List<MsPlanItemDto> items, string locale, string field, JsonNode draft, JsonNode published, JsonNode result)
    {
        if (Same(draft, published))
            return;

        var kept = Same(draft, result);

        // Certification notes often hold a test account; plans and the audit log show only that they differ.
        var (before, after) = field == _notes ? (Mask(draft), Mask(result)) : (Text(draft), Text(result));

        items.Add(Item(kept ? Kept : Lost, locale, field, before, after, before == null ? kept ? "remove" : "add" : after == null ? "remove" : "update"));
    }

    private static MsPlanItemDto Item(string group, string locale, string field, string before, string after, string action) => new()
    {
        Group = group,
        Locale = locale,
        Field = field,
        Before = MsChangePlanner.Shorten(before),
        After = MsChangePlanner.Shorten(after),
        Action = action,
    };

    #endregion

    #region Nodes

    /// <summary>
    /// Finds the same image or package in another submission: by the store's id, or by file name and version when the store
    /// gave the copy new ids (<paramref name="sharesIds"/>). A file still to be uploaded is never one of the store's.
    /// </summary>
    private static JsonObject Match(JsonObject item, IEnumerable<JsonObject> candidates, bool sharesIds)
    {
        if (MsSubmissionJson.String(item, "fileStatus") == _pendingUpload)
            return null;

        var known = candidates.Where(c => MsSubmissionJson.String(c, "fileStatus") != _pendingUpload);

        return sharesIds && Id(item) is { } id ? known.FirstOrDefault(c => Id(c) == id) : known.FirstOrDefault(c => SameName(c, item));
    }

    /// <summary>
    /// Whether the store kept the file ids when it copied the submission.
    /// </summary>
    private static bool SharesIds(IEnumerable<JsonObject> items, IEnumerable<JsonObject> candidates)
    {
        var ids = candidates.Select(Id).Where(id => id != null).ToHashSet(StringComparer.Ordinal);

        return items.Any(i => Id(i) is { } id && ids.Contains(id));
    }

    private static string EntryNameOf(JsonObject file, IReadOnlyCollection<MsDraftFile> files, bool isPackage)
        => files.FirstOrDefault(f => f.IsPackage == isPackage && f.FileName == Name(file))?.EntryName;

    private static bool SameFile(JsonObject left, JsonObject right) => Id(left) != null && Id(right) != null ? Id(left) == Id(right) : SameName(left, right);

    private static bool SameName(JsonObject left, JsonObject right) => Name(left) == Name(right) && MsSubmissionJson.String(left, "version") == MsSubmissionJson.String(right, "version");

    private static string Id(JsonObject file) => MsSubmissionJson.String(file, "id") is { Length: > 0 } id ? id : null;

    private static string Name(JsonObject file) => MsSubmissionJson.String(file, "fileName");

    private static string Label(JsonObject package) => $"{Name(package)} {MsSubmissionJson.String(package, "version")}".Trim();

    private static string ImageType(JsonObject image) => MsSubmissionJson.String(image, "imageType") ?? "image";

    private static bool IsDeleted(JsonObject file) => MsSubmissionJson.String(file, "fileStatus") == _pendingDelete;

    private static bool IsUnwanted(JsonObject package, MsRecreateDraftDto choice) => choice.RemovePackageFileNames?.Contains(Name(package)) == true;

    private static IEnumerable<JsonObject> Objects(JsonNode array) => MsSubmissionJson.Array(array).OfType<JsonObject>();

    private static IEnumerable<JsonObject> Packages(JsonObject submission, MsSubmissionTarget target) => Objects(submission?[MsSubmissionJson.PackagesField(target)]);

    /// <summary>
    /// The image lists of an app submission: one per language, and one per platform override of it.
    /// </summary>
    private static IEnumerable<(string Key, JsonObject Owner)> ImageLists(JsonObject submission)
    {
        foreach (var (locale, listing) in submission?[_listings] as JsonObject ?? [])
        {
            var key = locale.ToLowerInvariant();

            if (listing?[_baseListing] is JsonObject baseListing)
                yield return (key, baseListing);

            foreach (var (platform, texts) in listing?[_overrides] as JsonObject ?? [])
            {
                if (texts is JsonObject owner)
                    yield return ($"{key}|{platform}", owner);
            }
        }
    }

    private static Dictionary<string, List<JsonObject>> ImagesByList(JsonObject submission) => ImageLists(submission).ToDictionary(l => l.Key, l => Objects(l.Owner[_images]).ToList());

    private static List<JsonObject> AllImages(JsonObject submission) => [.. ImageLists(submission).SelectMany(l => Objects(l.Owner[_images]))];

    private static IEnumerable<string> FieldNames(JsonNode first, JsonNode second)
        => ((first as JsonObject)?.Select(p => p.Key) ?? []).Union((second as JsonObject)?.Select(p => p.Key) ?? [], StringComparer.Ordinal).ToList();

    private static IEnumerable<string> MetadataFields(JsonObject first, JsonObject second) => FieldNames(first, second).Where(n => !_notMetadata.Contains(n));

    private static double? RolloutOf(MsRolloutDto rollout) => rollout?.IsPackageRollout == true ? rollout.Percentage : null;

    private static string KeyOf(JsonObject parent, string name) => parent.Select(p => p.Key).FirstOrDefault(k => k.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static JsonNode Find(JsonObject parent, string name) => KeyOf(parent, name) is { } key ? parent[key] : null;

    private static JsonObject Child(JsonObject parent, string name)
    {
        if (parent[name] is JsonObject child)
            return child;

        child = [];
        parent[name] = child;

        return child;
    }

    private static bool Same(JsonNode left, JsonNode right) => JsonNode.DeepEquals(left, right) || (string.IsNullOrEmpty(Text(left)) && string.IsNullOrEmpty(Text(right)));

    private static string Mask(JsonNode node) => string.IsNullOrEmpty(Text(node)) ? null : "***";

    private static string Text(JsonNode node) => node switch
    {
        null => null,
        JsonValue value when value.TryGetValue<string>(out var text) => text,
        JsonArray array when array.All(i => i is JsonValue) => string.Join(" | ", array.Select(Text)),
        _ => node.ToJsonString(),
    };

    #endregion
}
