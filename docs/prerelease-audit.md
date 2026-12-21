# Prerelease audit — RulePresets 1.0.1

Audited on **2026-12-20** against Super Battle Golf 1.5.1-868, BepInEx 5.4.23.6 x64, and
the installed game assemblies. The review covered every tracked source file, the build
script, manifest, changelogs, both READMEs, license, icon/generator, unit checks, and the
packaged archive.

## Findings fixed

| Severity | Finding | Fix and verification |
|---|---|---|
| High | If `Repository.Save` failed while saving a slot, `RulePresetsController.SaveSelected` kept the attempted snapshot in memory. The UI said the save failed, but reloading the slot could load rules that were never on disk. | Restore the previous slot object on any save exception. The live failure audit obstructed the backup path, saw `Could Not Save Preset`, then reloaded the original stored rules; 15 checks passed. |
| Medium | A failed repository save left `RulePresets.json.tmp` in the config folder. | Clean up the temporary file on the failure path while preserving the original save exception. Added a unit check (14 total); the live failure audit also verified `.tmp` is absent. |
| Medium | If `RulePresetsPanel.Build` threw after reserving space in the Rules layout, the panel was destroyed but the enlarged top padding stayed on the native Rules page. | Store the original padding and release it on build failure and panel destruction. Re-ran the live layout/dialog checks (75 pass). |
| Medium | The Thunderstore README was a repository README copy with repository-relative file links (`LICENSE`, `CHANGELOG.md`, docs). Those targets are not resolvable from the Thunderstore page, and maintainer/developer material was not end-user facing. | Replaced it with a standalone user guide covering what the mod does, installation, usage, saved-data configuration, and the MIT license. Its license links use the absolute `https://github.com/lmkHenlo/RulePresets/blob/main/LICENSE` URL; the build checks its allowed sections and link rules. |
| Low | `manifest.json` declared the old `BepInEx-BepInExPack-5.4.2100` while the docs claimed BepInEx 5.4.23.6 and the current community pack is `BepInEx-BepInExPack-5.4.2305`. | Updated the dependency and both install notes; verified from the Thunderstore API that 5.4.2305 exists. It ships BepInEx 5.4.23.5; local verification used 5.4.23.6. The build now enforces the dependency. |
| Low | The Thunderstore archive was about 2.6 MB because it shipped three documentation screenshots; the plugin DLL was only about 51 KB. | The package now stages only Markdown files from `docs/`; the screenshots stay in the source repository for verification. The archive drops to about 55 KB. |

## Checks without blocking findings

- **Isolation:** one Harmony postfix (`MatchSetupRules.Initialize`); rule mutations only
  through the guarded host load path; no game assemblies or data files are edited. The
  no-mod baseline and modded Rules startup have the same active preset and identical
  34-rule/104-weight signature.
- **Shared UI:** Clear styling is snapshotted and restored on cancel, Save Name, clear
  cancel, confirmed clear, and destruction. Vanilla Exit styling was compared field-for-field
  after each path; switching to another Match Setup tab leaves the mod panel inactive.
- **Persistence:** file size limit, JSON validation, schema migration, quarantine names,
  duplicate/invalid entries, backup recovery, atomic write path, UTF-8 without BOM, and
  unknown-entry handling are all covered by unit and live checks.
- **Package:** release history keeps the published `v1.0.0` and adds `v1.0.1` as a new
  commit/tag; manifest name `RulePresets`, author `lmkHenlo`, strict SemVer `1.0.1`; archive
  contains the plugin, manifest, icon, README, changelog, license, and Markdown docs records.
  The screenshots stay in the repository and no test driver or config is packaged.
- **Documentation:** title spacing, required badges, version agreement, changelog format,
  no PNG references, no “made by” intro credit, and the package-README rules are enforced by
  `tools/build.ps1`. NuGet reported no vulnerable packages for the test project.
- **Icon:** the eight numbered pills are the actual in-game button pixels; the tan header
  uses the measured Save/Edit shape and bundled Gabarito Black. The 256x256 RGBA icon in
  the archive matches the repository icon byte-for-byte.

## Publishing prerequisites

The GitHub repository is published at `https://github.com/lmkHenlo/RulePresets`; its main
page and `blob/main/LICENSE` URL were confirmed reachable after publication. The manifest
and Thunderstore README link there. Publish the `v1.0.1` tag and GitHub release before
uploading the archive to Thunderstore.

## Result

Code and archive: **go** for the 1.0.1 release. Verification totals are in
[verification.md](verification.md): 14 unit checks and 188 live checks pass with 0 failures
and 0 compiler warnings/errors. The audit and this report were rerun on the final tree and
the release archive was rebuilt from it.
