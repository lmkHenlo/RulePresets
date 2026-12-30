# Changelog

All notable changes to RulePresets are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions
use `Major.Minor.Patch` (matching Thunderstore).

## [Unreleased]

### Changed

- **License:** relicensed from MIT to MIT No Attribution (`MIT-0`).

## [1.0.1] - 2026-12-20

### Changed

- Slimmed the Thunderstore archive by removing the three documentation screenshots from the
  package. The screenshots stay in the source repository for verification, while the
  Markdown verification and audit records still ship. The archive drops from about 2.6 MB
  to about 55 KB.
- The release now lives in a new commit and `v1.0.1` tag after the published `v1.0.0`
  release.

## [1.0.0] - 2026-12-20

### Added

- Eight numbered rule preset slots on the Super Battle Golf Rules page, with the Dress Shop
  loadout look built from the game's native pills, arrows, fonts, and preset button.
- A two-row strip with a centered selector row and an action row whose
  left side holds equally sized **Save Preset** and **Edit Preset** buttons styled as wider
  versions of the numbered pills (same rounded sprite, tan fill, black label font, and
  hover outline); the preset name/status is centered under the midpoint of pills 1-8.
- Title Case labels, buttons, and status messages throughout; dialog body copy uses sentence
  case, with only the first word of each sentence capitalized.
- The Edit Preset button opens the game's native full-screen dialog to rename a preset or
  clear it after confirmation; both **Clear Preset** buttons use the same neutral style as
  Cancel, and the shared dialog button is restored afterward so vanilla dialogs keep their
  original styling.
- Optional 24-character preset names, preserved on overwrite, shown in the strip, and stored
  in schema version 2 with automatic migration from version 1 files.
- Save and load the complete Rules page configuration: every rule value and all item
  probability weights across pools.
- Host-authoritative loading through the game's existing rule controls and network sync,
  with explicit save/load authority checks.
- Previous/next arrows with wrap-around, empty-slot selection, active-slot reload, status
  feedback, and a remembered selected slot.
- Versioned local JSON persistence with atomic writes, a `.bak` backup, corrupt/newer-schema
  quarantine, graceful unknown-entry handling, and backup recovery.
- Standard Readme documentation, live Rules-page screenshots, a 4x2 numbered-pill
  Thunderstore icon, manifest and package build script, MIT license credited to lmkHenlo,
  and automated store checks.
