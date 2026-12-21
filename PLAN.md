# Implementation plan

## Goal

Add locally saved, numbered rule presets as **RulePresets** on the Rules page of
**Super Battle Golf**. The feature must feel like the Dress Shop's eight numbered loadouts
while respecting the game's host-authoritative rule system.

## Scope and behaviour

- Add **8 numbered slots**, wrapped previous/next arrows, and a clear **Save Preset**
  action to the Rules page.
- Selecting a saved slot loads it immediately. Selecting an empty slot only selects
  where the next save will go. `Save Preset` captures the current rules into that
  slot, with an in-panel confirmation/status message.
- A preset captures the complete rule configuration: every current `Rule` value
  (sliders, on/off choices, toggles, dropdowns) and every item-pool probability
  weight shown on the Rules page. Loading restores both groups.
- Save/load only runs on the host. Host changes use the game's existing rule
  controls and networking paths so clients receive the normal synchronised state.
  Clients keep the controls disabled through the Rules tab's existing CanvasGroup.
- The active numbered slot is remembered between sessions. Presets are local to the
  installation and are not uploaded to Thunderstore or included in a lobby save.
- Loading into a newer game version starts from native defaults, overlays values
  whose rule/item names still exist, and ignores removed or malformed entries.
  Unknown JSON fields and newer schema versions are handled conservatively.

## Visual approach

- Inject the UI from a Harmony postfix on `MatchSetupRules.Initialize`, under the
  existing Rules tab, without editing game files.
- Inspect the live Rules hierarchy and the Dress Shop loadout widget. Reuse the
  game's own `TMP_Text` font/material, rounded button sprites, selectable/toggle
  components, and cream/green/yellow palette. Clone existing game objects where
  that is the most faithful option; otherwise build with the same native
  `UnityEngine.UI` primitives and sprites the game uses. No screenshots or
  external/ripped artwork become runtime dependencies.
- Match the Dress Shop's numbered circular pills: pale unselected numbers, yellow
  highlighted selection, left/right arrows, and a compact title so the notebook
  look stays intact at 1920x1080 and other aspect ratios.

## Technical structure

- `src/SbgRulePresets/`
  - plugin entry point and Harmony patches;
  - pure preset models, validation, versioned JSON store, and atomic save/backup;
  - capture/apply controller isolating the small amount of game reflection;
  - native-looking UI builder and interaction/state refresh code.
- Persist to `BepInEx/config/lmkHenlo.SbgRulePresets/RulePresets.json`. The schema
  stores enum names, numeric values, occupancy, and the selected slot rather than
  serialising live game objects.
- Use BepInEx 5.4.23.6, HarmonyX, Unity 6000.3.27f2 assemblies from the installed
  game, and Newtonsoft.Json already shipped with the game. Build a Thunderstore
  package containing the plugin DLL, manifest, README, changelog, icon, and license.

## Verification

1. Unit-test store round-trips, empty/occupied slots, corrupt-file recovery,
   validation, and forward-compatible merge rules without launching Unity.
2. Build against the installed 1.5.1 game and inspect the resulting assembly and
   dependency closure.
3. Install BepInEx 5.4.23.6 plus the built plugin, launch the game, and inspect the
   in-game Rules page in a screenshot.
4. Save a modified preset, change rules, load the preset, and verify the restored
   sliders/dropdowns plus item probability values and the BepInEx log.
5. Restart the game to verify disk persistence, then test overwrite, empty-slot,
   and non-host behaviour where the available desktop/lobby state permits it.
6. Check README conformance, Keep a Changelog structure, SemVer/Thunderstore
   manifest fields, archive contents, and a clean final Git status.

## Release documentation

- `README.md`: Richard Litt Standard Readme structure (title, linked license and
  standard-readme badges, short description, table of contents, background, install,
  usage, presets/data, compatibility, building from source, files, maintainers,
  contributing, license), presented like the LightGreen reference.
- `CHANGELOG.md`: Keep a Changelog format with an `Unreleased` section and
  `1.0.0` release notes grouped under `Added`.
- `LICENSE`: MIT.
- `manifest.json`: Thunderstore fields (name `RulePresets`, author `lmkHenlo`,
  version_number in strict `MAJOR.MINOR.PATCH` SemVer, website_url
  `https://github.com/lmkHenlo/RulePresets`, description, dependencies) and the BepInEx 5
  dependency.
- `thunderstore/README.md`: the standalone end-user Thunderstore page covering what the mod
  does, installation, usage, and saved-data configuration.
- Git history uses conventional commit subjects and a `v1.0.0` release tag.

## Addendum — naming, clearing, and author

These decisions were confirmed before the first public release:

- The author, license holder, Thunderstore team/archive prefix, BepInEx GUID, and config
  folder all use **lmkHenlo** (`lmkHenlo.SbgRulePresets`, `lmkHenlo-RulePresets`).
- Since nothing had been released and all previous tags were local-only, the history is
  rewritten into one clean **v1.0.0** release. The old tags and archives are replaced
  rather than carried forward.
- Saved slots gain an optional 24-character name. Names survive rule overwrites and are
  stored in schema version 2; version 1 files migrate as unnamed presets.
- An **Edit Preset** button appears beside **Save Preset** and opens the game's native
  `FullScreenMessage` dialog. It offers **Save Name**, **Clear Preset**, and **Cancel**.
- **Clear Preset** requires confirmation. It removes only the saved slot's rules, weights,
  name, and timestamp; live Rules settings and all other slots stay unchanged. The cleared
  slot can be selected and filled again.
- Naming and clearing follow the same Title Case UI conventions as the rest of the mod.
- Dialog body copy uses sentence case (only the first word of each sentence capitalized),
  while dialog titles, buttons, and status labels keep Title Case.
- The strip is split into two visually balanced rows: the selector row centers the heading,
  arrows, and numbered pills; the action row places identically sized Save Preset and Edit
  Preset pills on the left, styled as wider Button versions of the numbered pills, while
  the preset name/status is centered under the midpoint of pills 1-8. Clear Preset uses the
  neutral Cancel styling in both dialogs while the clear-confirmation header retains its
  warning color.
- Because `FullScreenMessage` reuses one button instance, the Clear styling is applied only
  for the active preset dialog and its original background, text, transition, and tint state
  is restored on every close path. This keeps vanilla dialogs such as Exit-to-main-menu
  visually unchanged.

## Addendum — 1.0.1 packaging

- The published `v1.0.0` history is kept and `v1.0.1` is a new commit and tag.
- The Thunderstore archive stages only the Markdown records from `docs/`. The three
  verification screenshots stay in the source repository and are excluded from the package.
