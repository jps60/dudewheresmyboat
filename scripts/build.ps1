param([Parameter(Mandatory=$true)][string]$ManagedDirectory, [string]$Dotnet='dotnet')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $managed = (Resolve-Path -LiteralPath $ManagedDirectory).Path
    & $Dotnet restore src/DudeWheresMyBoat/DudeWheresMyBoat.csproj --locked-mode
    if ($LASTEXITCODE) { throw 'Restore failed' }
    & $Dotnet build src/DudeWheresMyBoat/DudeWheresMyBoat.csproj -c Release --no-restore "-p:GameManagedDirectory=$managed"
    if ($LASTEXITCODE) { throw 'Build failed' }
    & $Dotnet run --project tests/DudeWheresMyBoat.Checks -c Release
    if ($LASTEXITCODE) { throw 'Color checks failed' }
    [xml]$project = Get-Content src/DudeWheresMyBoat/DudeWheresMyBoat.csproj
    $version = [string]$project.Project.PropertyGroup.Version
    if ($project.Project.PropertyGroup.Authors -cne 'Swiftfingers') { throw 'Author mismatch' }
    if ((Get-Content src/DudeWheresMyBoat/Plugin.cs -Raw) -notmatch ('public const string Version = "' + [regex]::Escape($version) + '";')) { throw 'Plugin version mismatch' }
    if ([IO.File]::ReadAllText((Join-Path $root 'README.md')) -notmatch ('Version ' + [regex]::Escape($version) + ' . Author: Swiftfingers')) { throw 'README version mismatch' }
    if ((Get-Content CHANGELOG.md -Raw) -notmatch ('(?m)^## ' + [regex]::Escape($version) + '\r?$')) { throw 'Changelog version mismatch' }
    if ([Reflection.AssemblyName]::GetAssemblyName((Join-Path $root 'src/DudeWheresMyBoat/bin/Release/net462/DudeWheresMyBoat.dll')).Version.ToString(3) -ne $version) { throw 'Assembly version mismatch' }
    $stage = Join-Path $root ('dist/staging-' + [guid]::NewGuid().ToString('N'))
    $plugin = Join-Path $stage 'BepInEx/plugins/DudeWheresMyBoat'
    New-Item -ItemType Directory -Force $plugin | Out-Null
    Copy-Item src/DudeWheresMyBoat/bin/Release/net462/DudeWheresMyBoat.dll $plugin
    Copy-Item src/DudeWheresMyBoat/Icons (Join-Path $plugin 'icons') -Recurse
    Copy-Item README.md,CHANGELOG.md,LICENSE,ARTWORK.txt,prompts.json,icon.png,UPSTREAM.txt $stage
    $manifest = [ordered]@{ name='DudeWheresMyBoat'; author='Swiftfingers'; version_number=$version; website_url='https://github.com/jps60/dudewheresmyboat'; description='Standalone DudeWheresMyBoat fork: eight vehicle types, optional custom icons, preset and hex colors, and local-only map pins.'; dependencies=@('denikson-BepInExPack_Valheim-5.4.2360','ValheimModding-Jotunn-2.30.2') }
    [IO.File]::WriteAllText((Join-Path $stage 'manifest.json'),($manifest | ConvertTo-Json -Depth 8),(New-Object Text.UTF8Encoding($false)))
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $archive = Join-Path $root "dist/DudeWheresMyBoat-$version.zip"
    $stream = [IO.File]::Open($archive,[IO.FileMode]::Create)
    $zip = New-Object IO.Compression.ZipArchive($stream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in Get-ChildItem -LiteralPath $stage -Recurse -File | Sort-Object FullName) {
            $entry = $zip.CreateEntry($file.FullName.Substring($stage.Length+1).Replace('\','/'),[IO.Compression.CompressionLevel]::Optimal)
            $entry.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
            $source = [IO.File]::OpenRead($file.FullName); $dest = $entry.Open()
            try { $source.CopyTo($dest) } finally { $source.Dispose(); $dest.Dispose() }
        }
    } finally { $zip.Dispose(); $stream.Dispose() }
    & "$PSScriptRoot/test-package.ps1" -ArchivePath $archive
    & (Join-Path $root 'tests/Install.Checks.ps1') -PackageDirectory $stage
    $package = [IO.Path]::GetFullPath((Join-Path $root 'dist/package'))
    if (!$package.StartsWith(([IO.Path]::GetFullPath((Join-Path $root 'dist')) + [IO.Path]::DirectorySeparatorChar),[StringComparison]::OrdinalIgnoreCase)) { throw 'Package escaped dist' }
    if (Test-Path -LiteralPath $package) { Remove-Item -LiteralPath $package -Recurse -Force }
    Move-Item -LiteralPath $stage -Destination $package
    Write-Output "Package: $archive"
} finally {
    if ($stage -and (Test-Path -LiteralPath $stage)) {
        $safe = [IO.Path]::GetFullPath((Join-Path $root 'dist')) + [IO.Path]::DirectorySeparatorChar
        if ([IO.Path]::GetFullPath($stage).StartsWith($safe,[StringComparison]::OrdinalIgnoreCase)) { Remove-Item -LiteralPath $stage -Recurse -Force }
    }
    Pop-Location
}
