[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$GameDir = $env:SBG_GAME_DIR
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if ([string]::IsNullOrWhiteSpace($GameDir)) {
    $GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Super Battle Golf'
}
$GameDir = [System.IO.Path]::GetFullPath($GameDir)

$manifestPath = Join-Path $root 'manifest.json'
$manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
$version = [string]$manifest.version_number
$name = [string]$manifest.name
$author = [string]$manifest.author
$websiteUrl = [string]$manifest.website_url
if ($version -notmatch '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$') {
    throw "manifest.json version_number must be strict SemVer MAJOR.MINOR.PATCH, got '$version'."
}
if ($name -notmatch '^[A-Za-z0-9_]+$') {
    throw "manifest.json name contains characters unsuitable for a package path: '$name'."
}
if ($name -ne 'RulePresets') {
    throw "manifest.json name must be 'RulePresets', got '$name'."
}
if ([string]::IsNullOrWhiteSpace([string]$manifest.description) -or ([string]$manifest.description).Length -ge 120) {
    throw 'manifest.json description must be a non-empty short description under 120 characters.'
}
if ($author -ne 'lmkHenlo') {
    throw "manifest.json author must be 'lmkHenlo', got '$author'."
}
if ($websiteUrl -ne 'https://github.com/lmkHenlo/RulePresets') {
    throw "manifest.json website_url must be 'https://github.com/lmkHenlo/RulePresets', got '$websiteUrl'."
}
$dependencies = @($manifest.dependencies)
if ($dependencies.Count -ne 1 -or [string]$dependencies[0] -ne 'BepInEx-BepInExPack-5.4.2305') {
    throw 'manifest.json must declare only the current BepInEx-BepInExPack-5.4.2305 dependency.'
}

$csprojPath = Join-Path $root 'src\SbgRulePresets\SbgRulePresets.csproj'
$csproj = Get-Content -Raw -LiteralPath $csprojPath
$pluginSourcePath = Join-Path $root 'src\SbgRulePresets\RulePresetsPlugin.cs'
$pluginSource = Get-Content -Raw -LiteralPath $pluginSourcePath
$changelog = Get-Content -Raw -LiteralPath (Join-Path $root 'CHANGELOG.md')
$readme = Get-Content -Raw -LiteralPath (Join-Path $root 'README.md')
$readmeLines = $readme -split "`r?`n"
$packageReadmePath = Join-Path $root 'thunderstore\README.md'
if (-not (Test-Path -LiteralPath $packageReadmePath)) { throw 'thunderstore/README.md is missing.' }
$packageReadme = Get-Content -Raw -LiteralPath $packageReadmePath
$packageReadmeLines = $packageReadme -split "`r?`n"
$repositoryBlob = $websiteUrl.TrimEnd('/') + '/blob/main/'
if ($readmeLines[0] -ne '# RulePresets' -or $packageReadmeLines[0] -ne '# RulePresets') {
    throw 'README and thunderstore/README.md titles must both be # RulePresets (no space).'
}
$escapedVersion = [regex]::Escape($version)
if ($csproj -notmatch "<Version>$escapedVersion</Version>") { throw 'csproj Version does not match manifest.json.' }
if ($csproj -notmatch "<InformationalVersion>$escapedVersion</InformationalVersion>") { throw 'csproj InformationalVersion does not match manifest.json.' }
if ($pluginSource -notmatch ('PluginVersion\s*=\s*"' + $escapedVersion + '"')) { throw 'RulePresetsPlugin.PluginVersion does not match manifest.json.' }
if ($changelog -notmatch ('(?m)^## \[' + $escapedVersion + '\] - \d{4}-\d{2}-\d{2}\s*$')) { throw 'CHANGELOG.md has no dated heading for the manifest version.' }
if ($readmeLines -notcontains [string]$manifest.description) { throw 'README short description must be a standalone line identical to manifest.json description.' }
if ($readme -notmatch '\[!\[license\]\(https://img\.shields\.io/badge/license-MIT--0-blue\.svg\?style=flat-square\)\]\(LICENSE\)') {
    throw 'README must have the linked MIT-0 license badge used by the LightGreen documentation.'
}
if ($readme -notmatch '\[!\[standard-readme compliant\]\(https://img\.shields\.io/badge/readme%20style-standard-brightgreen\.svg\?style=flat-square\)\]\(https://github\.com/RichardLitt/standard-readme\)') {
    throw 'README must have the linked standard-readme compliant badge.'
}
if (-not $packageReadme.Contains('[![license](https://img.shields.io/badge/license-MIT--0-blue.svg?style=flat-square)](' + $repositoryBlob + 'LICENSE)')) {
    throw 'thunderstore/README.md must link its MIT-0 license badge to the GitHub LICENSE page.'
}
if ($packageReadme.Contains('[![standard-readme compliant]')) {
    throw 'thunderstore/README.md must not contain the standard-readme compliant badge; that badge is only for the repository README.'
}
if ($packageReadmeLines -notcontains [string]$manifest.description) {
    throw 'thunderstore/README.md short description must be a standalone line identical to manifest.json description.'
}
foreach ($doc in @($readme, $packageReadme)) {
    if ($doc -match '\.png') { throw 'README files must not reference .png files.' }
    if ($doc -match 'made by\s+(\*\*)?lmkHenlo') { throw 'README introductions must not credit "made by lmkHenlo".' }
}
if ($packageReadme -match '\]\((?!https?:|#|mailto:)[^)]+\)') {
    throw 'thunderstore/README.md may link only to absolute URLs or in-page anchors so links work on the Thunderstore page.'
}
$packageHeadings = @($packageReadmeLines | Where-Object { $_ -match '^## ' } | ForEach-Object { ($_ -replace '^## ', '').Trim() })
$readerSections = @('Table of Contents', 'What It Does', 'Install', 'Usage', 'Configuration', 'License')
if (($packageHeadings -join '|') -ne ($readerSections -join '|')) {
    throw 'thunderstore/README.md must be the end-user guide with only Table of Contents, What It Does, Install, Usage, Configuration, and License sections, in that order.'
}
$headings = @($readmeLines | Where-Object { $_ -match '^## ' } | ForEach-Object { ($_ -replace '^## ', '').Trim() })
$tocStart = [Array]::IndexOf($readmeLines, '## Table of Contents')
if ($tocStart -lt 0) { throw 'README must have a Table of Contents section.' }
$tocNames = New-Object System.Collections.Generic.List[string]
for ($i = $tocStart + 1; $i -lt $readmeLines.Length; $i++) {
    if ($readmeLines[$i] -match '^## ') { break }
    if ($readmeLines[$i] -match '^- \[([^\]]+)\]\(#[^)]+\)\s*$') { $tocNames.Add($Matches[1]) }
}
$expectedHeadings = @($headings | Where-Object { $_ -ne 'Table of Contents' })
if (($tocNames -join '|') -ne ($expectedHeadings -join '|')) {
    throw 'README Table of Contents must list every other level-2 section, once each, in document order.'
}
if ($headings.Count -eq 0 -or $headings[-1] -ne 'License') {
    throw 'README must end with License as its final level-2 section.'
}

$gameAssembly = Join-Path $GameDir 'Super Battle Golf_Data\Managed\GameAssembly.dll'
$bepInExCore = Join-Path $GameDir 'BepInEx\core\BepInEx.dll'
if (-not (Test-Path -LiteralPath $gameAssembly)) { throw "Super Battle Golf was not found at '$GameDir'." }
if (-not (Test-Path -LiteralPath $bepInExCore)) { throw "BepInEx 5 is not installed under '$GameDir\BepInEx'. Install it before building." }

$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER = '0'
$testProject = Join-Path $root 'tests\SbgRulePresets.Tests\SbgRulePresets.Tests.csproj'
& dotnet run --project $testProject -c $Configuration --disable-build-servers -p:UseSharedCompilation=false -m:1
if ($LASTEXITCODE -ne 0) { throw 'Unit checks failed.' }

& dotnet build $csprojPath -c $Configuration --disable-build-servers -p:UseSharedCompilation=false -m:1 "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Plugin build failed.' }

$distRoot = Join-Path $root 'dist'
$packageFolderName = "$author-$name-$version"
$stage = [System.IO.Path]::GetFullPath((Join-Path $distRoot $packageFolderName))
$expectedPrefix = [System.IO.Path]::GetFullPath($distRoot) + [System.IO.Path]::DirectorySeparatorChar
if (-not $stage.StartsWith($expectedPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to clean a staging path outside dist: $stage"
}
if (Test-Path -LiteralPath $stage) {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
New-Item -ItemType Directory -Force -Path (Join-Path $stage 'plugins') | Out-Null

$builtPlugin = Join-Path $root "src\SbgRulePresets\bin\$Configuration\netstandard2.1\SbgRulePresets.dll"
if (-not (Test-Path -LiteralPath $builtPlugin)) { throw "Built plugin was not found at $builtPlugin." }
Copy-Item -LiteralPath $builtPlugin -Destination (Join-Path $stage 'plugins\SbgRulePresets.dll')
foreach ($file in @('manifest.json', 'icon.png', 'CHANGELOG.md', 'LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination (Join-Path $stage $file)
}
Copy-Item -LiteralPath $packageReadmePath -Destination (Join-Path $stage 'README.md')
$stageDocs = Join-Path $stage 'docs'
New-Item -ItemType Directory -Force -Path $stageDocs | Out-Null
Get-ChildItem -LiteralPath (Join-Path $root 'docs') -File -Filter '*.md' |
    ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $stageDocs $_.Name) }
if (Get-ChildItem -LiteralPath $stageDocs -Recurse -File | Where-Object { $_.Extension -ne '.md' }) {
    throw 'The Thunderstore package docs folder must contain Markdown records only; screenshots stay in the repository.'
}

$archive = Join-Path $distRoot "$packageFolderName.zip"
if (Test-Path -LiteralPath $archive) {
    Remove-Item -LiteralPath $archive -Force
}
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $archive -CompressionLevel Optimal

$archiveInfo = Get-Item -LiteralPath $archive
Write-Host ("Built {0} ({1:N0} bytes)" -f $archiveInfo.FullName, $archiveInfo.Length)
