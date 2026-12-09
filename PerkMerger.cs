using System.Text;
using Mutagen.Bethesda.Skyrim;

namespace GrowlTweaksUpdated;

/// <summary>
/// Merges one perk. Growl's current record is the base, so nothing Enai changed is lost.
///
/// A perk can hold several entry points that look identical by type and rank and differ only in
/// their conditions. Rampage is exactly that shape: four entries, all ModAttackDamage, separated
/// by condition. So the identity of a slot is the entry point type, rank, priority, tab count and
/// the condition signature, never the type alone.
///
/// Two slots are the same slot when those agree, which means a value-only difference collapses to
/// one slot and Growl's value wins. Distinct conditions keep both.
/// </summary>
public static class PerkMerger
{
    public static (int added, int replaced, int kept) Merge(
        IPerkGetter growl,
        IPerkGetter tweaks,
        Perk patch,
        PatcherConfig cfg)
    {
        var preferTweaks = cfg.PreferTweaks(growl.EditorID);

        // slot key -> index in patch.Effects
        var slots = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < patch.Effects.Count; i++)
        {
            if (patch.Effects[i] is IAPerkEntryPointEffectGetter ep)
            {
                slots[SlotKey(ep)] = i;
            }
        }

        var added = 0;
        var replaced = 0;
        var kept = 0;

        foreach (var src in tweaks.Effects)
        {
            if (src is IAPerkEntryPointEffectGetter ep)
            {
                var key = SlotKey(ep);

                if (slots.TryGetValue(key, out var idx))
                {
                    if (!preferTweaks)
                    {
                        kept++;
                        continue;
                    }

                    var swap = EffectCopy.PerkEffect(src);
                    if (swap is null)
                    {
                        continue;
                    }
                    patch.Effects.RemoveAt(idx);
                    patch.Effects.Insert(idx, swap);
                    replaced++;
                    continue;
                }

                var copy = EffectCopy.PerkEffect(src);
                if (copy is null)
                {
                    continue;
                }
                slots[key] = patch.Effects.Count;
                patch.Effects.Add(copy);
                added++;
                continue;
            }

            // Non entry point effects: ability and quest effects. These carry the spell link, so
            // identity is the type plus that link, never the type alone.
            var sameIdx = -1;
            for (var i = 0; i < patch.Effects.Count; i++)
            {
                if (SameEffectKind(patch.Effects[i], src))
                {
                    sameIdx = i;
                    break;
                }
            }

            if (sameIdx >= 0)
            {
                if (!preferTweaks)
                {
                    kept++;
                    continue;
                }

                var swapAbility = EffectCopy.PerkEffect(src);
                if (swapAbility is null)
                {
                    continue;
                }
                patch.Effects.RemoveAt(sameIdx);
                patch.Effects.Insert(sameIdx, swapAbility);
                replaced++;
                continue;
            }

            var other = EffectCopy.PerkEffect(src);
            if (other is null)
            {
                continue;
            }
            patch.Effects.Add(other);
            added++;
        }

        return (added, replaced, kept);
    }

    /// <summary>Same concrete type, and for ability effects the same spell link.</summary>
    private static bool SameEffectKind(APerkEffect existing, IAPerkEffectGetter candidate)
    {
        if (existing.GetType() != candidate.GetType())
        {
            return false;
        }

        if (existing is IPerkAbilityEffectGetter a && candidate is IPerkAbilityEffectGetter b)
        {
            return a.Ability.FormKey == b.Ability.FormKey;
        }

        return existing.Equals(candidate);
    }

    private static string SlotKey(IAPerkEntryPointEffectGetter e)
    {
        var sb = new StringBuilder(96);
        sb.Append((int)e.EntryPoint)
          .Append('/').Append(e.Rank)
          .Append('/').Append(e.Priority)
          .Append('/').Append(e.PerkConditionTabCount);

        foreach (var tab in e.Conditions)
        {
            sb.Append("|t").Append(tab.RunOnTabIndex);
            foreach (var c in tab.Conditions)
            {
                sb.Append(",f").Append((int)c.Data.Function)
                  .Append("o").Append((int)c.CompareOperator);
            }
        }
        return sb.ToString();
    }
}