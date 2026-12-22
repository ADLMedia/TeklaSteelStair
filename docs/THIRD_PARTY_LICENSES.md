# Third-Party Licenses & Notices

This project is licensed under the **MIT License** (see [LICENSE](../LICENSE)). Below are the third-party packages, tools, and trademark notices associated with this repository.

## NuGet & Test Dependencies

| Package | Version | License | Usage |
| --- | --- | --- | --- |
| `Microsoft.NETFramework.ReferenceAssemblies` | `1.0.3` | MIT | Build-time .NET Framework 4.0 / 4.8 reference assemblies (`PrivateAssets="all"`) |
| `Microsoft.NET.Test.Sdk` | `17.11.1` | MIT | Test host & runner infrastructure for `StairCore.Tests` |
| `xunit` | `2.9.2` | Apache-2.0 | Unit testing framework for `StairCore.Tests` |
| `xunit.runner.visualstudio` | `2.8.2` | Apache-2.0 | Visual Studio / `dotnet test` adapter for xUnit |

## Asset Generation Tooling (`tools/generate_assets.py`)

| Package | License | Usage |
| --- | --- | --- |
| `Pillow` (`PIL`) | HPND (MIT-CMU) | Optional build-time script to generate transparent CAD schematic PNGs, dropdown icons, and catalog `.bmp` files |

## Trimble / Tekla Structures Notice

- **Tekla®** and **Tekla Structures®** are registered trademarks of **Trimble Inc.** (or its subsidiaries).
- This project is an independent open-source plugin suite and is not affiliated with, endorsed by, or sponsored by Trimble Inc.
- Proprietary Tekla Structures runtime libraries (`Tekla.Structures.*.dll`) are **not** included in this repository or its release installers; a licensed local installation of Tekla Structures is required to build the plugin projects and to run the plugins.
