param([Parameter(Mandatory=$true)][string]$ArchivePath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $PSScriptRoot
[xml]$project = Get-Content "$root/src/DudeWheresMyBoat/DudeWheresMyBoat.csproj"
$expected = @('manifest.json','README.md','CHANGELOG.md','LICENSE','ARTWORK.txt','prompts.json','icon.png','UPSTREAM.txt','BepInEx/plugins/DudeWheresMyBoat/DudeWheresMyBoat.dll')
$expected += @(Get-ChildItem "$root/src/DudeWheresMyBoat/Icons" -Filter *.png | ForEach-Object { 'BepInEx/plugins/DudeWheresMyBoat/icons/' + $_.Name })
$zip = [IO.Compression.ZipFile]::OpenRead([IO.Path]::GetFullPath($ArchivePath))
try {
    $actual = @($zip.Entries | ForEach-Object FullName)
    if ($actual.Count -ne $expected.Count -or @($actual | Select-Object -Unique).Count -ne $actual.Count) { throw 'Unexpected entry count or duplicates' }
    foreach ($path in $expected) { if ($actual -cnotcontains $path) { throw "Missing entry $path" } }
    foreach ($entry in $zip.Entries) {
        $relative = $entry.FullName
        $source = switch ($relative) {
            'manifest.json' { $null; break }
            'BepInEx/plugins/DudeWheresMyBoat/DudeWheresMyBoat.dll' { "$root/src/DudeWheresMyBoat/bin/Release/net462/DudeWheresMyBoat.dll"; break }
            { $_.StartsWith('BepInEx/plugins/DudeWheresMyBoat/icons/') } { "$root/src/DudeWheresMyBoat/Icons/" + [IO.Path]::GetFileName($_); break }
            default { Join-Path $root $relative }
        }
        if ($source) {
            $stream=$entry.Open(); $sha=[Security.Cryptography.SHA256]::Create()
            try { $hash=([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-','') } finally { $stream.Dispose(); $sha.Dispose() }
            if ($hash -ne (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash) { throw "Packaged content mismatch: $relative" }
        }
    }
    $reader=New-Object IO.StreamReader($zip.GetEntry('manifest.json').Open())
    try { $manifest=$reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
    if ($manifest.author -cne 'Swiftfingers' -or $manifest.version_number -cne [string]$project.Project.PropertyGroup.Version -or $manifest.name -cne 'DudeWheresMyBoat') { throw 'Manifest metadata mismatch' }
    if ($manifest.dependencies.Count -ne 2 -or @($manifest.dependencies | Where-Object { $_ -match 'DFG-DudeWheresMyBoat|BoatPins' }).Count) { throw 'Standalone package must not depend on the original tracker or companion' }
    'PASS: package paths, contents, checksums, author, version and dependency.'
} finally { $zip.Dispose() }
