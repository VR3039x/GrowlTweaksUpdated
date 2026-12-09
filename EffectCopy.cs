using Mutagen.Bethesda.Skyrim;

namespace GrowlTweaksUpdated;

/// <summary>
/// Copies perk effects and spell effects out of one plugin into another.
///
/// Mutagen only offers DeepCopy per concrete type, and APerkEffect is abstract, so the copy is a
/// switch over the getter interfaces. An unknown effect type is skipped and reported rather than
/// guessed at, so a future Growl that adds a new effect shape shows up in the log instead of
/// silently producing a wrong perk.
/// </summary>
public static class EffectCopy
{
    public static APerkEffect? PerkEffect(IAPerkEffectGetter src)
    {
        switch (src)
        {
            case IPerkEntryPointModifyValueGetter g: return PerkEntryPointModifyValueMixIn.DeepCopy(g);
            case IPerkEntryPointModifyValuesGetter g: return PerkEntryPointModifyValuesMixIn.DeepCopy(g);
            case IPerkEntryPointModifyActorValueGetter g: return PerkEntryPointModifyActorValueMixIn.DeepCopy(g);
            case IPerkEntryPointAbsoluteValueGetter g: return PerkEntryPointAbsoluteValueMixIn.DeepCopy(g);
            case IPerkEntryPointAddActivateChoiceGetter g: return PerkEntryPointAddActivateChoiceMixIn.DeepCopy(g);
            case IPerkEntryPointAddLeveledItemGetter g: return PerkEntryPointAddLeveledItemMixIn.DeepCopy(g);
            case IPerkEntryPointAddRangeToValueGetter g: return PerkEntryPointAddRangeToValueMixIn.DeepCopy(g);
            case IPerkEntryPointSelectSpellGetter g: return PerkEntryPointSelectSpellMixIn.DeepCopy(g);
            case IPerkEntryPointSelectTextGetter g: return PerkEntryPointSelectTextMixIn.DeepCopy(g);
            case IPerkEntryPointSetTextGetter g: return PerkEntryPointSetTextMixIn.DeepCopy(g);
            case IPerkAbilityEffectGetter g: return PerkAbilityEffectMixIn.DeepCopy(g);
            case IPerkQuestEffectGetter g: return PerkQuestEffectMixIn.DeepCopy(g);
            default:
                Console.WriteLine($"[copy] SKIP unknown perk effect type {src.GetType().Name}");
                return null;
        }
    }

    public static Effect? SpellEffect(IEffectGetter src) => EffectMixIn.DeepCopy(src);
}