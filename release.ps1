<#
.SYNOPSIS
    Builds the two Windows installers (Velopack) and, with -Publish, uploads them to one GitHub release
    that installed apps pick up through auto-update.

.DESCRIPTION
    Editions (same source, -p:Edition=...):
      Image    - image generation only.      packId VertexAIStudioApp,      channel "win" (as before)
      Lookbook - image generation + lookbook. packId VertexAIStudioLookbook, channel "lookbook"
    Each has its own install folder (%LOCALAPPDATA%\<packId>) and update channel; both share the data folder
    %LOCALAPPDATA%\VertexAIStudio (conversations, settings), which must differ from the install folders
    because an install folder is wiped on uninstall.

    Version = <Version> in src/ImageStudio.App/ImageStudio.App.csproj (bump it for every release).
    Output: artifacts\releases\<edition>\<packId>-<channel>-Setup.exe (+ full/delta .nupkg, releases.<channel>.json).

    Requirements: .NET 8 SDK, Node.js (bundled as the embedded proxy runtime),
    vpk (dotnet tool install -g vpk --version 1.2.161), gh (logged in) for -Publish.

.EXAMPLE
    .\release.ps1                       # build both installers
    .\release.ps1 -Publish              # build both + GitHub release v<version>
    .\release.ps1 -Editions Lookbook    # one edition only
#>
param([switch]$Publish, [string[]]$Editions = @("Lookbook", "Image"))
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSCommandPath
$repoUrl = "https://github.com/designloves2/Vertex-AI-Studio"
$csproj = Join-Path $root "src\ImageStudio.App\ImageStudio.App.csproj"
$version = ([xml](Get-Content $csproj -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
Write-Host "Vertex AI Studio $version"

$editionInfo = @{
    Image    = @{ PackId = "VertexAIStudioApp";      Channel = "win";      Title = "Vertex AI Studio" }
    Lookbook = @{ PackId = "VertexAIStudioLookbook"; Channel = "lookbook"; Title = "Vertex AI Studio Lookbook" }
}

# .NET 8 SDK: system install, else the per-user one.
if (-not ((Get-Command dotnet -ErrorAction SilentlyContinue) -and (dotnet --list-sdks 2>$null)) -and (Test-Path "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe")) {
    $env:DOTNET_ROOT = "$env:LOCALAPPDATA\Microsoft\dotnet"
    $env:Path = "$env:DOTNET_ROOT;$env:Path"
}
$env:Path = "$env:USERPROFILE\.dotnet\tools;$env:Path"
if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) { throw "vpk not found: dotnet tool install -g vpk --version 1.2.161" }

dotnet test (Join-Path $root "tests\ImageStudio.Tests") -c Release
if ($LASTEXITCODE) { throw "tests failed" }

$token = $null
if ($Publish) { $token = (gh auth token).Trim() }
$published = $false

foreach ($edition in $Editions) {
    $info = $editionInfo[$edition]
    if (-not $info) { throw "Unknown edition: $edition" }
    Write-Host "=== $edition ($($info.PackId), channel $($info.Channel)) ==="
    $publishDir = Join-Path $root "artifacts\publish-$edition"
    $releaseDir = Join-Path $root "artifacts\releases\$edition"
    if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
    New-Item -ItemType Directory -Force $releaseDir | Out-Null

    dotnet publish $csproj -c Release -r win-x64 --self-contained -p:Edition=$edition -o $publishDir
    if ($LASTEXITCODE) { throw "dotnet publish failed ($edition)" }

    # Embedded Vertex OpenAI Proxy: index.js + production node_modules + node.exe under <app>\proxy.
    $proxySrc = Join-Path $root "proxy"
    $proxyOut = Join-Path $publishDir "proxy"
    New-Item -ItemType Directory -Force $proxyOut | Out-Null
    foreach ($f in "index.js", "package.json", "package-lock.json", "LICENSE", "UPSTREAM_COMMIT") { Copy-Item (Join-Path $proxySrc $f) $proxyOut }
    Push-Location $proxyOut
    try { npm ci --omit=dev --no-audit --no-fund; if ($LASTEXITCODE) { throw "npm ci failed" } } finally { Pop-Location }
    $node = (Get-Command node -ErrorAction Stop).Source
    New-Item -ItemType Directory -Force (Join-Path $proxyOut "node") | Out-Null
    Copy-Item $node (Join-Path (Join-Path $proxyOut "node") "node.exe")
    Write-Host "Embedded proxy: $(Get-Content (Join-Path $proxySrc 'UPSTREAM_COMMIT')) with node $(& $node --version)"

    if ($Publish) {
        # Previous release of this channel lets vpk build a small delta package for auto-update.
        vpk download github --repoUrl $repoUrl --token $token --channel $info.Channel -o $releaseDir
    }

    vpk pack --packId $info.PackId --packVersion $version --runtime win-x64 --channel $info.Channel --packDir $publishDir `
        --mainExe VertexAIStudio.exe --packTitle $info.Title --packAuthors "designloves2" `
        --icon (Join-Path $root "src\ImageStudio.App\Assets\app.ico") -o $releaseDir
    if ($LASTEXITCODE) { throw "vpk pack failed ($edition)" }

    if ($Publish) {
        $args = @("upload", "github", "--repoUrl", $repoUrl, "--token", $token, "-o", $releaseDir, "--channel", $info.Channel,
                  "--releaseName", "Vertex AI Studio v$version", "--tag", "v$version", "--publish")
        if ($published) { $args += "--merge" }
        & vpk @args
        if ($LASTEXITCODE) { throw "vpk upload failed ($edition)" }
        $published = $true
    }
    Write-Host "Installer: $(Join-Path $releaseDir "$($info.PackId)-$($info.Channel)-Setup.exe")"
}
if ($Publish) { Write-Host "Published: $repoUrl/releases/tag/v$version" }
