[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?$')][string]$Version = '1.93.1.1',
    [ValidatePattern('^\d+\.\d+\.\d+[a-z]?$')][string]$Upstream = '1.93.1',
    [ValidatePattern('^[0-9a-f]{40}$')][string]$Core = 'dd1064ede97f3285e048fd857000dbb09b2a418d',
    [ValidatePattern('^[0-9a-f]{40}$')][string]$ImGui = '144727fad6ded3055d388dadc4072c9c25ee1891'
)

#Requires -Version 7.4
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location "$PSScriptRoot/.."
$work = Join-Path (Get-Location) 'artifacts'
$impl = "$work/impl"
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -prerelease -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (!$vs) { throw "Visual Studio C++ x64 tools are required." }
$vc = "$vs\VC\Auxiliary\Build\vcvars64.bat"
$env:PATH = "$vs\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin;$env:PATH"

function Get-Source([string]$Repo, [string]$Commit, [string]$Path) {
    if (!(Test-Path "$Path/.git")) {
        git init --quiet $Path

        git -C $Path fetch --quiet --depth=1 "https://github.com/$Repo.git" $Commit
        git -C $Path checkout --quiet --detach $Commit
    }
    if ((git -C $Path rev-parse HEAD) -ne $Commit) {
        throw "Unexpected checkout in $Path. Use a clean artifacts directory for a new version."
    }
}

Get-Source 'cimgui/cimgui' $Core "$work/core"
Get-Source 'ocornut/imgui' $ImGui "$work/core/imgui"
Get-Source 'RoccoZero/cimgui_impl' 'd31eabc9f71904d6d52448ef1f618e761c3bbceb' $impl
Get-Source 'LuaJIT/LuaJIT' 'b82d612fe6d4d9901e63cb9fb9d7ddd201b03180' "$work/lua"
Get-Source 'freetype/freetype' '526ec5c47b9ebccc4754c85ac0c0cdf7c85a5e9b' "$work/freetype"
Get-Source 'KhronosGroup/Vulkan-Headers' '2cd90f9d20df57eac214c148f3aed885372ddcfe' "$work/vulkan"
Get-Source 'KhronosGroup/Vulkan-Loader' 'da8d2caad9341ca8c5a7c3deba217d7da50a7c24' "$work/loader"

if ((git -C "$work/core" rev-parse HEAD:imgui) -ne $ImGui) {
    throw "cimgui and Dear ImGui revisions do not match."
}

Push-Location "$work/lua/src"
try {
    cmd.exe /d /c "call `"$vc`" && call msvcbuild.bat static"
} finally {
    Pop-Location
}

Push-Location "$work/core/generator"
try {
    cmd.exe /d /c "call `"$vc`" && ..\..\lua\src\luajit.exe generator.lua cl `"internal noimstrv constructors comments`""
} finally {
    Pop-Location
}

cmake -S package -B "$work/native" -A x64 "-DWORK:PATH=$work" "-DIMPL:PATH=$impl"
cmake --build "$work/native" --config Release --parallel
& "$work/native/Release/abi.exe" | Set-Content "$work/layout.txt"
$dumpbin = Get-ChildItem "$vs/VC/Tools/MSVC/*/bin/Hostx64/x64/dumpbin.exe" | Sort-Object FullName -Descending | Select-Object -First 1
$imports = & $dumpbin.FullName /dependents "$work/native/Release/cimgui.dll"
$imports | Write-Host
if ($imports -match '(vcruntime|msvcp|ucrtbase|freetype|libpng|zlib|ImGuiImpl).*\.dll') {
    throw 'Unexpected runtime dependency.'
}

$out = "$work/source/Generator/bin/Release/net9.0"
dotnet build Generator/Generator.csproj -c Release -o $out
Copy-Item "$work/core/cimgui.h" "$out/cimgui/"
Copy-Item "$work/core/generator/output/*.json" "$out/cimgui/"
foreach ($backend in 'vulkan', 'win32') {
    $header = "cimgui_impl_$backend.h"
    Copy-Item "$impl/include/$header" "$out/backends/include/"
}
Add-Content "$out/backends/include/cimgui_impl_vulkan.h" @"

#if CIMGUI_USE_VULKAN
CIMGUI_API struct ImGui_ImplVulkan_RenderState* CImGui_ImplVulkan_GetRenderState(void);
#endif
"@

Push-Location $out
try {
    dotnet Generator.dll
} finally {
    Pop-Location
}

$notices = New-Item -Path "$work/notices" -ItemType Directory -Force
Copy-Item "$work/core/LICENSE" "$notices/cimgui.txt"
Copy-Item "$work/core/imgui/LICENSE.txt" "$notices/imgui.txt"
Copy-Item "$impl/LICENSE.txt" "$notices/cimgui_impl.txt"
Copy-Item "$work/freetype/docs/FTL.TXT" "$notices/FreeType.txt"
Copy-Item "$work/loader/LICENSE.txt" "$notices/Vulkan-Loader.txt"
Copy-Item "$work/vulkan/LICENSE.md" "$notices/Vulkan-Headers.md"
Copy-Item "$work/vulkan/LICENSES/*.txt" $notices
dotnet pack package/Hexa.NET.ImGui.Backends.csproj -c Release "-p:Version=$Version" -o "$work/pkg"

# Avoid reusing a cached copy of the same package version.
$env:NUGET_PACKAGES = "$work/test-cache-$([guid]::NewGuid())"
dotnet restore package-test/Test.csproj "-p:PackageUnderTest=$Version" "-p:RestoreAdditionalProjectSources=$work/pkg"
$assets = Get-Content package-test/obj/project.assets.json -Raw | ConvertFrom-Json -AsHashtable
foreach ($tfm in 'net8.0', 'net10.0', 'net11.0') {
    $runtime = $assets.targets["$tfm/win-x64"]["RoccoZero.Hexa.NET.ImGui/$Version"].runtime
    foreach ($assembly in 'Hexa.NET.ImGui', 'Hexa.NET.ImGui.Backends') {
        if (!$runtime.ContainsKey("lib/$tfm/$assembly.dll")) {
            throw "NuGet did not select the $tfm build of $assembly."
        }
    }

    dotnet run --project package-test/Test.csproj -f $tfm -c Release --no-restore "-p:PackageUnderTest=$Version" -- $Upstream $work
}
