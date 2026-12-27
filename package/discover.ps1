[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$release = (gh api repos/ocornut/imgui/releases/latest --jq .tag_name).Trim()
if ($release -cnotmatch '^v(\d+\.\d+\.\d+)([a-z]?)$') {
    throw "Unrecognized Dear ImGui tag: $release"
}

# Reserve two decimal digits per upstream hotfix for binding revisions.
$version = $Matches[1]
if ($Matches[2]) {
    $version += '.' + (100 * ([int][char]$Matches[2] - [int][char]'a' + 1))
} elseif ($release -eq 'v1.93.1') {
    $version += '.1'
}

$id = 'roccozero.hexa.net.imgui'
$result = Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$id/index.json" -SkipHttpErrorCheck
if ($result.StatusCode -eq 200) {
    $versions = ($result.Content | ConvertFrom-Json).versions
    if ($versions -contains $version) {
        Write-Host "$version is already on NuGet."
        return
    }
} elseif ($result.StatusCode -ne 404) {
    throw "NuGet returned HTTP $($result.StatusCode)."
}

$tag = "$release-docking"
$refs = git ls-remote https://github.com/ocornut/imgui.git "refs/tags/$tag" "refs/tags/$tag^{}"
if (!$refs) { throw "Missing docking tag $tag." }
$imgui = ($refs | Select-Object -Last 1).Split()[0]
$core = gh api repos/cimgui/cimgui/commits/docking_inter --jq .sha
$submodule = gh api "repos/cimgui/cimgui/contents/imgui?ref=$core" --jq .sha
if ($submodule -ne $imgui) {
    Write-Host "cimgui is not pinned to $tag yet. Retrying on the next schedule."
    return
}

foreach ($sha in $core, $imgui) {
    if ($sha -cnotmatch '^[0-9a-f]{40}$') { throw "Invalid commit." }
}

"version=$version"
"core=$core"
"imgui=$imgui"
"upstream=$($release.Substring(1))"
