param([Parameter(Mandatory=$true)][string]$PackageDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$fixture=Join-Path $root ('.tools/install-fork-fixture-'+[guid]::NewGuid().ToString('N'))
$plugins=Join-Path $fixture 'BepInEx/plugins'
New-Item -ItemType Directory -Force "$plugins/DFG-DudeWheresMyBoat","$plugins/Swiftfingers-BoatPins","$fixture/BepInEx/config" | Out-Null
$utf8=New-Object Text.UTF8Encoding($false)
$yaml="- manifestVersion: 1`n  name: ValheimModding-Jotunn`n  enabled: true`n- manifestVersion: 1`n  name: DFG-DudeWheresMyBoat`n  displayName: DudeWheresMyBoat`n  enabled: true`n- manifestVersion: 1`n  name: Swiftfingers-BoatPins`n  displayName: BoatPins`n  enabled: true`n"
[IO.File]::WriteAllText("$fixture/mods.yml",$yaml,$utf8)
[IO.File]::WriteAllText("$plugins/DFG-DudeWheresMyBoat/DudeWheresMyBoat.dll",'original fixture')
[IO.File]::WriteAllText("$plugins/Swiftfingers-BoatPins/BoatPins.dll",'companion fixture')
$config="[1 - General]`nEnabled = true`nTrackShips = false`nTrackCarts = true`nUpdateInterval = 7`n"
[IO.File]::WriteAllText("$fixture/BepInEx/config/com.dfg.dudewheresmyboat.cfg",$config,$utf8)
[IO.File]::WriteAllText("$fixture/BepInEx/config/com.swiftfingers.boatpins.cfg","[1 - Icons]`nUseCustomIcons = true`nColorPreset = Custom`nCustomColor = #AABBCC`n",$utf8)
& "$root/scripts/install-r2modman.ps1" -ProfilePath $fixture -PackageDirectory $PackageDirectory | Out-Null
$after=[IO.File]::ReadAllText("$fixture/mods.yml")
$blocks=[regex]::Matches($after,'(?ms)^- manifestVersion: [^\r\n]*\r?\n.*?(?=^- manifestVersion:|\z)')
foreach ($name in @('DFG-DudeWheresMyBoat','Swiftfingers-BoatPins')) {
    $entry=@($blocks | Where-Object { $_.Value -match ('(?m)^  name: '+[regex]::Escape($name)+'\r?$') })
    if ($entry.Count -ne 1 -or $entry[0].Value -notmatch '(?m)^  enabled: false\r?$') { throw "Old mod still enabled: $name" }
}
if (!(Test-Path "$plugins/DFG-DudeWheresMyBoat/DudeWheresMyBoat.dll.old") -or (Test-Path "$plugins/DFG-DudeWheresMyBoat/DudeWheresMyBoat.dll")) { throw 'Original DLL was not disabled' }
if (!(Test-Path "$plugins/Swiftfingers-BoatPins/BoatPins.dll.old") -or (Test-Path "$plugins/Swiftfingers-BoatPins/BoatPins.dll")) { throw 'Companion DLL was not disabled' }
$fork=Join-Path $plugins 'Swiftfingers-DudeWheresMyBoat'
if (!(Test-Path "$fork/DudeWheresMyBoat.dll")) { throw 'Standalone DLL missing' }
$newConfig=[IO.File]::ReadAllText("$fixture/BepInEx/config/com.dfg.dudewheresmyboat.cfg")
if (!$newConfig.StartsWith($config) -or $newConfig -notmatch '(?m)^CustomColor = #AABBCC\r?$') { throw 'Configuration migration lost original settings or custom color' }
$entry=@($blocks | Where-Object { $_.Value -match '(?m)^  name: Swiftfingers-DudeWheresMyBoat\r?$' })
if ($entry.Count -ne 1 -or $entry[0].Value -notmatch '(?m)^  authorName: Swiftfingers\r?$') { throw 'Fork metadata mismatch' }
$disabled=$after.Replace($entry[0].Value,$entry[0].Value.Replace('  enabled: true','  enabled: false'))
[IO.File]::WriteAllText("$fixture/mods.yml",$disabled,$utf8)
foreach ($file in Get-ChildItem -LiteralPath $fork -File -Recurse) { Rename-Item -LiteralPath $file.FullName -NewName ($file.Name+'.old') }
& "$root/scripts/install-r2modman.ps1" -ProfilePath $fixture -PackageDirectory $PackageDirectory | Out-Null
if (!(Test-Path "$fork/DudeWheresMyBoat.dll.old") -or (Test-Path "$fork/DudeWheresMyBoat.dll")) { throw 'Update did not preserve disabled fork state' }
if ([IO.File]::ReadAllText("$fixture/BepInEx/config/com.dfg.dudewheresmyboat.cfg") -cne $newConfig) { throw 'Repeated install changed configuration' }
'PASS: standalone profile migration, old DLL disabling, author metadata, original settings, companion colors and disabled update state.'
