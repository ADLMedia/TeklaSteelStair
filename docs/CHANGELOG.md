# Changelog

All notable changes to **TeklaSteelStair** will be documented in this file.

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
