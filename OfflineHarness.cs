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
        try
        {
            return RunChecked(args);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Console.Error.WriteLine($"RESULT: FAIL, {ex.GetBaseException().Message}");
            return 2;
        }
    }

    private static int RunChecked(string[] args)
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

        if (args.Length > 3 || string.IsNullOrWhiteSpace(outPath) ||
            !string.Equals(Path.GetExtension(outPath), ".esp", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Expected one output .esp path.");
            return 1;
        }

        outPath = Path.GetFullPath(outPath);
        var key = ModKey.FromFileName(Path.GetFileName(outPath));
        if (key == Program.GrowlKey || key == Program.TweaksKey ||
            outPath.Equals(Path.GetFullPath(growlPath), StringComparison.OrdinalIgnoreCase) ||
            outPath.Equals(Path.GetFullPath(tweaksPath), StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("The output must not replace or share a name with an input plugin.");
            return 1;
        }

        var growl = SkyrimMod.CreateFromBinary(growlPath, SkyrimRelease.SkyrimSE);
        var tweaks = SkyrimMod.CreateFromBinary(tweaksPath, SkyrimRelease.SkyrimSE);
        if (growl.ModKey != Program.GrowlKey || tweaks.ModKey != Program.TweaksKey)
        {
            Console.Error.WriteLine($"Expected {Program.GrowlKey} followed by {Program.TweaksKey}.");
            return 1;
        }

        var patch = new SkyrimMod(key, SkyrimRelease.SkyrimSE);
        patch.ModHeader.MasterReferences.Add(new MasterRef { Master = Program.GrowlKey });
        patch.ModHeader.MasterReferences.Add(new MasterRef { Master = Program.TweaksKey });
        var cfg = PatcherConfig.Default();
        Program.Merge(growl, tweaks, patch, cfg);

        // Stage on the same volume, keeping the filename consistent with the ModKey.
        var folder = Path.Combine(Path.GetDirectoryName(outPath)!, Path.GetRandomFileName());
        var temp = Path.Combine(folder, Path.GetFileName(outPath));
        if (!Directory.Exists(Path.GetDirectoryName(outPath)))
            throw new DirectoryNotFoundException($"Output directory not found: {outPath}");
        Directory.CreateDirectory(folder);
        try
        {
            patch.WriteToBinary(temp);
            var saved = SkyrimMod.CreateFromBinary(temp, SkyrimRelease.SkyrimSE);
            Verify(growl, tweaks, patch, saved, cfg);
            File.Move(temp, outPath, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
            Directory.Delete(folder);
        }
        Console.WriteLine($"file: {outPath}  {new FileInfo(outPath).Length:N0} bytes");
        Console.WriteLine("RESULT: PASS");
        return 0;
    }

    private static void Verify(SkyrimMod growl, SkyrimMod tweaks, SkyrimMod patch,
        SkyrimMod saved, PatcherConfig cfg)
    {
        Console.WriteLine($"perks  written={patch.Perks.Count} reread={saved.Perks.Count}");
        Console.WriteLine($"spells written={patch.Spells.Count} reread={saved.Spells.Count}");
        var masters = saved.ModHeader.MasterReferences.Select(m => m.Master).ToHashSet();
        Console.WriteLine($"masters: {string.Join(", ", masters)}");
        if (!masters.Contains(Program.GrowlKey) || !masters.Contains(Program.TweaksKey))
            throw new InvalidDataException("Missing required patch master.");

        var perks = 0;
        foreach (var tw in tweaks.Perks)
        {
            if (tw.FormKey.ModKey == Program.TweaksKey || cfg.ShouldSkip(tw.EditorID) ||
                !growl.Perks.TryGetValue(tw.FormKey, out var gr)) continue;
            perks++;
            if (!saved.Perks.TryGetValue(tw.FormKey, out var rec) ||
                !patch.Perks.TryGetValue(tw.FormKey, out var expected) ||
                !rec.Effects.SequenceEqual(expected.Effects) || rec.Effects.Count < gr.Effects.Count)
                throw new InvalidDataException($"Missing or changed perk effects: {tw.EditorID}");
            if (!cfg.PreferTweaks(gr.EditorID))
                for (var i = 0; i < gr.Effects.Count; i++)
                    if (!rec.Effects[i].Equals(gr.Effects[i]))
                        throw new InvalidDataException($"Lost Growl effect: {gr.EditorID}[{i}]");
        }

        var spells = 0;
        var pending = new HashSet<string>(cfg.PreferTweaksValues, StringComparer.OrdinalIgnoreCase);
        foreach (var tw in tweaks.Spells)
        {
            if (tw.FormKey.ModKey == Program.TweaksKey || cfg.ShouldSkip(tw.EditorID) ||
                !growl.Spells.TryGetValue(tw.FormKey, out var gr)) continue;
            spells++;
            if (!saved.Spells.TryGetValue(tw.FormKey, out var rec) ||
                !patch.Spells.TryGetValue(tw.FormKey, out var expected) ||
                !rec.Effects.SequenceEqual(expected.Effects) || rec.Effects.Count < gr.Effects.Count)
                throw new InvalidDataException($"Missing or changed spell effects: {tw.EditorID}");

            var prefer = cfg.PreferTweaks(gr.EditorID);
            if (prefer && tw.Effects.Count > 0) pending.Remove(gr.EditorID!);
            foreach (var source in tw.Effects)
            {
                var actual = SpellMerger.FindSlot(rec, source);
                var original = SpellMerger.FindSlot(gr, source);
                var target = prefer || original is null ? source : original;
                if (actual is null || actual.Data?.Magnitude != target.Data?.Magnitude ||
                    (prefer && (original is null || source.Data is null)))
                    throw new InvalidDataException($"Wrong spell slot or magnitude: {tw.EditorID} {source.BaseEffect.FormKey}");
                if (prefer) Console.WriteLine($"[verified] {gr.EditorID} {source.BaseEffect.FormKey} magnitude={actual.Data?.Magnitude}");
            }
        }
        if (pending.Count != 0)
            throw new InvalidDataException($"Missing value overrides: {string.Join(", ", pending)}");
        if (perks == 0 || spells == 0 || perks != saved.Perks.Count || spells != saved.Spells.Count ||
            perks != patch.Perks.Count || spells != patch.Spells.Count)
            throw new InvalidDataException("Unexpected number of perk or spell overrides.");
    }
}
