# RulePresets

[![license](https://img.shields.io/badge/license-MIT--0-blue.svg?style=flat-square)](https://github.com/lmkHenlo/RulePresets/blob/main/LICENSE)

Save and load eight numbered rule presets right from the Super Battle Golf Rules page.

Version 1.0.1 for Super Battle Golf 1.5.1-868 with BepInEx 5 on Windows x64.

RulePresets adds eight numbered preset slots to the Rules page. Set up the rules and item
probabilities you want, save them to a slot, and load them again whenever your group wants
that setup. Each preset stores every rule value and every item-probability weight from the
Rules page, and all presets stay on your PC.

- Save up to eight different rules setups.
- Give saved presets optional names of up to 24 characters.
- Load a saved setup with one click, then change it and save over the slot.
- Clear a saved preset after a confirmation; your current rules are not changed.
- Only the host can save or load presets. Changes are sent to the lobby through the game's
  normal rule sync.

## Table of Contents

- [What It Does](#what-it-does)
- [Install](#install)
- [Usage](#usage)
- [Configuration](#configuration)
- [License](#license)

## What It Does

The Rules page normally offers Classic, Pro Golf, and Custom, but it has no way to keep
several of your own setups. RulePresets adds a numbered strip at the top of that page:

- **Rule Presets** shows the eight slot buttons and the name or status of the selected slot.
- **Save Preset** stores the settings currently shown on the Rules page in the selected slot.
- **Edit Preset** opens a dialog for naming a saved slot or clearing it.

A saved preset contains all **34 rule values** and all **104 item-probability weights**
from the Rules page. Lobby size, selected courses, teams, and other Match Setup tabs are not
part of a preset.

## Install

### Dependencies

- Super Battle Golf 1.5.1-868 for Windows x64.
- [BepInEx 5](https://github.com/BepInEx/BepInEx) x64. The Thunderstore package uses
  `BepInEx-BepInExPack-5.4.2305`, which ships BepInEx 5.4.23.5. RulePresets was built and
  tested with BepInEx 5.4.23.6.

### With a mod manager

Install `RulePresets` (shown as `lmkHenlo-RulePresets` on Thunderstore) with r2modman or
another Thunderstore mod manager. The manager handles the BepInEx dependency for you.

### By Hand

1. Install BepInEx 5 into your Super Battle Golf folder and start the game once.
2. Download and extract the RulePresets package.
3. Copy `plugins/SbgRulePresets.dll` into the game's BepInEx plugins folder:

```
Super Battle Golf/
└── BepInEx/
    └── plugins/
        └── SbgRulePresets.dll
```

4. Start the game. `BepInEx\LogOutput.log` reports when RulePresets 1.0.1 has loaded.

## Usage

1. Host a lobby and open **Match Setup**, then select the **Rules** tab. The RulePresets
   strip appears at the top of the page.
2. Set the rule values and item probabilities you want.
3. The highlighted number is the current save slot. Click **Save Preset** to store the
   current settings in it.
4. Click a saved number to load that preset. Click the already-selected number to reload
   its saved contents, which is useful if you changed settings without saving. The
   left/right arrows move one slot at a time and wrap between 1 and 8.
5. Click an empty number to select it without changing your current rules. **Save Preset**
   fills that slot.
6. To rename or clear a saved slot, select it and click **Edit Preset**.

Saving over a slot replaces its saved rules but keeps its name. Each save after the first
keeps the previous preset file as `RulePresets.json.bak`.

Names are optional and limited to 24 characters. Letters, numbers, spaces, and the
punctuation `- _ ' & . ! ? +` are allowed; other characters are removed and extra spaces
are trimmed. An unnamed preset is shown as `Preset N`.

Clicking **Edit Preset** opens the game's own dialog. From there:

- **Save Name** renames the saved slot. Clearing the name returns it to `Preset N`.
- **Clear Preset** asks for confirmation. Confirming removes only that saved slot's rules,
  name, and weights. Your current Rules settings, the selected number, and other slots are
  unchanged. The slot becomes `Slot N: Empty` and can be used again.
- **Cancel** or Escape closes the dialog without changing anything.

The selected slot is remembered between game sessions, but its rules are not applied on
startup. Click the slot to load it. Loading a preset switches the game to **Custom** and
applies all saved values. If a preset contains an unknown value after a game update, that
value is skipped and the status shows how many entries were skipped.

Only the host can save or load a preset. Clients cannot change the preset slots, and the
host's loaded rules are synchronized to everyone through the game's normal rule sync.

## Configuration

RulePresets needs no configuration and has no settings menu. Presets are saved automatically
when you use the strip.

- Preset file: `BepInEx\config\lmkHenlo.SbgRulePresets\RulePresets.json`
- Previous-file backup: `BepInEx\config\lmkHenlo.SbgRulePresets\RulePresets.json.bak`

With a mod manager, the `BepInEx\config` folder is inside that profile's game folder. The
file stores eight slots: whether each slot is occupied, its optional name, its rules and
weights, and the selected slot number.

Keep a copy of `RulePresets.json` if you want to move presets to another PC. To reset all
presets, exit the game and delete `RulePresets.json` and its `.bak`; RulePresets starts again
with eight empty slots. If the main file is missing, the mod restores the previous `.bak`.
If a file is unreadable or comes from a newer version, RulePresets preserves it beside the
main file with a `.corrupt-<timestamp>` or `.unsupported-<timestamp>` suffix instead of
silently losing it. Unknown entries from older presets are skipped when loading.

To uninstall, exit the game and remove `SbgRulePresets.dll` from `BepInEx\plugins`. Your
saved presets stay in the config folder until you delete them there.

## License

[MIT-0](https://github.com/lmkHenlo/RulePresets/blob/main/LICENSE) © 2026 lmkHenlo
