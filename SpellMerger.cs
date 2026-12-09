using Mutagen.Bethesda.Skyrim;

namespace GrowlTweaksUpdated;

/// <summary>
/// Merges one spell. Identity of an effect is its base magic effect plus its slot order is not
/// meaningful, so the key is the base effect only. Growl's effects are kept; Tweaks contributes
/// only effects whose base effect Growl does not already have.
/// </summary>
public static class SpellMerger
{
    public static (int added, int kept) Merge(
        ISpellGetter growl,
        ISpellGetter tweaks,
        Spell patch,
        PatcherConfig cfg)
    {
        var preferTweaks = cfg.PreferTweaks(growl.EditorID);
        var existing = patch.Effects.Select(e => e.BaseEffect.FormKey).ToHashSet();

        var added = 0;
        var kept = 0;

        foreach (var src in tweaks.Effects)
        {
            var key = src.BaseEffect.FormKey;

            if (existing.Contains(key))
            {
                if (!preferTweaks)
                {
                    kept++;
                    continue;
                }

                var idx = patch.Effects
                    .Select((e, i) => (e, i))
                    .Where(x => x.e.BaseEffect.FormKey == key)
                    .Select(x => x.i)
                    .DefaultIfEmpty(-1)
                    .First();
                if (idx >= 0)
                {
                    var swap = EffectCopy.SpellEffect(src);
                    if (swap is null)
                    {
                        continue;
                    }
                    patch.Effects.RemoveAt(idx);
                    patch.Effects.Insert(idx, swap);
                    added++;
                    continue;
                }
            }

            var copy = EffectCopy.SpellEffect(src);
            if (copy is null)
            {
                continue;
            }
            patch.Effects.Add(copy);
            existing.Add(key);
            added++;
        }

        return (added, kept);
    }
}
