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

    public static PatcherConfig Default()
    {
        var cfg = new PatcherConfig();

        // Lycanthropic Regeneration lowered to 0.5% and 1%. Structure is identical to 3.7.2, so
        // the only thing at stake is the magnitude. Opted in because that is the whole point of
        // the tweak, and the numbers are documented in HANDOFF.md.
        cfg.PreferTweaksValues.Add("HRI_PerkTree_2_Perk_LycanthropicRegeneration_1");
        cfg.PreferTweaksValues.Add("HRI_PerkTree_2_Perk_LycanthropicRegeneration_2");

        // These are the vanilla Dawnguard perks Growl repurposed, and 3.7.2 redesigned them.
        // Merging Tweaks' 2020 entry points on top leaves both sets live, which means crit damage
        // and armour penetration stack twice. Skipped by default; opt in below only after
        // comparing the two versions side by side in xEdit.
        cfg.Skip.Add("HRI_PerkTree_0_Perk_BestialStrength_2");
        cfg.Skip.Add("HRI_PerkTree_0_Perk_BestialStrength_3");
        cfg.Skip.Add("HRI_PerkTree_0_Perk_BestialStrength_4");

        return cfg;
    }

    public bool PreferTweaks(string? a_editorId) =>
        a_editorId is not null && PreferTweaksValues.Contains(a_editorId);

    public bool ShouldSkip(string? a_editorId) =>
        a_editorId is not null && Skip.Contains(a_editorId);
}