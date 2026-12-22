# Contributing to TeklaSteelStair

Thank you for your interest in contributing to **TeklaSteelStair** (`SteelStair` & `SteelStairPro`)!

## Development Prerequisites

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download) (required for `StairCore.Tests` and SDK-style builds)
- .NET Framework 4.0 / 4.8 targeting packs (provided via `Microsoft.NETFramework.ReferenceAssemblies`)
- Tekla Structures (19.0, 2023.0, 2025.0, or 2026.0) installed locally to build `StairPlugin` / `StairProPlugin`
- Optional: Python 3 + `Pillow` to regenerate schematic/icon assets via `tools/generate_assets.py`

## Running Tests

You can run the geometry and calculation unit tests without Tekla Structures installed:

```powershell
dotnet test tests/StairCore.Tests/StairCore.Tests.csproj -c Release --nologo
```

## Code & Pull Request Guidelines

1. **Do not commit Tekla binaries:** Never commit `Tekla.Structures.*.dll` or other proprietary Trimble/Tekla assemblies.
2. **Do not commit build artifacts:** Keep `bin/`, `obj/`, `dist/`, `Payload.zip`, and `PayloadPro.zip` out of commits.
3. **Keep V1 & V2 consistent:** `StairProCore` compiles the shared source files from `src/StairCore/`. If you modify `StairCore`, ensure both V1 (`StairPlugin`) and V2 (`StairProPlugin`) remain compatible.
4. **Add tests:** Geometry, riser calculation, stringer, tread, and railing changes in `StairCore` should include xUnit tests in `tests/StairCore.Tests/`.
5. **Follow C# 7.3 compatibility** in `src/` (and C# 5 syntax in `StairPlugin`/`StairProPlugin` files compiled by `DynamicPluginBuilder`).

## Reporting Bugs

Please use the [Bug Report](.github/ISSUE_TEMPLATE/bug_report.yml) template and include your Tekla Structures version, plugin edition (`SteelStair` V1 or `SteelStairPro` V2), stair layout type, and any error logs.

## Releasing

Releases are built locally because the plugins compile against the installed Tekla Structures DLLs.

```powershell
.\build-all.ps1
.\build-pro.ps1
.\tools\verify-release.ps1
```

Upload the files in `dist\` only after `verify-release.ps1` reports `OK`.
