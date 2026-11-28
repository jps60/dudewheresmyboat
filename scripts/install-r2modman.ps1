param([Parameter(Mandatory=$true)][string]$ProfilePath,[string]$PackageDirectory='')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if (!$PackageDirectory) { $PackageDirectory=Join-Path $root 'dist/package' }
$profile=[IO.Path]::GetFullPath($ProfilePath)
$package=[IO.Path]::GetFullPath($PackageDirectory)
$manifest=Get-Content -LiteralPath "$package/manifest.json" -Raw | ConvertFrom-Json
if ($manifest.name -cne 'DudeWheresMyBoat' -or $manifest.author -cne 'Swiftfingers') { throw 'Unexpected package' }
$version=[version]$manifest.version_number
if ([Reflection.AssemblyName]::GetAssemblyName("$package/BepInEx/plugins/DudeWheresMyBoat/DudeWheresMyBoat.dll").Version.ToString(3) -ne $manifest.version_number) { throw 'DLL version mismatch' }
$yamlPath=Join-Path $profile 'mods.yml'
$yaml=[IO.File]::ReadAllText($yamlPath)
$blocks=[regex]::Matches($yaml,'(?ms)^- manifestVersion: [^\r\n]*\r?\n.*?(?=^- manifestVersion:|\z)')
$jotunn=@($blocks | Where-Object { $_.Value -match '(?m)^  name: ValheimModding-Jotunn\r?$' })
if ($jotunn.Count -ne 1 -or $jotunn[0].Value -notmatch '(?m)^  enabled: true\r?$') { throw 'Enable Jotunn in this profile first' }
$old=@($blocks | Where-Object { $_.Value -match '(?m)^  name: DFG-DudeWheresMyBoat\r?$' -or $_.Value -match '(?m)^  displayName: BoatPins\r?$' })
$existing=@($blocks | Where-Object { $_.Value -match '(?m)^  name: Swiftfingers-DudeWheresMyBoat\r?$' })
if ($existing.Count -gt 1) { throw 'Duplicate fork entries' }
$disabled=$existing.Count -eq 1 -and $existing[0].Value -match '(?m)^  enabled: false\r?$'
$suffix=if ($disabled) { '.old' } else { '' }
$plugins=[IO.Path]::GetFullPath((Join-Path $profile 'BepInEx/plugins'))
$target=[IO.Path]::GetFullPath((Join-Path $plugins 'Swiftfingers-DudeWheresMyBoat'))
$pluginPrefix=$plugins+[IO.Path]::DirectorySeparatorChar
if (!$target.StartsWith($pluginPrefix,[StringComparison]::OrdinalIgnoreCase)) { throw 'Target escaped plugins directory' }
if (!$existing.Count -and (Test-Path -LiteralPath $target)) { throw 'Unregistered fork destination exists' }
$backup=Join-Path $root ('.tools/backups/fork-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Force $backup | Out-Null
Copy-Item -LiteralPath $yamlPath -Destination $backup
$oldRoots=@()
foreach ($entry in $old) {
    $name=[regex]::Match($entry.Value,'(?m)^  name: ([^\r\n]+)').Groups[1].Value.Trim()
    $path=[IO.Path]::GetFullPath((Join-Path $plugins $name))
    if (!$path.StartsWith($pluginPrefix,[StringComparison]::OrdinalIgnoreCase)) { throw 'Old mod path escaped plugins directory' }
    if (Test-Path -LiteralPath $path) {
        Copy-Item -LiteralPath $path -Destination (Join-Path $backup $name) -Recurse
        $oldRoots += $path
        foreach ($file in Get-ChildItem -LiteralPath $path -Recurse -File | Where-Object { !$_.Name.EndsWith('.old') }) {
            if (Test-Path -LiteralPath ($file.FullName+'.old')) { throw 'Conflicting disabled file exists; no mods were changed' }
        }
    }
}
$config=Join-Path $profile 'BepInEx/config/com.dfg.dudewheresmyboat.cfg'
$companionConfig=Join-Path $profile 'BepInEx/config/com.swiftfingers.boatpins.cfg'
$configExisted=Test-Path -LiteralPath $config
$configBefore=if ($configExisted) { [IO.File]::ReadAllText($config) } else { '' }
if ($configExisted) { Copy-Item -LiteralPath $config -Destination $backup }
$configAfter=$configBefore
if (Test-Path -LiteralPath $companionConfig) {
    Copy-Item -LiteralPath $companionConfig -Destination $backup
    $source=[IO.File]::ReadAllText($companionConfig)
    foreach ($section in [regex]::Matches($source,'(?ms)^\[([^\]\r\n]+)\][^\r\n]*\r?\n.*?(?=^\[|\z)')) {
        $sectionHeader='['+$section.Groups[1].Value+']'
        if ($configAfter -notmatch ('(?m)^'+[regex]::Escape($sectionHeader)+'\r?$')) { $configAfter += "`n`n"+$section.Value }
    }
}
$files=@{}
foreach ($file in Get-ChildItem -LiteralPath "$package/BepInEx/plugins/DudeWheresMyBoat" -File -Recurse) {
    $relative=$file.FullName.Substring(([IO.Path]::GetFullPath("$package/BepInEx/plugins/DudeWheresMyBoat")).Length+1)
    $files[$relative]=$file.FullName
}
foreach ($name in @('manifest.json','README.md','CHANGELOG.md','LICENSE','ARTWORK.txt','prompts.json','icon.png','UPSTREAM.txt')) { $files[$name]=Join-Path $package $name }
foreach ($name in $files.Keys) { if (!(Test-Path -LiteralPath $files[$name])) { throw "Package file missing: $name" } }
$newline=if ($yaml.Contains("`r`n")) { "`r`n" } else { "`n" }
$newEntry=@"
- manifestVersion: 1
  name: Swiftfingers-DudeWheresMyBoat
  authorName: Swiftfingers
  websiteUrl: https://github.com/jps60/dudewheresmyboat
  displayName: DudeWheresMyBoat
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
$newEntry=($newEntry -replace '\r?\n',$newline)+$newline
$updated=if ($blocks.Count) { $yaml.Substring(0,$blocks[0].Index) } else { $yaml }
foreach ($entry in $blocks) {
    if ($old -contains $entry) { $updated += [regex]::Replace($entry.Value,'(?m)^  enabled: true\r?$','  enabled: false') }
    elseif ($existing -contains $entry) { $updated += $newEntry }
    else { $updated += $entry.Value }
}
if (!$existing.Count) { $updated=$updated.TrimEnd()+$newline+$newEntry }
if ([IO.File]::ReadAllText($yamlPath) -cne $yaml) { throw 'r2modman changed the profile during preparation; retry' }
$renamed=New-Object Collections.Generic.List[string]
$installed=New-Object Collections.Generic.List[string]
$previous=@{}
try {
    foreach ($path in $oldRoots) {
        foreach ($file in Get-ChildItem -LiteralPath $path -Recurse -File | Where-Object { !$_.Name.EndsWith('.old') }) {
            Move-Item -LiteralPath $file.FullName -Destination ($file.FullName+'.old')
            $renamed.Add($file.FullName)
        }
    }
    foreach ($name in $files.Keys) {
        $dest=[IO.Path]::GetFullPath((Join-Path $target ($name+$suffix)))
        if (!$dest.StartsWith($target+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Package path escaped target' }
        New-Item -ItemType Directory -Force (Split-Path -Parent $dest) | Out-Null
        if (Test-Path -LiteralPath $dest) {
            $prior=Join-Path $backup ('previous-target/'+$name)
            New-Item -ItemType Directory -Force (Split-Path -Parent $prior) | Out-Null
            Move-Item -LiteralPath $dest -Destination $prior
            $previous[$dest]=$prior
        }
        Copy-Item -LiteralPath $files[$name] -Destination $dest
        $installed.Add($dest)
        if ((Get-FileHash -LiteralPath $files[$name]).Hash -ne (Get-FileHash -LiteralPath $dest).Hash) { throw "Installed checksum mismatch: $name" }
    }
    if ($configExisted -and [IO.File]::ReadAllText($config) -cne $configBefore) { throw 'Original configuration changed during install; rolling back' }
    if ($configAfter -cne $configBefore) { [IO.File]::WriteAllText($config,$configAfter,(New-Object Text.UTF8Encoding($false))) }
    if ([IO.File]::ReadAllText($yamlPath) -cne $yaml) { throw 'r2modman changed the profile; rolling back' }
    [IO.File]::WriteAllText(($yamlPath+'.update'),$updated,(New-Object Text.UTF8Encoding($false)))
    [IO.File]::Replace(($yamlPath+'.update'),$yamlPath,(Join-Path $backup 'mods-before-replace.yml'))
} catch {
    foreach ($dest in $installed) { if (Test-Path -LiteralPath $dest) { Move-Item -LiteralPath $dest -Destination (Join-Path $backup ('failed-'+[guid]::NewGuid().ToString('N'))) } }
    foreach ($dest in $previous.Keys) { Move-Item -LiteralPath $previous[$dest] -Destination $dest }
    foreach ($original in $renamed) { Move-Item -LiteralPath ($original+'.old') -Destination $original }
    if ($configExisted) { Copy-Item -LiteralPath (Join-Path $backup 'com.dfg.dudewheresmyboat.cfg') -Destination $config -Force }
    elseif (Test-Path -LiteralPath $config) { Move-Item -LiteralPath $config -Destination (Join-Path $backup 'failed-config.cfg') }
    throw
}
Write-Output "Installed standalone DudeWheresMyBoat $version by Swiftfingers in $profile"
Write-Output 'Original DFG mod and BoatPins companion disabled; files and configurations backed up.'
Write-Output "Backup: $backup"
Write-Output 'Restart Valheim to load the fork. Press F1 and find DudeWheresMyBoat. Restart r2modman to refresh its cached list.'
