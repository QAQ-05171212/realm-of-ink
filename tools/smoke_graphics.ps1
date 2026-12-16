param([string]$Player=(Join-Path $PSScriptRoot '..\release\Windows\RealmOfInk.exe'))
$ErrorActionPreference='Stop'
$binary=(Resolve-Path -LiteralPath $Player).Path
$folder=Join-Path (Split-Path -Parent $PSScriptRoot) ('artifacts\unity\Graphics-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $folder | Out-Null
$log=Join-Path $folder 'Player.log'
$flags=@('-graphicsSmoke','-screen-fullscreen','0','-screen-width','1440','-screen-height','900','-logFile',('"'+$log+'"'))
$proc=Start-Process -FilePath $binary -WorkingDirectory (Split-Path -Parent $binary) -ArgumentList $flags -WindowStyle Hidden -PassThru
if(!$proc.WaitForExit(90000)){
    $proc.Kill()
    throw "Graphics timeout. See $log"
}
$lines=Get-Content -LiteralPath $log -Encoding UTF8
$lines | Select-String '^Graphics |Renderer:|Exception:|Shader error'
if($lines -match 'Exception:|Shader error'){throw "Graphics regression failed. See $log"}
$mix=$lines | Select-String 'Graphics sketch triangles=90 detached=6 audioPeak=([0-9.,]+)'
if(!$mix -or [double]::Parse($mix.Matches[0].Groups[1].Value.Replace(',','.'),[Globalization.CultureInfo]::InvariantCulture) -le 0.001){throw "No mixed audio. See $log"}
if($proc.ExitCode -ne 0 -or !($lines -match '^Graphics smoke PASS') -or ($lines -match 'Exception:|Shader error|is not supported on this GPU')){throw "Graphics regression failed. See $log"}
foreach($line in $lines){
    if($line -match '^Graphics frame (.+\.png)$'){
        $frame=Get-Item -LiteralPath $Matches[1]
        if($frame.LastWriteTime -lt (Get-Item -LiteralPath $log).CreationTime.AddSeconds(-1)){throw 'Stale capture'}
        Copy-Item -LiteralPath $frame.FullName -Destination $folder
    }
}
Add-Type -AssemblyName System.Drawing
foreach($stage in 'RainOn','RainOff','Freehand','Impact','SpaceLab','LightingShadowLab'){
    $bitmap=[System.Drawing.Bitmap]::new((Join-Path $folder ($stage+'.png')))
    try {
        $colors=@{}
        for($x=8;$x -lt $bitmap.Width;$x+=31){
            for($y=8;$y -lt $bitmap.Height;$y+=31){$colors[$bitmap.GetPixel($x,$y).ToArgb()]=$true}
        }
        if($colors.Count -lt 16){throw "Empty frame $stage"}
    } finally {$bitmap.Dispose()}
}
Write-Output "Verified graphics in $folder"
