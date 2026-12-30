# RulePresets

[![license](https://img.shields.io/badge/license-MIT--0-blue.svg?style=flat-square)](LICENSE)
[![standard-readme compliant](https://img.shields.io/badge/readme%20style-standard-brightgreen.svg?style=flat-square)](https://github.com/RichardLitt/standard-readme)

Save and load eight numbered rule presets right from the Super Battle Golf Rules page.

RulePresets is a BepInEx 5 plugin for **Super Battle Golf**. It adds an eight-slot strip to
the Rules page, using the same numbered loadout idea as the Dress Shop. Choose a number to
load it, tune the rules, and save over the slot; give saved slots their own names and clear
them from the game's native dialog. Each slot keeps the complete Rules page configuration:
every rule value and every item-probability weight.

## Table of Contents

- [Background](#background)
- [Install](#install)
- [Usage](#usage)
- [Presets and data](#presets-and-data)
- [Compatibility](#compatibility)
- [Building from source](#building-from-source)
- [Files](#files)
- [Maintainers](#maintainers)
- [Contributing](#contributing)
- [License](#license)

## Background

Super Battle Golf has three built-in rule presets (Classic, Pro Golf, and Custom) but no
way to keep several custom setups. The Dress Shop already solves the same problem for
cosmetics with eight numbered loadouts. RulePresets brings that pattern to the Rules page.

The strip reuses the game's own UI rather than shipping imitation artwork: the numbered
pills and arrows are cloned from the Dress Shop loadout widget, and **Save Preset** and
**Edit Preset** are wider Button versions of that same numbered pill. They share its
rounded `UI_Gen_RSquare_92` sprite, tan fill, oversized Gabarito-Black label, and yellow
hover outline. The layout uses the cream, green, and yellow palette from the surrounding
notebook UI.

The strip is split into two balanced rows: the top row centers the heading, arrows, and
numbered pills; the bottom row places the equally sized **Save Preset** and
**Edit Preset** pills on the left, with the preset name/status centered directly under the
midpoint between pills 1 and 8.

Naming and clearing reuse the game's `FullScreenMessage` dialog and text field. The dialog
supplies the notebook look, input-mode switching, Enter/Escape handling, confirmation
buttons, and controller/Steam Deck virtual-keyboard support without adding another competing
popup style. Both **Clear Preset** buttons use the same neutral button style as **Cancel**;
the confirmation keeps a warning-colored header. That button styling is restored when the
dialog closes, so vanilla `FullScreenMessage` dialogs such as the pause-menu Exit
confirmation keep their original appearance.

The mod does not edit game files. It is installed under BepInEx and patches the Rules
initialization in memory with Harmony.

### See Also

- [BepInEx](https://github.com/BepInEx/BepInEx), the mod loader
- [Harmony](https://github.com/pardeike/Harmony), the runtime patching library (BepInEx
  ships the HarmonyX fork)
- [CHANGELOG.md](CHANGELOG.md), the changes in each release
- [docs/verification.md](docs/verification.md), the checks and results for each release
- [docs/documentation-audit.md](docs/documentation-audit.md), the documentation audit
  against these standards and the LightGreen reference

## Install

### Dependencies

- [BepInEx 5](https://github.com/BepInEx/BepInEx) x64, tested with 5.4.23.6. The Thunderstore
  dependency is `BepInEx-BepInExPack-5.4.2305`, which ships BepInEx 5.4.23.5.
- Super Battle Golf 1.5.1-868 for Windows (Steam build, Unity 6000.3.27f2).
- No other runtime dependencies: the plugin DLL uses BepInEx/HarmonyX and assemblies already
  shipped with the game.

### With a mod manager

Install `RulePresets` (shown as `lmkHenlo-RulePresets`) from Thunderstore with r2modman or
another Thunderstore mod manager. BepInEx is installed with it as a dependency.

### By hand

Install BepInEx 5 into the game folder and start the game once. Copy
`plugins/SbgRulePresets.dll` from the release archive into the game's BepInEx plugins folder:

```
Super Battle Golf/
└── BepInEx/
    └── plugins/
        └── SbgRulePresets.dll
```

For example, after extracting the release archive or building the project:

```powershell
$game = "C:\Program Files (x86)\Steam\steamapps\common\Super Battle Golf"
Copy-Item .\plugins\SbgRulePresets.dll "$game\BepInEx\plugins\"
```

Start the game and look for `Rule Presets 1.0.1` and "Rule Presets: numbered controls
attached to the Rules page" in `BepInEx\LogOutput.log`. Updating only replaces the plugin
DLL; saved presets stay in your BepInEx config folder. To build it yourself, see
[Building from source](#building-from-source).

## Usage

```text
Host a lobby -> walk to the driving-range Match Setup station -> open Rules
Set the rules and item probabilities you want -> click "Save Preset"
Click a saved number to load it -> adjust -> click "Save Preset" to overwrite it
Use the left/right arrows (they wrap) or click a number directly
Click "Edit Preset" on a saved slot -> Save Name / Clear Preset / Cancel
```

1. Open the Rules page as the host. Set any sliders, on/off choices, toggles, the Wind
   dropdown, and item probabilities you want.
2. The highlighted number is the current save target. Click **Save Preset** to capture the
   current settings into it. Saving replaces that slot's saved rules and weights; the
   previous file is kept as `RulePresets.json.bak`. If the slot already has a name, saving
   over it keeps that name.
3. Click a saved number to load it immediately. Clicking the **already-selected** number
   again reloads its saved contents, which is useful after changing rules without saving.
4. Click an empty number to select it without changing the current rules. **Save Preset**
   then fills it. The arrows move one slot left or right and wrap between 1 and 8.
5. With a saved slot selected, click **Edit Preset**. The native dialog shows the slot's
   current name and offers **Save Name**, **Clear Preset**, and **Cancel**. Names are
   optional, up to 24 characters, and use letters, digits, spaces, and `- _ ' & . ! ? +`.
   Names keep your capitalization; whitespace is trimmed and unsupported characters are
   removed. An empty name displays as `Preset N`.
6. **Clear Preset** first shows a warning confirmation naming the saved preset. Confirming
   removes only that slot's saved rules, weights, name, and timestamp. It leaves your
   current Rules settings, the selected number, and every other slot unchanged. The slot
   becomes `Slot N: Empty` and can immediately be filled again with **Save Preset**.

The selected preset's name appears in the status area when it is occupied; unnamed slots
show `Preset N Saved`, and empty slots show `Slot N: Empty`. Loading, saving, and renaming
show short feedback such as `Loaded Rebuilt Run`, `Saved Rebuilt Run`, `Renamed to Rebuilt
Run`, or `Name Cleared`.

Only the host can save or load rules. The game's own Rules canvas group disables the entire
strip, including Edit Preset, for clients, and the plugin also refuses a save/load call if
the host authority check fails. When the host loads a preset, changes go through the normal
Rules controls and networked sync paths, so clients see the new rule values and
probabilities. Renaming and clearing touch only local metadata and never change game state.

The selected number is remembered. On startup it is highlighted but its saved rules are
**not** applied until you choose that number. The status area tells you whether it is saved
and which name it has.

## Presets and data

- A preset stores the current effective values of all 34 `MatchSetupRules.Rule` entries and
  all 104 item-pool weight entries on the Rules page. Saving while Classic or Pro Golf is
  active captures those effective values; loading a preset switches the game to Custom.
- Lobby capacity, courses, team assignments, and other Match Setup tabs are not part of a
  rule preset.
- Data lives at `BepInEx\config\lmkHenlo.SbgRulePresets\RulePresets.json` inside the game
  folder.
- The JSON schema is versioned (`SchemaVersion: 2`) and stores enum names, values, optional
  slot names, slot occupancy, and the selected slot. Version 1 files load automatically as
  unnamed presets and are written as version 2 on the next save. The file is written UTF-8
  without a BOM using a temporary file and atomic replacement.
- A previous valid main file is kept as `RulePresets.json.bak`. If the main file is missing
  or unreadable, the mod tries the backup, preserves the bad file as
  `RulePresets.json.corrupt-<timestamp>` (or `.unsupported-<timestamp>` for a newer schema),
  and rewrites the recovered main file.
- Loading starts from the game's native rule defaults, overlays entries that still exist,
  ignores unknown enum names, and shows `(N Skipped)` when something was dropped. This lets
  an older preset survive a game update without failing the whole load.
- Clearing a slot persists through the same atomic repository. If persistence fails, the
  in-memory preset is restored and the status reports failure instead of pretending the
  change was saved.
- The game itself may reset mode-specific rules (for example team-only options) when you
  change the lobby's game mode after loading. Save and load presets within the intended
  game mode.

## Compatibility

Built and verified against **Super Battle Golf 1.5.1-868** (Steam, Windows x64) with
**BepInEx 5.4.23.6 x64** and Unity 6000.3.27f2. The integration uses a Harmony postfix on
`MatchSetupRules.Initialize`, reflection over that version's rule and item-probability
fields, and the game's `FullScreenMessage.ShowTextField` dialog. A different game version
may need a compatibility update. The plugin never edits game assemblies or game data files.

The implementation was exercised in the live Rules page through the same native
`Button.onClick`, `Toggle.isOn`, `SliderOption.SetValue`, `DropdownOption.SetValue`, and
`FullScreenMessage` dialog buttons used by player input. Checks covered saving, reloading,
empty selection, overwrite, arrows, wrap-around, every rule and item weight, naming,
sanitization, cancel paths, clear confirmation, slot reuse, and persistence after a full
game restart. Layout checks verify the pill backgrounds and typography against the numbered
toggles, equal button sizes, the name's midpoint alignment under pills 1-8, and left-side
button placement. It also compares the vanilla Exit confirmation's button sprite, text
material, text color, transition, and tint colors before and after the mod dialogs. A
no-mod baseline and a modded isolation run produced identical active preset, rule, and
weight signatures, and the added panel is inactive when another Match Setup tab is shown.
Unit checks cover the JSON store, schema 1 to 2 migration, name normalization, validation,
backup rotation, corrupt-file recovery, and forward compatibility. See the
[verification record](docs/verification.md) for the exact run results and limitations.

## Building from source

You need the .NET SDK 8 or newer, PowerShell 7, the installed game, and BepInEx 5 x64 in the
game folder. The plugin targets `netstandard2.1`; the unit test program targets `net8.0`.
From the source folder:

```powershell
pwsh ./tools/build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\Super Battle Golf"
```

This runs the unit checks, compiles against the game assemblies, and writes the staged
Thunderstore folder `dist\lmkHenlo-RulePresets-1.0.1\` and
`dist\lmkHenlo-RulePresets-1.0.1.zip`. Pass `-GameDir` if the game is not in the default
Steam folder. The script stops if `manifest.json`, `SbgRulePresets.csproj`,
`RulePresetsPlugin.PluginVersion`, and `CHANGELOG.md` don't agree on the version.

To run only the checks:

```powershell
dotnet run --project ./tests/SbgRulePresets.Tests/SbgRulePresets.Tests.csproj -c Release
```

## Files

| File | What it does |
|---|---|
| `tools/build.ps1` | Validates the docs metadata, runs the tests, builds the plugin, and packages the Thunderstore archive. |
| `CHANGELOG.md` | The changes in each release. |
| `docs/verification.md` | The checks and results for each release. |
| `docs/documentation-audit.md` | The audit against the documentation standards and the LightGreen reference. |
| `docs/prerelease-audit.md` | The prerelease findings, fixes, and publishing prerequisites. |
| `tests/SbgRulePresets.Tests/Program.cs` | The offline checks run by the build script. |
| `tools/make_icon.py` | Builds the 256x256 Thunderstore icon: a tan Rule Presets pill over a 4x2 grid of numbered pills (needs Pillow). |
| `tools/icon-assets/` | The in-game number-button crop, Gabarito variable font, and its SIL Open Font License, used only to draw the icon. |
| `src/SbgRulePresets/` | BepInEx plugin, Harmony patch, game bridge, controller, and the native Rules-page UI and dialogs. |
| `src/SbgRulePresets.Core/` | Schema models, name normalization, normalizer, and atomic JSON repository. |
| `PLAN.md` | The pre-implementation plan, approvals, and design record. |
| `manifest.json` | The Thunderstore manifest: package name, author, version, description, and BepInEx dependency. |
| `thunderstore/README.md` | The standalone end-user Thunderstore page: what RulePresets does, installation, usage, and saved-data configuration. |

## Maintainers

lmkHenlo, <ps.meiisbei@gmail.com>

## Contributing

Questions, bug reports and contributions are welcome by email to <ps.meiisbei@gmail.com>.
Please attach `BepInEx/LogOutput.log` when reporting a problem, and a screenshot if something
looks wrong. Run the build script before submitting a pull request; it runs the tests and
validates the package metadata.

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/):
`feat:`, `fix:`, `perf:`, `refactor:`, `style:`, `docs:`, `test:` and `chore:`, with
`BREAKING CHANGE:` when a preset file format becomes incompatible. [CHANGELOG.md](CHANGELOG.md)
follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions use
`Major.Minor.Patch` (matching Thunderstore).

If you edit this README, please follow the
[standard-readme](https://github.com/RichardLitt/standard-readme) specification.

## License

[MIT-0](LICENSE) © 2026 lmkHenlo
