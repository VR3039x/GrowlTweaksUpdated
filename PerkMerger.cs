using Mutagen.Bethesda.Skyrim;

namespace GrowlTweaksUpdated;

public static class PerkMerger
{
    public static (int added, int replaced, int kept) Merge(
        IPerkGetter growl,
        IPerkGetter tweaks,
        Perk patch,
        PatcherConfig cfg)
    {
        var preferTweaks = cfg.PreferTweaks(growl.EditorID);
        var added = 0;
        var replaced = 0;
        var kept = 0;
        foreach (var src in tweaks.Effects)
        {
            var index = FindSlot(patch, src);
            if (index >= 0 && (!preferTweaks || patch.Effects[index].Equals(src)))
            {
                kept++;
                continue;
            }

            if (EffectCopy.PerkEffect(src) is not { } copy) continue;
            if (index < 0)
            {
                patch.Effects.Add(copy);
                added++;
            }
            else
            {
                patch.Effects[index] = copy;
                replaced++;
            }
        }
        return (added, replaced, kept);
    }

    // Small effect lists: compare in place instead of allocating a string key per entry.
    private static int FindSlot(Perk patch, IAPerkEffectGetter candidate)
    {
        for (var i = 0; i < patch.Effects.Count; i++)
        {
            var existing = patch.Effects[i];
            var same = (existing, candidate) switch
            {
                (IAPerkEntryPointEffectGetter a, IAPerkEntryPointEffectGetter b) =>
                    a.EntryPoint == b.EntryPoint && a.Rank == b.Rank &&
                    a.Priority == b.Priority && a.PerkConditionTabCount == b.PerkConditionTabCount &&
                    a.Conditions.SequenceEqual(b.Conditions),
                (IPerkAbilityEffectGetter a, IPerkAbilityEffectGetter b) =>
                    a.Ability.FormKey == b.Ability.FormKey,
                _ => existing.Equals(candidate)
            };
            if (same) return i;
        }
        return -1;
    }
}
