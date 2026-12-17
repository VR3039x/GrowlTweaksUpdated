namespace GrowlTweaksUpdated;

/// <summary>
/// Which records the patcher may take values from, instead of only appending.
///
/// Default policy is additive: anything Growl already has wins, and Tweaks only contributes
/// entries Growl lacks. That is what makes the patch safe across Growl updates, because a value
/// Enai changed in 2026 is never replaced by a 2020 value.
///
/// Records listed in <see cref="PreferTweaksValues"/> are the exception: for those the patcher
/// starts from Tweaks and keeps Growl only where Tweaks has nothing.
///
/// Keyed by EditorID, not FormID. Growl's plugin stores its own records with a load index baked
/// into the raw ID, and Mutagen normalises that on read, so raw IDs are not portable between
/// tools. EditorIDs are stable and survive a Growl update.
/// </summary>
public sealed class PatcherConfig
{
    /// <summary>EditorIDs where Tweaks values win.</summary>
    public HashSet<string> PreferTweaksValues { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>EditorIDs to skip entirely.</summary>
    public HashSet<string> Skip { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The shipped defaults. Offline mode uses these directly, so its behaviour never depends on a
    /// settings file that only Synthesis can produce.
    /// </summary>
    public static PatcherConfig Default() => FromSettings(new PatcherSettings());

    /// <summary>Builds the merge policy from whatever the user configured in Synthesis.</summary>
    public static PatcherConfig FromSettings(PatcherSettings settings)
    {
        var cfg = new PatcherConfig();

        foreach (var id in settings.PreferTweaksValues)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                cfg.PreferTweaksValues.Add(id.Trim());
            }
        }

        foreach (var id in settings.Skip)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                cfg.Skip.Add(id.Trim());
            }
        }

        return cfg;
    }

    public bool PreferTweaks(string? a_editorId) =>
        a_editorId is not null && PreferTweaksValues.Contains(a_editorId);

    public bool ShouldSkip(string? a_editorId) =>
        a_editorId is not null && Skip.Contains(a_editorId);
}