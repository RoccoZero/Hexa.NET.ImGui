# RoccoZero.Hexa.NET.ImGui

Independent Windows x64 build of Hexa.NET.ImGui for Dear ImGui Docking.
One package provides Hexa.NET.ImGui.dll, Hexa.NET.ImGui.Backends.dll and a shared cimgui.dll.
The two managed assemblies retain the original namespaces and depend on HexaGen.Runtime.
Do not mix this package with the upstream packages or a different cimgui.dll.

```xml
<PackageReference Include="RoccoZero.Hexa.NET.ImGui" Version="1.93.1.1" />
```

Use the Win32 platform backend with Direct3D 11 or Vulkan. Both renderers and the core share one ImGui context.
The native code uses the static MSVC runtime (/MT), FreeType, 32-bit ImWchar and the docking branch.
Vulkan applications require a Vulkan driver and loader. Loading the core and using Direct3D 11 do not require the Vulkan loader.
The package includes .NET 8, .NET 10 and .NET 11 assets.

## Upgrade from 1.92.9b

- Recompile consumers against the new bindings. Dear ImGui changed draw flags and stroke defaults.
  Check custom drawing for half-pixel offsets, rounding, inverted rectangles and stroke alignment.
- The DX11 render state has no SamplerDefault field. DX11 and Vulkan expose GetRenderState.
- Use Vulkan AddTexture with image view and image layout. Use the current InitInfo and PipelineInfo layouts.
- See the [1.93.0](https://github.com/ocornut/imgui/releases/tag/v1.93.0) and
  [1.93.1](https://github.com/ocornut/imgui/releases/tag/v1.93.1) release notes for API changes.

## Reproduce the package

Use a clean checkout on Windows x64 with PowerShell 7.4+, Git, Visual Studio C++ x64 tools,
CMake, .NET 8, 9 and 10 runtimes and .NET 11 SDK. Run `pwsh -File package/build.ps1` from the repository root.
The default inputs reproduce package 1.93.1.1 for Dear ImGui 1.93.1. Build each new version in a clean checkout.
Generated sources and packages go into `artifacts/source` and `artifacts/pkg`.
The fork builds from the package projects. The upstream solution still contains the previous generated files and additional projects.

## Release automation

Once a day at 00:23 UTC, the workflow checks the latest stable Dear ImGui release and the cimgui docking submodule.
It waits for matching commits and skips published versions. The fourth version component reserves 100 revisions per upstream hotfix (a = 100, b = 200).
The workflow regenerates native and managed bindings, checks exports, native dependencies and structure layouts, and verifies the selected assemblies and runs a headless frame test on each target framework.
Only scheduled runs and explicitly selected manual releases publish. Push runs only build and test.
Configure NuGet Trusted Publishing for RoccoZero/Hexa.NET.ImGui, workflow publish.yml, environment release.
Use the NuGet.org account RoccoZero with permission to publish RoccoZero.Hexa.NET.ImGui.

## Notices

Based on [Hexa.NET.ImGui](https://github.com/HexaEngine/Hexa.NET.ImGui) by Juna Meinhold and contributors.
Portions of this software are copyright © 2025 The FreeType Project (www.freetype.org). All rights reserved.
See LICENSE.txt and the notices directory in the package for third-party licenses.
