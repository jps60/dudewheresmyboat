param([Parameter(Mandatory=$true)][string]$ProfilePath,[string]$PackageDirectory='')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if (!$PackageDirectory) { $PackageDirectory=Join-Path $root 'dist/package' }
$profile=[IO.Path]::GetFullPath($ProfilePath)
$package=[IO.Path]::GetFullPath($PackageDirectory)
$manifest=Get-Content -LiteralPath "$package/manifest.json" -Raw | ConvertFrom-Json
if ($manifest.name -cne 'BoatPins' -or $manifest.author -cne 'Swiftfingers') { throw 'Unexpected package' }
$version=[version]$manifest.version_number
$yamlPath=Join-Path $profile 'mods.yml'
$yaml=[IO.File]::ReadAllText($yamlPath)
$blocks=[regex]::Matches($yaml,'(?ms)^- manifestVersion: [^\r\n]*\r?\n.*?(?=^- manifestVersion:|\z)')
$existing=@($blocks | Where-Object { $_.Value -match '(?m)^  displayName: BoatPins\r?$' })
if ($existing.Count -gt 1) { throw 'Duplicate BoatPins entries' }
if ($yaml -notmatch '(?m)^  name: DFG-DudeWheresMyBoat\r?$') { throw 'Install DudeWheresMyBoat in this profile first' }
foreach ($required in @('DFG-DudeWheresMyBoat','ValheimModding-Jotunn')) {
    $entry=@($blocks | Where-Object { $_.Value -match ('(?m)^  name: '+[regex]::Escape($required)+'\r?$') })
    if ($entry.Count -ne 1 -or $entry[0].Value -notmatch '(?m)^  enabled: true\r?$') { throw "Required mod is missing or disabled: $required" }
}
$disabled=$existing.Count -eq 1 -and $existing[0].Value -match '(?m)^  enabled: false\r?$'
$suffix=if ($disabled) { '.old' } else { '' }
$modName=if ($existing.Count) { [regex]::Match($existing[0].Value,'(?m)^  name: ([^\r\n]+)').Groups[1].Value.Trim() } else { 'Swiftfingers-BoatPins' }
$plugins=[IO.Path]::GetFullPath((Join-Path $profile 'BepInEx/plugins'))
$target=[IO.Path]::GetFullPath((Join-Path $plugins $modName))
if (!$target.StartsWith($plugins+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Plugin path escaped profile' }
if (!$existing.Count -and (Test-Path -LiteralPath $target)) { throw 'Unregistered destination already exists; refusing to overwrite it' }
$backup=Join-Path $root ('.tools/backups/install-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Force $backup,"$target/icons" | Out-Null
Copy-Item -LiteralPath $yamlPath -Destination $backup
$source="$package/BepInEx/plugins/BoatPins"
$files=@{ 'BoatPins.dll'="$source/BoatPins.dll" }
foreach ($name in @('manifest.json','README.md','CHANGELOG.md','LICENSE','ARTWORK.txt','prompts.json','icon.png')) { $files[$name]="$package/$name" }
foreach ($file in Get-ChildItem "$source/icons" -Filter *.png) { $files['icons/'+$file.Name]=$file.FullName }
foreach ($name in $files.Keys) {
    $dest=Join-Path $target ($name+$suffix)
    if (Test-Path -LiteralPath $dest) {
        $old=Join-Path $backup $name
        New-Item -ItemType Directory -Force (Split-Path -Parent $old) | Out-Null
        Copy-Item -LiteralPath $dest -Destination $old
    }
}
if ([IO.File]::ReadAllText($yamlPath) -cne $yaml) { throw 'r2modman changed the profile during preparation; retry' }
foreach ($name in $files.Keys) {
    $dest=Join-Path $target ($name+$suffix)
    Copy-Item -LiteralPath $files[$name] -Destination ($dest+'.update')
    if (Test-Path -LiteralPath $dest) {
        $loaded=Join-Path $backup ('loaded-'+$name.Replace('/','-'))
        Move-Item -LiteralPath $dest -Destination $loaded
    }
    Move-Item -LiteralPath ($dest+'.update') -Destination $dest
    if ((Get-FileHash -LiteralPath $files[$name]).Hash -ne (Get-FileHash -LiteralPath $dest).Hash) { throw "Installed checksum mismatch: $name" }
}
$newline=if ($yaml.Contains("`r`n")) { "`r`n" } else { "`n" }
$entry=@"
- manifestVersion: 1
  name: $modName
  authorName: Swiftfingers
  websiteUrl: https://github.com/jps60/boat-pins
  displayName: BoatPins
  description: $($manifest.description | ConvertTo-Json -Compress)
  gameVersion: '0'
  networkMode: client
  packageType: other
  installMode: managed
  installedAtTime: $([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds())
  loaders: []
  dependencies:
$((@($manifest.dependencies) | ForEach-Object { '    - '+$_ }) -join "`n")
  incompatibilities: []
  optionalDependencies: []
  versionNumber:
    major: $($version.Major)
    minor: $($version.Minor)
    patch: $($version.Build)
  enabled: $((-not $disabled).ToString().ToLowerInvariant())
  onlineSource: false
  trustedPackage: false
"@
$entry=($entry -replace '\r?\n',$newline)+$newline
$updated=if ($existing.Count) { $yaml.Substring(0,$existing[0].Index)+$entry+$yaml.Substring($existing[0].Index+$existing[0].Length) } else { $yaml.TrimEnd()+$newline+$entry }
if ([IO.File]::ReadAllText($yamlPath) -cne $yaml) { throw 'r2modman changed the profile; backup retained and metadata was not overwritten' }
[IO.File]::WriteAllText(($yamlPath+'.update'),$updated,(New-Object Text.UTF8Encoding($false)))
[IO.File]::Replace(($yamlPath+'.update'),$yamlPath,(Join-Path $backup 'mods-before-replace.yml'))
Write-Output "Installed Boat Pins $version by Swiftfingers in $profile"
Write-Output "Backup: $backup"
Write-Output 'Restart Valheim to load the companion; press F1 and find Boat Pins. Restart r2modman to refresh its cached list.'
