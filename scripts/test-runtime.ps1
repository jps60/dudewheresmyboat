param([Parameter(Mandatory=$true)][string]$GameDirectory,[Parameter(Mandatory=$true)][string]$ProfilePath,[string]$Dotnet='dotnet',[int]$TimeoutSeconds=90)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$game=(Resolve-Path -LiteralPath $GameDirectory).Path
$profile=(Resolve-Path -LiteralPath $ProfilePath).Path
if (Get-Process valheim -ErrorAction SilentlyContinue) { throw 'Valheim is running; refusing a second instance.' }
if (!(Get-Process steam -ErrorAction SilentlyContinue)) { throw 'Steam must be running for the private startup probe.' }
& $Dotnet build "$project/tests/RuntimeProbe/RuntimeProbe.csproj" -c Release "-p:GameManagedDirectory=$game/valheim_Data/Managed"
if ($LASTEXITCODE) { throw 'Probe build failed' }
$private=Join-Path $project '.tools/runtime-map-toggle'
$plugins=Join-Path $private 'BepInEx/plugins'
if (Test-Path -LiteralPath $private) { throw 'Private probe directory already exists; use a fresh checkout or rename the prior probe directory.' }
New-Item -ItemType Directory -Force "$private/BepInEx/core",$plugins,"$private/saves" | Out-Null
Copy-Item "$profile/BepInEx/core/*" "$private/BepInEx/core/" -Recurse
Copy-Item "$profile/BepInEx/plugins/ValheimModding-Jotunn" $plugins -Recurse
New-Item -ItemType Directory -Force "$plugins/DudeWheresMyBoat/icons" | Out-Null
Copy-Item "$project/src/DudeWheresMyBoat/bin/Release/net462/DudeWheresMyBoat.dll" "$plugins/DudeWheresMyBoat/"
Copy-Item "$project/src/DudeWheresMyBoat/Icons/*.png" "$plugins/DudeWheresMyBoat/icons/"
Copy-Item "$project/tests/RuntimeProbe/bin/Release/net462/RuntimeProbe.dll" $plugins
New-Item -ItemType Directory -Force "$private/BepInEx/config" | Out-Null
[IO.File]::WriteAllText("$private/BepInEx/config/com.dfg.dudewheresmyboat.cfg","[1 - General]`nEnabled = true`nTrackShips = false`nTrackCarts = true`nUpdateInterval = 7`n[1 - Icons]`nUseCustomIcons = true`nColorPreset = Red`nCustomColor = #ABCDEF`n[2 - Tracking]`nTrackSiegeEngines = false`n[3 - Raft]`nColorOverride = #112233`nIconFile = missing.png`n")
$reg='Software\IronGate\Valheim'
$key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($reg)
$snapshot=@{}
if ($key) { try { foreach ($name in $key.GetValueNames()) { $snapshot[$name]=@{Value=$key.GetValue($name);Kind=$key.GetValueKind($name)} } } finally { $key.Close() } }
$snapshot | Export-Clixml "$private/prefs-before.clixml"
& reg.exe export 'HKCU\Software\IronGate\Valheim' "$private/prefs-before.reg" /y | Out-Null
if ($LASTEXITCODE) { throw 'Unable to preserve PlayerPrefs as raw registry data' }
$probe=$null
try {
    if (Get-Process valheim -ErrorAction SilentlyContinue) { throw 'Valheim started; refusing a parallel launch.' }
    $arguments=@('-batchmode','-nographics','--doorstop-enabled','true','--doorstop-target-assembly',('"'+$private+'\BepInEx\core\BepInEx.Preloader.dll"'),'-savedir',('"'+$private+'\saves"'),'-logFile',('"'+$private+'\Player.log"'))
    $probe=Start-Process -FilePath "$game/valheim.exe" -ArgumentList $arguments -WorkingDirectory $game -WindowStyle Hidden -PassThru
    $probe.Id | Set-Content "$private/process-id.txt"
    if (!$probe.WaitForExit($TimeoutSeconds*1000)) { throw 'Private probe timed out.' }
    $log=[IO.File]::ReadAllText("$private/BepInEx/LogOutput.log")
    if ($probe.ExitCode -ne 0 -or $log -notmatch 'BOAT PROBE PASS:') { throw 'Private probe failed; inspect its private logs.' }
    $log -split '\r?\n' | Where-Object { $_ -match 'BOAT PASS:|BOAT PROBE PASS:' }
} finally {
    if ($probe -and !$probe.HasExited) { Stop-Process -Id $probe.Id; $probe.WaitForExit() }
    $key=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($reg)
    try {
        foreach ($name in $key.GetValueNames()) { if (!$snapshot.ContainsKey($name)) { $key.DeleteValue($name) } }
    } finally { $key.Close() }
    & reg.exe import "$private/prefs-before.reg" | Out-Null
    if ($LASTEXITCODE) { throw 'PlayerPrefs restoration failed' }
    $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($reg)
    try {
        foreach ($name in $snapshot.Keys) {
            $actual=$key.GetValue($name); $expected=$snapshot[$name].Value
            $same=if ($snapshot[$name].Kind -eq [Microsoft.Win32.RegistryValueKind]::DWord) { ([long]$actual -band 4294967295L) -eq ([long]$expected -band 4294967295L) }
                elseif ($snapshot[$name].Kind -eq [Microsoft.Win32.RegistryValueKind]::Binary) { [Convert]::ToBase64String($actual) -ceq [Convert]::ToBase64String([byte[]]$expected) }
                else { [string]$actual -ceq [string]$expected }
            if (!$same -or $key.GetValueKind($name) -ne $snapshot[$name].Kind) { throw "PlayerPrefs restoration mismatch: $name" }
        }
        if ($key.GetValueNames().Count -ne $snapshot.Count) { throw 'PlayerPrefs key count changed' }
    } finally { $key.Close() }
    'PASS: all user graphics/audio preferences restored and verified.'
}
