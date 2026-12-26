🌐 **English** | [Türkçe](docs/README.tr.md)

# TeklaSteelStair (`SteelStair` & `SteelStairPro`)

[![Release](https://img.shields.io/github/v/release/ADLMedia/TeklaSteelStair?style=flat-square)](https://github.com/ADLMedia/TeklaSteelStair/releases/latest)
[![CI](https://github.com/ADLMedia/TeklaSteelStair/actions/workflows/ci.yml/badge.svg)](https://github.com/ADLMedia/TeklaSteelStair/actions/workflows/ci.yml)
[![Tekla Structures](https://img.shields.io/badge/Tekla%20Structures-19.0%20--%202026%2B-005A9C?style=flat-square)](https://www.tekla.com/)
[![.NET / C#](https://img.shields.io/badge/.NET-4.0%20%7C%204.8%20%7C%208.0%20(C%23)-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg?style=flat-square)](LICENSE)

**TeklaSteelStair** is an open-source Tekla Open API C# plugin suite for parametric steel stair and railing modeling in **Tekla Structures (19.0 through 2026+)**. It ships two completely independent plugins—**`SteelStair` (V1)** and **`SteelStairPro` (V2)**—backed by a shared, Tekla-independent 3D geometry core (`StairCore`), bilingual EN/TR WinForms dialogs with live CAD schematics, and single-file Windows installers.

---

## Edition Comparison: `SteelStair` (V1) vs `SteelStairPro` (V2)

| Feature | `SteelStair` (V1) | `SteelStairPro` (V2) |
| --- | --- | --- |
| **Tekla Plugin Name** | `SteelStair` (`Steel Stair`) | `SteelStairPro` (`Steel Stair Pro (Railing)`) |
| **UI Tabs** | **7 tabs** | **10 tabs** |
| **10 Stair Layouts & Winders** | ✅ | ✅ |
| **Bottom / Top Point Anchor** | ✅ | ✅ |
| **4 Stringer Types** (Monocoque, Dualcoque, Straight/Sawtooth Plate) | ✅ | ✅ |
| **Framed & U-Bent Treads + Per-Tread Assembly Modes** | ✅ | ✅ |
| **Mid & Top Landings, Support Columns, Base Plates & Bolts** | ✅ | ✅ |
| **Integrated Parametric Railing System** (Handrail, Posts, Mounts, Infill) | ❌ | ✅ (3 dedicated tabs) |
| **Bilingual EN/TR UI + Dynamic CAD Schematics** | ✅ | ✅ |
| **Standalone Installer** | `StairInstaller.exe` | `SteelStairProInstaller.exe` |

---

## Supported Layouts & Engineering Capabilities

- **10 Parametric Stair Layouts:**
  - Straight & Straight with Mid-Landing
  - 90° Turn with Landing (Left / Right)
  - 90° Turn with 3 Winders or 4 Winders (Left / Right)
  - 180° Turn with Landing (Left / Right)
- **Anchor & Riser Calculation:** Pick bottom-to-top or anchor to the upper floor elevation (`AnchorMode.BottomPoint` / `TopPoint`) with automatic riser/tread distribution (`RiserCalculator`).
- **Stringer Systems:** Monocoque (single central spine), Dualcoque (twin side channels/tubes), Straight Plate, and Sawtooth Plate with cranked miter or butt joints.
- **Treads & Fabrication Control:** Framed treads with configurable stiffeners (vertical, horizontal, radial) or U-bent folded plates, Z-tolerance adjustments, and independent per-tread assembly options for shop fabrication.
- **Ends, Columns, Plates & Bolts:** Top/bottom end profiles, optional support columns at mid-landing/top end/both, base/anchor plates with `BoltXYList` bolt grids (including selective bolt deletion), and shop/site weld definitions.
- **Live Preview:** 3D, side and plan views with warnings in the dialog while values are entered.
- **First Riser (Screed Allowance):** For stairs erected before the screed: the first riser takes the screed thickness, the rest stay equal.
- **Parametric Railing (`SteelStairPro` V2):** Handrail, posts (`RailingPostPlanner`), mounting styles (top weld, base plate, side plate, angle, standoff, tread-side), and infill options (rails, vertical pickets, panels).

- **Railing without a stair (`SteelRailing`, installed with V2):** The same railing along picked points on a platform, balcony, floor opening or ramp; open or closed line, any corner angle from 40°, or a wall handrail only.

---

## Technical Schematics

| Straight Stair | 90° Landing | 180° Landing |
| :---: | :---: | :---: |
| ![Straight Stair Schematic](docs/images/schematic_geo_straight_en.png) | ![90 Degree Landing Schematic](docs/images/schematic_geo_90_landing_en.png) | ![180 Degree Landing Schematic](docs/images/schematic_geo_180_landing_en.png) |

| Plate Stringer | Ends & Columns | Railing System (V2 Pro) |
| :---: | :---: | :---: |
| ![Plate Stringer Schematic](docs/images/schematic_stringer_plate_en.png) | ![Ends and Columns Schematic](docs/images/schematic_ends_columns_en.png) | ![Railing V2 Schematic](docs/images/schematic_railing_v2_en.png) |

---

## Installation (End Users)

1. Download **`StairInstaller.exe`** (V1) and/or **`SteelStairProInstaller.exe`** (V2) from [GitHub Releases](https://github.com/ADLMedia/TeklaSteelStair/releases/latest).
2. Close Tekla Structures and run the installer.
3. The installer automatically scans your machine for installed Tekla Structures versions (`19.0` – `2026+`):
   - **Pre-built versions (`19.0`, `2023.0`, `2025.0`, `2026.0`):** Deploys compiled plugin DLLs, `.ail` localization, and catalog `.bmp` icons directly.
   - **Intermediate versions (e.g., `2017i`, `2020.0`, `2022.0`, `2024.0`, `2027+`):** Uses `DynamicPluginBuilder` to compile against your local Tekla Structures API DLLs automatically.
4. Reopen Tekla Structures and search for **`Steel Stair`** or **`Steel Stair Pro`** in the **Applications & components** catalog.

---

## Building & Testing from Source

- **Run unit tests (no Tekla installation required):**
  ```powershell
  dotnet test tests/StairCore.Tests/StairCore.Tests.csproj -c Release --nologo
  ```
- **Build full multi-version installers** (requires Tekla Structures `19.0`, `2023.0`, `2025.0`, `2026.0` installed locally and Python + `Pillow`):
  ```powershell
  .\build-all.ps1   # Builds V1 -> dist/StairInstaller.exe
  .\build-pro.ps1   # Builds V2 -> dist/SteelStairProInstaller.exe
  ```

For architecture details, see [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md), [docs/CHANGELOG.md](docs/CHANGELOG.md), and [docs/THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md).

---

## ADLMedia Tekla Tools

Explore other open-source Tekla Structures tools in the ADLMedia ecosystem:

- [**TeklaDowngrader**](https://github.com/ADLMedia/TeklaDowngrader) — Downgrade / cross-version compatibility utilities for Tekla Structures.
- [**Lyta**](https://github.com/ADLMedia/Lyta) — Tekla Structures workflow & productivity tooling.
- [**FerroCore**](https://github.com/ADLMedia/FerroCore) — Structural steel detailing & engineering core utilities.

---

## License

Licensed under the [MIT License](LICENSE) — Copyright (c) 2026 Adil Şerif ÖZDEN (ADLMedia).
