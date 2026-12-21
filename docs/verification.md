# Verification record

Verified for **RulePresets 1.0.1** by **lmkHenlo** on **2026-12-20** against the installed
Steam build of **Super Battle Golf 1.5.1-868** with **BepInEx 5.4.23.6 x64** and Unity
6000.3.27f2 on Windows 11.

## Build and store checks

`tools/build.ps1` completed with:

- **14/14 unit checks passed** for the preset JSON repository, normalizer, and names:
  missing-file defaults, round-trip with names, schema v1 to v2 migration, backup rotation,
  corrupt-file quarantine, backup recovery, missing-main recovery, newer-schema quarantine,
  size limit, untrusted-data normalization, name trimming/bounding/filtering, empty slots,
  clean UTF-8/atomic writes, and failed-save cleanup with the previous main file intact.
- **0 compiler warnings and 0 errors** against the installed game assemblies.
- A staged Thunderstore folder and
  `dist/lmkHenlo-RulePresets-1.0.1.zip` containing the plugin DLL, manifest, icon, README,
  changelog, license, and the Markdown verification/audit records. The three documentation
  screenshots remain in the source repository but are excluded from the package.
- The staged manifest declares `BepInEx-BepInExPack-5.4.2305`, the current community pack
  (which ships BepInEx 5.4.23.5); the local build and live runs use BepInEx 5.4.23.6.

## Live Rules-page checks

A temporary BepInEx test driver opened the real Rules page as an offline host and invoked
the actual `Button.onClick`, `Toggle.isOn`, `SliderOption.SetValue`,
`DropdownOption.SetValue`, and `FullScreenMessage` dialog-button callbacks. The driver was
removed from the game after verification; it is not part of the plugin or package.

| Run | Result | What it exercised |
|---|---:|---|
| First run, clean config | **38 pass / 0 fail** | Eight toggles; initial empty state; Save Preset; complete 34-rule and 104-weight capture; changed-rule detection; active-slot reload; slot 2 save; empty-slot selection keeps current rules; switching saved slots; next/previous arrows and wrap at slots 1/8; overwrite; `.bak` creation; JSON occupancy/selection fields |
| Naming, clearing, and layout run | **75 pass / 0 fail** | Two-row parent checks; Save Preset and Edit Preset rectangular sizes equal and both in the left action button group; Save Preset and Edit Preset backgrounds match the numbered pills' sprite, image type, tint color, and pixels-per-unit multiplier; their labels match the pills' Gabarito-Black font and text color; preset name/status is centered within two pixels of the midpoint between pills 1 and 8 and sits right of both buttons; Edit Preset disabled state on empty slots; native dialog opening; prefilled and empty name field; 24-character limit; sanitized name persistence; rename Cancel; rule snapshots unchanged by rename; overwrite preserving a name; clear confirmation text; clear Cancel; confirmed clear leaving live rules and other slots unchanged; selecting the cleared slot; reusing it; whitespace-only name; final renamed preset reloading; both Clear Preset buttons match Cancel's secondary sprite, material, and color while Save Name stays the primary style; the vanilla Exit confirmation's complete button style matches its pre-mod baseline after the preset dialogs close |
| Full game restart | **11 pass / 0 fail** | Remembered selected slot; saved names and status display restored without auto-applying; slots 1 and 2 and `.bak` persisted; slot 1 reload restored Wind and Landmine; slot 2 loaded all rules; renamed slot 1 reloaded for the README screenshot |
| Simulated client authority guard | **6 pass / 0 fail** | With `NetworkServer.active` false, Save and Load both return "Only the Host Can…" and leave the rule set, and Save leaves the preset file, unchanged |
| No-mod baseline (plugin DLL removed) | **3 pass / 0 fail** | Launched the same offline host and Rules page without the plugin; logged the active preset and a complete 34-rule plus 104-weight signature |
| Modded isolation audit | **40 pass / 0 fail** | Active preset, all rule values, and all 104 weights match the no-mod baseline exactly (same 973-character signature); attaching the UI, saving metadata, and four dialog close paths—cancel callback (Escape/Cancel), Save Name, clear-confirmation Cancel, and confirmed Clear—leave the live rules and active preset unchanged; the vanilla Exit dialog's complete style and live rules are checked after each close path; switching to the Match Setup tab hides both the Rules tab and the mod panel, and returning restores them |
| Save-failure rollback and cleanup | **15 pass / 0 fail** | With a directory deliberately placed at the backup path, Save Preset reports `Could Not Save Preset`; the previously saved JSON and main file stay intact, `.tmp` is removed by the failed save and by the failed selected-slot write, and the attempted snapshot is discarded in memory; clicking slot 1 reloads the original stored rules and a later save succeeds after the obstruction is removed |

