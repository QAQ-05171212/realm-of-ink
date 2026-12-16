param(
    [string]$Player = (Join-Path $PSScriptRoot '..\release\Windows\RealmOfInk.exe'),
    [switch]$Frames
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $root 'artifacts\unity'
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
$binary = (Resolve-Path -LiteralPath $Player).Path
$directory = Split-Path -Parent $binary
foreach ($name in 'UnityPlayer.dll','RealmOfInk_Data\globalgamemanagers') {
    if (-not (Test-Path -LiteralPath (Join-Path $directory $name))) { throw "Missing $name" }
}
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$log = Join-Path $artifacts "Journey-$stamp.log"
$arguments = @('-journeySmoke','-screen-fullscreen','0','-screen-width','1280','-screen-height','800','-logFile',('"' + $log + '"'))
if ($Frames) { $arguments += '-journeyFrames' }
$proc = Start-Process -FilePath $binary -WorkingDirectory $directory -ArgumentList $arguments -WindowStyle Hidden -PassThru
if (-not $proc.WaitForExit(150000)) {
    $proc.Kill()
    throw "Player timeout. See $log"
}
if ($proc.ExitCode -ne 0) { throw "Player exited $($proc.ExitCode). See $log" }
$lines = Get-Content -LiteralPath $log -Encoding UTF8
foreach ($pattern in 'Journey awakening complete','Journey storm pack 5','Journey uplink towers=','Journey exit bridgePeak=','Journey settlement id=kapok-court') {
    if (@($lines | Select-String -SimpleMatch $pattern).Count -ne 2) { throw "Expected two events for $pattern. See $log" }
}
if (-not ($lines | Select-String -SimpleMatch 'Journey smoke PASS: defeat, retry, victory, restart, victory')) { throw "Missing final result. See $log" }
$errors = $lines | Select-String 'Exception:|Shader error|Journey failure|Failed to load player|is not supported on this GPU'
if ($errors) { throw "Runtime errors. See $log" }
if ($Frames) {
    $framesDir = Join-Path $artifacts "Journey-$stamp"
    New-Item -ItemType Directory -Path $framesDir -Force | Out-Null
    Add-Type -AssemblyName System.Drawing
    $count = 0
    $seen = @{}
    foreach ($line in $lines) {
        if ($line -match '^Journey frame requested (.+\.png)$') {
            $file = $Matches[1]
            if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw 'Requested capture missing' }
            if ((Get-Item -LiteralPath $file).LastWriteTime -lt (Get-Item -LiteralPath $log).CreationTime.AddSeconds(-1)) { throw 'Stale capture' }
            $bitmap = [System.Drawing.Bitmap]::new($file)
            try {
                $colors = @{}
                for ($x=8; $x -lt $bitmap.Width; $x+=31) {
                    for ($y=8; $y -lt $bitmap.Height; $y+=31) {
                        $colors[$bitmap.GetPixel($x,$y).ToArgb()] = $true
                    }
                }
                if ($colors.Count -lt 16) { throw "Empty frame $file" }
            } finally { $bitmap.Dispose() }
            $seen[[System.IO.Path]::GetFileNameWithoutExtension($file)] = $true
            Copy-Item -LiteralPath $file -Destination $framesDir
            $count++
        }
    }
    foreach ($stage in '01-Thunder','02-Dragon','03-Bridge','04-Ink','05-Guardian','06-PhaseTwo','07-Cleared','08-Pack','09-Uplink') {
        if (-not ($seen[$stage] -and $seen[$stage+'Eye'])) { throw "Missing paired frames for $stage" }
    }
    Write-Output "Captured $count frames in $framesDir"
}
$lines | Select-String 'Journey awakening complete|Journey uplink|Journey exit|Journey settlement|Journey smoke PASS'
Write-Output "Windows journey smoke test passed. See $log"
