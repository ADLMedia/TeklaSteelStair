# Architecture

**TeklaSteelStair** is split into a Tekla-independent geometry/calculation core, two independent Tekla Open API plugins (**V1 `SteelStair`** and **V2 `SteelStairPro`**), and self-contained Windows installers that support both pre-built and intermediate Tekla Structures versions.

## Solution & Project Topology

```
src/
├── StairCore/            # Pure C# geometry, riser, stringer, tread, landing & railing engine (net40;net48;net8.0)
├── StairProCore/         # Compiles StairCore sources into StairProCore.dll for V2 isolation (net40;net48;net8.0)
├── StairPlugin/          # V1 Tekla Plugin ("SteelStair") + 7-tab WinForms UI (net40 / net48)
├── StairProPlugin/       # V2 Tekla Plugin ("SteelStairPro") + 10-tab WinForms UI + Railing (net40 / net48)
├── StairInstaller/       # V1 single-file installer with embedded Payload.zip (net48)
└── StairProInstaller/    # V2 single-file installer with embedded PayloadPro.zip (net48)
tests/
└── StairCore.Tests/      # xUnit unit test suite for StairCore (net8.0)
```

## Core Engine (`StairCore` / `StairProCore`)

- **Multi-targeted (`net40;net48;net8.0`):**
  - `net40` targets Tekla Structures **19.0** (`AnyCPU`).
  - `net48` targets Tekla Structures **2023.0 – 2026.0+** (`x64`).
  - `net8.0` enables fast, Tekla-free unit testing via `StairCore.Tests` on any CI runner.
- **Assembly Isolation:** `StairProCore` compiles the shared `src/StairCore/**/*.cs` files into a distinct `StairProCore.dll` assembly so V1 (`SteelStair`) and V2 (`SteelStairPro`) can be installed side-by-side inside the same Tekla Structures environment without assembly version or type conflicts.
- **Zero Tekla API Dependency:** `StairCore` uses pure 3D math (`Point3`, `StairGeometryEngine`, `LayoutEngine`, `RiserCalculator`, `StringerEngine`, `FramedTreadGenerator`, `LandingGenerator`, `RailingEngine`, `BoltGridHelper`).

## Plugins (`StairPlugin` V1 vs `StairProPlugin` V2)

- **V1 (`StairPlugin`):** Registers `[Plugin("SteelStair")]` with `StairPluginForm` (7 tabs: General, Stringers, Ends & Col., Plates, Treads, Mid Land., Top Land.).
- **V2 (`StairProPlugin`):** Registers `[Plugin("SteelStairPro")]` with `StairProPluginForm` (10 tabs: all V1 tabs plus Railing, Posts & Mnt, Infill).
- **`TeklaModelBuilder`:** Translates `StairGeometryResult` into Tekla Structures `Beam`, `ContourPlate`, `BoltXYList`, `Weld`, and `Assembly` objects, supporting shop/site welds and per-tread assembly modes.

## Multi-Version Deployment (`TeklaScanner` + `DynamicPluginBuilder`)

1. `TeklaScanner` discovers installed Tekla Structures versions via Windows Registry (`HKLM`/`HKCU` under `SOFTWARE\Trimble\Tekla Structures` and `SOFTWARE\Tekla\Structures`) and standard installation directories (`Program Files\Tekla Structures`).
2. **Exact Pre-built Match (`19.0`, `2023.0`, `2025.0`, `2026.0`):** `PluginDeployer` extracts the pre-compiled `StairPlugin.dll` / `StairProPlugin.dll` + `StairCore.dll` / `StairProCore.dll` directly into the target Tekla plugin/extension directory along with `.ail` localization and `.bmp` catalog icon files.
3. **Intermediate Versions (e.g., `2017i`, `2020.0`, `2022.0`, `2024.0`, `2027+`):** `DynamicPluginBuilder` compiles the embedded C# plugin sources on the user's machine using `CSharpCodeProvider` directly against the local Tekla Structures API DLLs (`Tekla.Structures*.dll`), selecting `core_net40` or `core_net48` automatically.

## Why Tekla DLLs Are Not Bundled

All `Tekla.Structures.*.dll` references in `StairPlugin.csproj` and `StairProPlugin.csproj` are configured with `<Private>false</Private>`. Trimble/Tekla Structures assemblies are proprietary and copyrighted by Trimble Inc., so they are **never** committed to this repository or packaged into `Payload.zip` / `PayloadPro.zip`. At runtime, Tekla Structures loads the plugin inside its own process where those assemblies are already present.
