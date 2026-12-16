# Portable release, dependencies and cache policy

## Release

The `.github/workflows/release.yml` workflow builds the Rust runtime and the WPF launcher on Windows, publishes the launcher self-contained for win-x64, assembles a portable folder and attaches a ZIP plus SHA-256 file to a GitHub Release. Push a tag such as `v0.1.0`, or run the workflow manually and provide the version.

The package contains no game executable, game assets, saves, user profiles or shader caches. Users must supply their own legally obtained game files.

## Required components vs. plugins

This runtime does not have an ASI/ScriptHook plugin requirement. The launcher checks the game executable, the packaged VIctory runtime, DirectX 12 Agility SDK, AMD GPU/driver and optional FidelityFX upscaler. FSR is optional; it must not be forced on when its DLL is missing. The dependency checker opens official vendor sources only and never installs a third-party game mod automatically.

Run `Dependencies.cmd` from the extracted package. It scans the package and game folder, lists optional `plugins\` / `mods\` files, and can open official download pages for missing components.

## Cache discovery and reuse

Run `tools\Scan-Caches.ps1` to locate the Old Wolf, VIctory, AMD, Windows and NVIDIA cache folders and report their sizes.

Only the cache created by this exact Old Wolf runtime/profile is considered compatible for direct reuse. Other launchers may use different shader translators, pipeline keys, GPU identifiers, driver keys, serialization formats and cache lifetimes. The Launcher do Rafa project documents hard-link cache seeding for a specific larp-to-Donnie-Alpha pair whose shader keys were designed to match; that is not evidence that VIctory caches can be imported from arbitrary launchers. Therefore this tool discovers foreign caches but never copies or hard-links them. The launcher's own cache remains at `%LOCALAPPDATA%\OldWolf\cache`.

## Third-party runtime files

- Microsoft DirectX 12 Agility SDK: obtained from the official Microsoft NuGet package `Microsoft.Direct3D.D3D12` 1.620.2. The package contains multiple architectures; this x64 release must use `build/native/bin/x64/D3D12Core.dll`, never the first recursive match. The CI validates the PE machine is AMD64 (0x8664) before packaging. An ARM64 copy produces `D3D12_ERROR_INVALID_REDIST` (0x887E0003) on the x64 runtime.
- AMD FidelityFX: obtained from the official GPUOpen FidelityFX SDK v2.4.0 archive. The package retains AMD's license notice.
- AMD Adrenalin: install/update from AMD's official support page. Driver installation is a user action.

Sources:
- Microsoft Agility SDK: https://devblogs.microsoft.com/directx/directx12agility/
- Microsoft NuGet package: https://www.nuget.org/packages/Microsoft.Direct3D.D3D12
- AMD FidelityFX releases: https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/releases
- AMD FidelityFX license: https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/blob/main/Kits/FidelityFX/docs/license.md
- AMD drivers: https://www.amd.com/en/support/download/drivers.html
