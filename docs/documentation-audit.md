# Documentation audit

Audited on **2026-12-20** against the stated documentation standards and the LightGreen
reference (`world-and-cart-polish/README.md`).

| Area | Standard or reference | Result |
|---|---|---|
| Mod name | The mod name is `RulePresets`, with no space | Documentation prose and the README title use `RulePresets`; the in-game heading and log prefix still literally read `Rule Presets` and are quoted where relevant |
| Title and badges | LightGreen opens with `# Name`, then linked MIT and `standard-readme compliant` badges | Repository README uses `# RulePresets` and both linked badges in that order; the Thunderstore package README keeps the linked MIT badge but omits the standard-readme badge |
| README attribution | Intro should not say "made by lmkHenlo" | Removed from both README introductions; Maintainers and the MIT copyright still credit lmkHenlo |
| README images | README files must not reference `.png` files | Removed the three screenshot embeds and the `docs/*.png` Files entry from both READMEs. The screenshots remain in the source repository as supporting verification files but are excluded from the Thunderstore archive. |
| Short description | Under 120 characters, standalone, identical to the Thunderstore manifest `description` | 86 characters; exact match; enforced by `tools/build.ps1` |
| README order | [Standard Readme](https://github.com/RichardLitt/standard-readme): title, badges, short/long description, table of contents, Background, Install, Usage, optional sections, Maintainers, Contributing, License last | Matches: the title and package name are both `RulePresets`, and `License` is the final level-2 section |
| Table of Contents | Lists every other level-2 section once, in order | Matches; checked by the build script |
| Install | Dependencies plus explicit installation instructions with a code block | Split into **With a mod manager** and **By hand**, with the plugin tree and an install command |
| Usage | Steps and a code block illustrating common use | Present, with the numbered slots, naming/clearing flow, host authority, and no-auto-load note |
| LightGreen presentation | Background with **See Also**, Maintainers with contact, Contributing guidance, separate **Building from source** and **Files** | Added/renamed sections accordingly; Maintainers lists `lmkHenlo, <ps.meiisbei@gmail.com>`; Contributing links Conventional Commits, Keep a Changelog, and standard-readme |
| Changelog | [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/) | Has `Unreleased`, `[1.0.1] - 2026-12-20`, and the earlier `[1.0.0] - 2026-12-20` entry; introductory wording matches the LightGreen convention |
| Thunderstore SemVer | Strict `MAJOR.MINOR.PATCH`; manifest fields and matching versions | `1.0.1` agrees across `manifest.json`, `SbgRulePresets.csproj`, `RulePresetsPlugin.PluginVersion`, and `CHANGELOG.md`; manifest includes `"author": "lmkHenlo"` |
| Thunderstore dependency | A current pack that exists in the Super Battle Golf community | `manifest.json` declares `BepInEx-BepInExPack-5.4.2305`; that pack exists and ships BepInEx 5.4.23.5, while the local verification build uses 5.4.23.6 |
| Thunderstore website URL | Valid URL supplied | `manifest.json` sets `website_url` to `https://github.com/lmkHenlo/RulePresets`, so Thunderstore's package links point to the GitHub project; the build script enforces this value. The repository was published after the first audit; its main page and LICENSE URL now return HTTP 200 |
| License | MIT full name, owner, and last README section | `[MIT](LICENSE) © 2026 lmkHenlo`; `LICENSE` matches the LightGreen `world-and-cart-polish/LICENSE` text |
| Links | No broken local links; Thunderstore page links must work outside the archive | Every root README file link resolves and all anchor targets exist; external README URLs returned HTTP 200 on the audit date. The package README has only absolute external URLs, in-page anchors, and no repository-relative file links |
| Package docs | The Thunderstore page needs an end-user guide without repository-only material | `thunderstore/README.md` is standalone and covers only **What It Does**, **Install**, **Usage**, and **Configuration** (plus navigation and a final linked MIT **License** section). It keeps the linked MIT badge, README name and shared short description, has no Standard Readme badge or PNG references, and is staged as the package README alongside the changelog, license, manifest, icon, and the Markdown docs records. Screenshot PNGs stay out of the archive. |

The build script now fails if the manifest name, author or website URL, README title spacing,
declared dependency, short description, linked badges, Table of Contents, final License
section, no-PNG and no-intro-credit rules, the Thunderstore end-user README structure or
link rules, or the Markdown-only package docs staging drift.