That is **188 pass / 0 fail** across the seven live runs. The native edit and clear dialogs
were also opened for visual captures:
[edit-preset-dialog.png](edit-preset-dialog.png) and
[clear-preset-dialog.png](clear-preset-dialog.png).
Their body copy is sentence case (`Set a name for this preset or clear its saved rules.`
and `Clear "…"? Its saved rules and name will be removed. Your current rules will stay
unchanged.`); dialog headings, buttons, and slot labels keep Title Case.

Value checks compared complete snapshots, not just UI labels: every
`MatchSetupRules.Rule` value and every key in the game's `spawnChanceWeights` dictionary
had to match after a load. The BepInEx log for the final runs had no error or
unhandled-exception lines for the mod.

Direct pointer and physical-keyboard automation was unavailable in the test desktop
session, so input was driven through the same native UI components and callbacks. The
dialog's active `TMP_InputField`, its prefilled text, and its `characterLimit` were
inspected in-game; actual keystroke entry and the Steam Deck virtual-keyboard path were
not exercised. The README screenshot was captured from the live game after the naming
run; the dialog screenshots were captured from the live game during preview runs.

The shared native dialog buttons temporarily borrow Cancel's neutral styling for Clear
Preset, then restore their original sprite, image/text material, colors, font style,
transition, and tint state on every close path. The regression run confirms that the
vanilla Exit dialog's primary green button with its light text returns exactly to the
pre-mod baseline. This fixed a side effect where copying Cancel's styling had left the
vanilla Exit label looking grey after using the preset dialogs.

The final staged plugin DLL has SHA-256
`47EA61E7B9E34841958C4DAF1B749F18AD12BEC4C04885DA627D152AECBA5F2E`.
**lmkHenlo** is the author and maintainer.

## Vanilla isolation audit

- **Static audit:** the assembly contains one Harmony patch, a postfix on
  `MatchSetupRules.Initialize`; `Awake` only loads config, logs, and applies that patch.
  All added `UnityEngine.UI` objects are descendants of `Rules/Rule Presets`, and the
  plugin's only disk writer is the preset repository under
  `BepInEx/config/lmkHenlo.SbgRulePresets`. The only changes to existing objects are
  reserving space in the Rules root's vertical layout for the added strip and temporarily
  styling a shared `FullScreenMessage` button, which is snapshotted and restored on every
  close path and panel destruction.
- **Gameplay state:** a no-mod run with the plugin DLL removed and a modded run started from
  the same saved lobby state produced the same active preset (`Custom`) and identical
  values for every rule and item-probability weight. Rule mutations exist only in the
  `GameRuleBridge.Apply` path, called when a user loads a saved preset; saving a snapshot,
  renaming, clearing, and opening or closing dialogs never call it.
- **Appearance:** the mod's panel is a child of the Rules tab and is inactive when another
  Match Setup tab is selected. Apart from the strip's reserved space and its own cloned
  controls, no vanilla visuals are modified; shared dialog-button state is restored before
  control returns to the game. The Exit confirmation was compared field-for-field against
  its no-mod dialog style after every tested close path.

This audit checks state, component styling, and UI confinement rather than pixel-diffing
every vanilla screen or playing a full multiplayer match. No gameplay method other than
the Rules initialization postfix is patched.
