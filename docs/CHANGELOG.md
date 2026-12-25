# Changelog

All notable changes to **TeklaSteelStair** will be documented in this file.

## [1.0.2] - 2026-12-25

### Fixed
- **Winder stairs (90° with 3 or 4 winders) were one tread short:** the last rise at the top was twice the normal height. The missing tread is now created. Existing winder stairs change when they are modified; check them before issuing drawings.
- **Blank or invalid fields no longer stop the stair.** Empty profiles, materials, sizes and unselected lists get usable default values, so a stair appears and can be adjusted from the dialog. Points picked at the same level give a 3000 mm high stair with a notice, and picking the upper point first works too.
- **Left and right stringers shared part tags (Dualcoque):** holes and bolts of one side's base plate, end plate or angle could go to the plate on the other side.
- **Handrail on the second flight** started one rise too low after a mid-landing and was not parallel to the flight. It now follows the pitch line wherever the landing has room (straight landings and the outer side of turns). With a top tread at floor level the handrail now levels out at the last nosing.
- **U-stair with the landing back left open:** the outer railing ran straight across both flights. It now ends at the back corner and starts again on the other side.
- **Right-turn winders:** radial stiffeners lay on top of each other and the front lip of bent-plate treads was on the wrong edge.
- **Deep landing frames:** the stringer was no longer parallel to the flight when the landing frame is more than one rise deeper than the tread. The slope is now kept and the tread supports reach the horizontal part.
- **Sawtooth plate stringers:** some top end styles produced a self-crossing or zero-width outline.
- **"Going from distance"** now accounts for the mid-landing length. Turning stairs use the entered going and say so.
- Bolt and post spacings such as `62,5` are read as 62.5, not as 62 and 5.
- Clearing a bolt delete list, post spacing list or mid-rail height list now stays cleared, and never takes over the list of another stair.

### Changed
- Landing and winder stairs with too few risers are refused with the required minimum instead of being built above floor level.
- If Tekla cannot create some parts, the status line names their profile and material.

## [1.0.1] - 2026-12-22

### Fixed
- **Separate tread assemblies in SteelStair (V1):** the `StairInstaller.exe` published with v1.0.0 was built before the final assembly fix, so treads and landings of an existing stair could stay in one assembly after **Modify**. This release ships the corrected plugin: each tread, landing, column and stringer gets its own assembly. SteelStairPro already contained the fix.

### Changed
- Build scripts stop early when the previous installer is open, and `tools/verify-release.ps1` checks that both installers contain the current sources before a release.

## [1.0.0] - 2026-12-22

### Added
- **SteelStair (V1)** and **SteelStairPro (V2)** independent Tekla Open API plugins (`[Plugin("SteelStair")]` & `[Plugin("SteelStairPro")]`).
- **StairCore / StairProCore** multi-targeted (`net40;net48;net8.0`) geometry engine with 183 xUnit unit tests.
- **10 Stair Layouts:** Straight, Straight with Mid-Landing, 90° Landing (L/R), 90° 3-Winder (L/R), 90° 4-Winder (L/R), 180° Landing (L/R), with Bottom or Top point anchor modes.
- **Stringer & Tread Systems:** Monocoque, Dualcoque, Plate Straight, Plate Sawtooth stringers; Framed-with-stiffeners and U-bent plate treads; configurable per-tread assembly modes.
- **Railing System (SteelStairPro V2):** Configurable handrail, posts, mounting details, and infill styles (rails, vertical pickets, panels) across 3 dedicated tabs.
- **Bilingual UI (EN/TR):** WinForms dialog with custom image dropdowns, dynamic CAD schematic previews, and persistent user defaults (`UserDefaultsStore`).
- **Universal Installers (`StairInstaller.exe` & `SteelStairProInstaller.exe`):** Pre-built support for Tekla Structures `19.0`, `2023.0`, `2025.0`, `2026.0` plus `DynamicPluginBuilder` runtime compilation for intermediate versions (`v19.0` – `2026+`).
- Open-source repository structure, CI workflow, MIT License, and bilingual documentation.
