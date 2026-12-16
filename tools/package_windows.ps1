param()
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$source=Join-Path $root 'release\Windows'
$stage=Join-Path $root ('artifacts\unity\ReleaseCheck-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
$new=Join-Path $stage 'RealmOfInk-Windows-x64.zip'
$dest=Join-Path $root 'release\RealmOfInk-Windows-x64.zip'
$unpacked=Join-Path $stage 'unpacked'
New-Item -ItemType Directory -Path $stage | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[System.IO.Compression.ZipFile]::Open($new,'Create')
try {
    foreach($name in 'D3D12','MonoBleedingEdge','RealmOfInk_Data','RealmOfInk.exe','UnityCrashHandler64.exe','UnityPlayer.dll'){
        $part=Get-Item -LiteralPath (Join-Path $source $name)
        $files=if($part.PSIsContainer){Get-ChildItem -LiteralPath $part.FullName -Recurse -File -Force}else{$part}
        foreach($file in $files){
            $relative=$file.FullName.Substring($source.Length+1).Replace('\','/')
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,$relative)
        }
    }
    [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Join-Path $root 'release\README.md'),'README.md')
} finally {$archive.Dispose()}
[System.IO.Compression.ZipFile]::ExtractToDirectory($new,$unpacked)
foreach($file in (Get-ChildItem -LiteralPath $unpacked -Recurse -File -Force)){
    $relative=$file.FullName.Substring($unpacked.Length+1)
    $original=if($relative -eq 'README.md'){Join-Path $root 'release\README.md'}else{Join-Path $source $relative}
    if((Get-FileHash -LiteralPath $original).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash){throw "Unpacked file mismatch: $relative"}
}
$player=Join-Path $unpacked 'RealmOfInk.exe'
& (Join-Path $PSScriptRoot 'smoke_graphics.ps1') -Player $player
& (Join-Path $PSScriptRoot 'smoke_windows.ps1') -Player $player -Frames
Copy-Item -LiteralPath $new -Destination $dest -Force
Get-FileHash -LiteralPath $dest | Format-List
