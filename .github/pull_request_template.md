## Summary

<!-- Describe what this PR changes and why. -->

## Affected Projects

- [ ] `StairCore` / `StairProCore`
- [ ] `StairPlugin` (V1)
- [ ] `StairProPlugin` (V2)
- [ ] `StairInstaller` / `StairProInstaller`
- [ ] `tests/StairCore.Tests`
- [ ] Documentation / CI

## Checklist

- [ ] `dotnet test tests/StairCore.Tests/StairCore.Tests.csproj -c Release --nologo` passes
- [ ] No proprietary Trimble/Tekla DLLs (`Tekla.Structures.*.dll`) are included
- [ ] No build artifacts (`bin/`, `obj/`, `dist/`, `Payload*.zip`) are committed
