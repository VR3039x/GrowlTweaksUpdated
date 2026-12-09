using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

namespace GrowlTweaksUpdated;

public static class Program
{
    /// <summary>Growl's plugin name. Identical in the loose and the BSA build.</summary>
    public static readonly ModKey GrowlKey = ModKey.FromFileName("Growl - Werebeasts of Skyrim.esp");

    /// <summary>The 2020 tweak plugin whose intent is re-applied.</summary>
    public static readonly ModKey TweaksKey = ModKey.FromFileName("growltweak.esp");

    public static async Task<int> Main(string[] args)
    {
        // Offline mode: load both plugins from disk, run the merge, report. No Synthesis, no MO2.
        if (args.Any(a => a.Equals("--offline", StringComparison.OrdinalIgnoreCase)))
        {
            var paths = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();
            return OfflineHarness.Run(paths);
        }

        // Normal mode: Synthesis drives the pipeline and names the output itself.
        return await SynthesisPipeline.Instance
            .AddRunnabilityCheck(CheckRunnability)
            .AddPatch<ISkyrimMod, ISkyrimModGetter>(RunPatch)
            .SetTypicalOpen(GameRelease.SkyrimSE, "GrowlTweaksUpdated.esp")
            .Run(args);
    }

    /// <summary>
    /// Runs before a patch run, so a missing requirement blocks the user immediately instead of
    /// surfacing after earlier patchers in the group have already spent minutes.
    /// </summary>
    public static void CheckRunnability(IRunnabilityState state)
    {
        state.LoadOrder.AssertListsMods(
            new[] { GrowlKey, TweaksKey },
            "This patcher reads Growl and Growl Tweaks. Enable both, and place this patch after them.");
    }

    public static void RunPatch(IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        if (!state.LoadOrder.TryGetIfEnabledAndExists(GrowlKey, out var growl))
        {
            Console.WriteLine($"[growl] ERROR {GrowlKey.FileName} missing or disabled. Nothing to do.");
            return;
        }
        if (!state.LoadOrder.TryGetIfEnabledAndExists(TweaksKey, out var tweaks))
        {
            Console.WriteLine($"[growl] ERROR {TweaksKey.FileName} missing or disabled. Nothing to do.");
            return;
        }

        Merge(growl, tweaks, state.PatchMod, PatcherConfig.Default());
    }

    /// <summary>
    /// The whole patch, with no dependency on Synthesis, so the offline mode can run it against
    /// plugins loaded straight from disk.
    /// </summary>
    public static void Merge(
        ISkyrimModGetter growl,
        ISkyrimModGetter tweaks,
        ISkyrimMod patchMod,
        PatcherConfig cfg)
    {
        Console.WriteLine($"[growl] base {GrowlKey.FileName}  perks={growl.Perks.Count} spells={growl.Spells.Count}");
        Console.WriteLine($"[growl] delta {TweaksKey.FileName}  perks={tweaks.Perks.Count} spells={tweaks.Spells.Count}");

        MergePerks(patchMod, growl, tweaks, cfg);
        MergeSpells(patchMod, growl, tweaks, cfg);

        // Deliberate: the 11 records growltweak.esp owns outright (its Moon Well effects, spells
        // and messages) are NOT copied. Copying them would give them new FormKeys inside the patch
        // and silently break the references between them. They have no Growl counterpart, so
        // leaving them in place costs nothing and keeps the plugin a pure delta.
        Console.WriteLine("[growl] Tweaks-owned records left in growltweak.esp on purpose");

        Console.WriteLine("[growl] done");
    }

    private static void MergePerks(
        ISkyrimMod patchMod,
        ISkyrimModGetter growl,
        ISkyrimModGetter tweaks,
        PatcherConfig cfg)
    {
        var n = 0;
        foreach (var tw in tweaks.Perks)
        {
            if (tw.FormKey.ModKey == TweaksKey) continue;   // new record, not an override
            if (cfg.ShouldSkip(tw.EditorID)) { Console.WriteLine($"[perk] skip {tw.FormKey}"); continue; }
            if (!growl.Perks.TryGetValue(tw.FormKey, out var gr))
            {
                Console.WriteLine($"[perk] WARN {tw.FormKey} overrides something outside Growl, ignored");
                continue;
            }

            var patch = patchMod.Perks.GetOrAddAsOverride(gr);
            var (added, replaced, kept) = PerkMerger.Merge(gr, tw, patch, cfg);
            n++;
            Console.WriteLine($"[perk] {patch.EditorID ?? tw.FormKey.ToString()}  base=Growl  added={added} replaced={replaced} keptGrowl={kept}");
        }
        Console.WriteLine($"[growl] perks merged: {n}");
    }

    private static void MergeSpells(
        ISkyrimMod patchMod,
        ISkyrimModGetter growl,
        ISkyrimModGetter tweaks,
        PatcherConfig cfg)
    {
        var n = 0;
        foreach (var tw in tweaks.Spells)
        {
            if (tw.FormKey.ModKey == TweaksKey) continue;   // new record, not an override
            if (cfg.ShouldSkip(tw.EditorID)) { Console.WriteLine($"[spell] skip {tw.FormKey}"); continue; }
            if (!growl.Spells.TryGetValue(tw.FormKey, out var gr))
            {
                Console.WriteLine($"[spell] WARN {tw.FormKey} overrides something outside Growl, ignored");
                continue;
            }

            var patch = patchMod.Spells.GetOrAddAsOverride(gr);
            var (added, kept) = SpellMerger.Merge(gr, tw, patch, cfg);
            n++;
            Console.WriteLine($"[spell] {patch.EditorID ?? tw.FormKey.ToString()}  base=Growl  added={added} keptGrowl={kept}");
        }
        Console.WriteLine($"[growl] spells merged: {n}");
    }
}