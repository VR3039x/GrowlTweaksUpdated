using Mutagen.Bethesda.Skyrim;

namespace GrowlTweaksUpdated;

public static class SpellMerger
{
    public static (int added, int kept) Merge(
        ISpellGetter growl,
        ISpellGetter tweaks,
        Spell patch,
        PatcherConfig cfg)
    {
        var preferTweaks = cfg.PreferTweaks(growl.EditorID);
        var added = 0;
        var kept = 0;
        foreach (var src in tweaks.Effects)
        {
            var match = FindSlot(patch, src);
            if (match is null)
            {
                if (EffectCopy.SpellEffect(src) is { } copy)
                {
                    patch.Effects.Add(copy);
                    added++;
                }
                continue;
            }

            if (preferTweaks && match.Data is { } data && src.Data is { } values)
            {
                // Keep the current spell's duration, area and conditions.
                data.Magnitude = values.Magnitude;
            }
            else
            {
                kept++;
            }
        }
        return (added, kept);
    }

    internal static Effect? FindSlot(Spell spell, IEffectGetter source)
    {
        // Drawbacks uses the same magic effect for opposite perk conditions.
        foreach (var effect in spell.Effects)
        {
            if (effect.BaseEffect.FormKey == source.BaseEffect.FormKey &&
                ((IEffectGetter)effect).Conditions.SequenceEqual(source.Conditions))
                return effect;
        }
        return null;
    }
}
