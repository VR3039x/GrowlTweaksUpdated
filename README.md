# GrowlTweaksUpdated

Keeps Growl Tweaks working with current Growl, without letting 2020 data overwrite 2026 data.

A Synthesis patcher. One project, one folder, one exe, one git repo.

## The problem

Growl Tweaks (Nexus 31378) was last updated in June 2020, against a much older Growl. It still
loads, and every record it touches still exists in Growl 3.7.2, so it looks fine. But it works by
**replacing** 19 Growl records outright, so anything Enai changed in them since 2020 is discarded.

Measured against Growl 3.7.2:

- `HRI_PerkTree_2_Perk_ImprovedBloodthirst_2` has perk-level conditions in 3.7.2. Tweaks' copy has none.
- `HRI_PerkTree_3_Perk_Rampage` was restructured to a single entry point. Tweaks puts four back.
- `HRI_PerkTree_0_Perk_BestialStrength_2/3/4` are vanilla Dawnguard perks Growl repurposed and redesigned.

## What this does

Growl is always the base record. Tweaks contributes only what Growl does not already have. Where both
define the same slot, Growl wins unless the record is explicitly opted in.

Output: 12 perk overrides and 3 spell overrides. Synthesis names the plugin during a pipeline run;
`SetTypicalOpen` supplies the default name for standalone runs.

`growltweak.esp` stays installed and enabled for the 11 records it owns outright, and must load
before the patch.

Because the delta is recomputed every run, a future Growl update needs no manual work: run it again.

## Install

Local, today:

1. `dotnet build -c Release`
2. Synthesis, Add Patcher, point at this folder as a git repo.
3. Tick `Growl - Werebeasts of Skyrim.esp` and `growltweak.esp` as inputs.
4. Run, then enable the output after `Growl - Tweaks` and before `Real Beastly Lycans - Growl`.

Published: push the repo, put its URL in `GrowlTweaksUpdated.synth`, then double click that file.

## Verify without Synthesis

```
bin\Release\GrowlTweaksUpdated.exe --offline "<path to Growl esp>" "<path to growltweak.esp>" [output.esp]
```

Or set `GROWL_ESP` and `GROWLTWEAK_ESP` and omit the arguments.

Loads both plugins from disk, runs the same merge, writes a plugin, reads it back, prints
`RESULT: PASS` or `FAIL`. Three real bugs were found this way; none would have shown up in a build.

## What it deliberately does not do

- Does not copy Tweaks' own records. Copying renumbers them and breaks the links between them.
- Does not touch Growl's transform scripts or conditions.
- Does not guess: three BestialStrength perks are skipped by default because merging Growl 3.7.2's
  redesigned versions with Tweaks' 2020 entry points stacks crit damage and armour penetration. They
  can be enabled in `PatcherConfig.cs` once both versions have been compared in xEdit.

## Status

Builds clean, verified offline against the installed plugins. Not yet run inside Synthesis, not yet
seen in game.
