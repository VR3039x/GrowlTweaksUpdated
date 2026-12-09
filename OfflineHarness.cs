using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using MasterRef = Mutagen.Bethesda.Plugins.Records.MasterReference;

namespace GrowlTweaksUpdated;

/// <summary>
/// Offline verification. Loads both plugins straight from disk, runs the same merge the patcher
/// runs, writes a plugin, reads it back, and reports. No Synthesis, no MO2, no game launch.
///
/// Usage: GrowlTweaksUpdated.exe --offline [growl.esp] [growltweak.esp] [out.esp]
/// Exit code 0 on PASS, 2 on FAIL.
/// </summary>
public static class OfflineHarness
{
    public static int Run(string[] args)
    {
        // No machine-specific defaults. Paths come from arguments, then environment variables,
        // then a usage message. A published tool must not assume anyone else's folder layout.
        var growlPath = args.Length > 0
            ? args[0]
            : Environment.GetEnvironmentVariable("GROWL_ESP");

        var tweaksPath = args.Length > 1
            ? args[1]
            : Environment.GetEnvironmentVariable("GROWLTWEAK_ESP");

        var outPath = args.Length > 2
            ? args[2]
            : "GrowlTweaksUpdated.esp";

        if (string.IsNullOrWhiteSpace(growlPath) || string.IsNullOrWhiteSpace(tweaksPath))
        {
            Console.WriteLine("Usage: GrowlTweaksUpdated --offline <path to Growl esp> <path to growltweak.esp> [output.esp]");
            Console.WriteLine();
            Console.WriteLine("Or set GROWL_ESP and GROWLTWEAK_ESP instead of passing arguments.");
            Console.WriteLine("Example:");
            Console.WriteLine(@"  GrowlTweaksUpdated --offline ""D:\\mods\\Growl\\Growl - Werebeasts of Skyrim.esp"" ""D:\\mods\\Growl Tweaks\\growltweak.esp""");
            return 1;
        }

        foreach (var p in new[] { growlPath, tweaksPath })
        {
            if (!File.Exists(p))
            {
                Console.WriteLine($"MISSING {p}");
                return 1;
            }
        }

        Console.WriteLine($"[h] growl  {growlPath}");
        Console.WriteLine($"[h] tweaks {tweaksPath}");

        var growl = SkyrimMod.CreateFromBinary(growlPath, SkyrimRelease.SkyrimSE);
        var tweaks = SkyrimMod.CreateFromBinary(tweaksPath, SkyrimRelease.SkyrimSE);

        var patch = new SkyrimMod(ModKey.FromFileName("GrowlTweaksUpdated.esp"), SkyrimRelease.SkyrimSE);
        patch.ModHeader.MasterReferences.Add(new MasterRef { Master = Program.GrowlKey });
        patch.ModHeader.MasterReferences.Add(new MasterRef { Master = Program.TweaksKey });

        var cfg = PatcherConfig.Default();
        Program.Merge(growl, tweaks, patch, cfg);

        Console.WriteLine();
        Console.WriteLine("=== PERKS  (merged = Growl base + Tweaks additions)");
        var problems = 0;

        foreach (var rec in patch.Perks)
        {
            var tw = tweaks.Perks.FirstOrDefault(x => x.FormKey == rec.FormKey);
            var gr = growl.Perks.FirstOrDefault(x => x.FormKey == rec.FormKey);
            var n = rec.Effects.Count;
            var gn = gr?.Effects.Count ?? 0;
            var tn = tw?.Effects.Count ?? 0;

            // No Growl entry point may be lost. Tweaks entries may legitimately dedupe against an
            // equivalent Growl slot, so the floor is Growl's count, not the maximum.
            var ok = n >= gn;
            // More than either input means an entry was appended that Growl already covers by a
            // different condition signature, which is the shape of a double-dip.
            var suspect = n > Math.Max(gn, tn);
            var note = !ok ? "LOST" : suspect ? "SUSPECT duplicate" : "ok";
            if (!ok) problems++;
            Console.WriteLine($"  {rec.EditorID,-52} merged={n,2} growl={gn,2} tweaks={tn,2} {note}");
        }

        Console.WriteLine();
        Console.WriteLine("=== SPELLS");
        foreach (var rec in patch.Spells)
        {
            var tw = tweaks.Spells.FirstOrDefault(x => x.FormKey == rec.FormKey);
            var gr = growl.Spells.FirstOrDefault(x => x.FormKey == rec.FormKey);
            var n = rec.Effects.Count;
            var gn = gr?.Effects.Count ?? 0;
            var tn = tw?.Effects.Count ?? 0;
            var ok = n >= gn;
            if (!ok) problems++;
            Console.WriteLine($"  {rec.EditorID,-52} merged={n,2} growl={gn,2} tweaks={tn,2} {(ok ? "ok" : "LOST")}");
        }

        Console.WriteLine();
        Console.WriteLine("=== VALUE OVERRIDES (opt-in records, expected to use Tweaks values)");
        foreach (var id in cfg.PreferTweaksValues)
        {
            var rec = patch.Perks.FirstOrDefault(x => string.Equals(x.EditorID, id, StringComparison.OrdinalIgnoreCase));
            var gr = growl.Perks.FirstOrDefault(x => string.Equals(x.EditorID, id, StringComparison.OrdinalIgnoreCase));
            if (rec is null || gr is null)
            {
                Console.WriteLine($"  {id,-52} NOT FOUND in merged or growl");
                problems++;
                continue;
            }
            Console.WriteLine($"  {id,-52} effects merged={rec.Effects.Count} growl={gr.Effects.Count}");
        }

        patch.WriteToBinary(outPath);
        var reread = SkyrimMod.CreateFromBinary(outPath, SkyrimRelease.SkyrimSE);

        Console.WriteLine();
        Console.WriteLine("=== ROUND TRIP");
        Console.WriteLine($"perks  written={patch.Perks.Count} reread={reread.Perks.Count}");
        Console.WriteLine($"spells written={patch.Spells.Count} reread={reread.Spells.Count}");
        Console.WriteLine($"masters: {string.Join(", ", reread.ModHeader.MasterReferences.Select(m => m.Master.FileName))}");
        Console.WriteLine($"file: {outPath}  {new FileInfo(outPath).Length:N0} bytes");
        Console.WriteLine();
        Console.WriteLine(problems == 0 ? "RESULT: PASS" : $"RESULT: FAIL, {problems} problem(s)");
        return problems == 0 ? 0 : 2;
    }
}