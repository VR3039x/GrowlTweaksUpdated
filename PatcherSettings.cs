using Newtonsoft.Json;

namespace GrowlTweaksUpdated;

/// <summary>
/// The user-editable half of the patcher, surfaced by Synthesis under its Settings button.
///
/// Lists rather than sets, because the Settings UI has to round-trip the values through JSON and a
/// set has no comparer to preserve. Matching is case-insensitive once these reach
/// <see cref="PatcherConfig"/>, so the casing a user types does not matter.
///
/// <c>ObjectCreationHandling.Replace</c> matters: a JSON deserializer otherwise appends the saved
/// values to these pre-seeded defaults instead of replacing them, which doubles the rows the
/// Settings UI shows. Behaviour would survive it, because <see cref="PatcherConfig"/> collapses
/// everything into case-insensitive sets, but the display would not.
/// </summary>
public sealed class PatcherSettings
{
    /// <summary>
    /// EditorIDs whose values override Growl's, instead of Growl's values being kept.
    ///
    /// These are the regeneration spells, not the perks that link to them: the perk only holds an
    /// ability effect, and the magnitude lives on the spell's effects.
    /// </summary>
    [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
    public List<string> PreferTweaksValues { get; set; } = new()
    {
        "HRI_Mortal_Spell_Beastblood_RegenerateHealthAndStamina_Ab_1",
        "HRI_Mortal_Spell_Beastblood_RegenerateHealthAndStamina_Ab_2",
    };

    /// <summary>
    /// EditorIDs to skip entirely.
    ///
    /// These are the vanilla Dawnguard perks Growl repurposed, and 3.7.2 redesigned them. Merging
    /// Tweaks' 2020 entry points on top leaves both sets live, which means crit damage and armour
    /// penetration stack twice. Off by default; only enable after comparing both versions in xEdit.
    /// </summary>
    [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
    public List<string> Skip { get; set; } = new()
    {
        "HRI_PerkTree_0_Perk_BestialStrength_2",
        "HRI_PerkTree_0_Perk_BestialStrength_3",
        "HRI_PerkTree_0_Perk_BestialStrength_4",
    };
}
