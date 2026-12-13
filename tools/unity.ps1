param(
    [Parameter(Mandatory=$true)][ValidateSet('Prepare','EditMode','PlayMode','Windows','WebGL')][string]$Task,
    [string]$Unity = $env:UNITY_EDITOR
)
$ErrorActionPreference = 'Stop'
if (-not $Unity -or -not (Test-Path -LiteralPath $Unity -PathType Leaf)) { throw 'Set UNITY_EDITOR to the Unity executable or pass -Unity.' }
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'code'
$output = Join-Path $root 'artifacts\unity'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$log = Join-Path $output ($Task+'.log')
$report = Join-Path $output ($Task+'.xml')
foreach ($previousOutput in @($log, $report)) {
    if (Test-Path -LiteralPath $previousOutput -PathType Leaf) {
        Remove-Item -LiteralPath $previousOutput
    }
}
$arguments = @('-batchmode','-projectPath',$project,'-logFile',$log)
switch ($Task) {
    'Prepare' { $arguments += @('-nographics','-quit','-executeMethod','RealmOfInk.Editor.ProjectBootstrap.CreateMissing') }
    'EditMode' { $arguments += @('-nographics','-runTests','-testPlatform','EditMode','-testResults',$report) }
    'PlayMode' { $arguments += @('-runTests','-testPlatform','PlayMode','-testResults',$report) }
    'Windows' { $arguments += @('-quit','-buildTarget','Win64','-executeMethod','RealmOfInk.Editor.ProjectBuild.Windows','-outputPath',(Join-Path $root 'release\Windows\RealmOfInk.exe')) }
    'WebGL' { $arguments += @('-quit','-buildTarget','WebGL','-executeMethod','RealmOfInk.Editor.ProjectBuild.WebGL','-outputPath',(Join-Path $root 'artifacts\WebGL')) }
}
$process = Start-Process -FilePath $Unity -ArgumentList (($arguments | ForEach-Object { '"'+$_+'"' }) -join ' ') -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0) { throw ('Unity '+$Task+' exited '+$process.ExitCode+'. Inspect artifacts/unity/'+$Task+'.log') }
if (-not (Test-Path -LiteralPath $log -PathType Leaf)) { throw 'Unity did not write the expected log.' }
if ($Task -eq 'EditMode' -or $Task -eq 'PlayMode') {
    if (-not (Test-Path -LiteralPath $report)) { throw 'Unity test report was not produced.' }
    [xml]$xml = Get-Content -Raw -LiteralPath $report
    $run = $xml.SelectSingleNode('/test-run')
    if (-not $run -or [int]$run.total -le 0 -or [int]$run.failed -gt 0 -or $run.result -ne 'Passed') { throw 'Unity test report did not pass.' }
}
if ($Task -eq 'Prepare' -and -not (Select-String -LiteralPath $log -SimpleMatch 'Realm of Ink: project assets ready.' -Quiet)) {
    throw 'Unity did not report that the project assets are ready.'
}
if (($Task -eq 'Windows' -or $Task -eq 'WebGL') -and -not (Select-String -LiteralPath $log -SimpleMatch 'Build result=Succeeded' -Quiet)) {
    throw 'Unity did not report a successful build.'
}
Write-Output ('Unity '+$Task+' completed. Evidence: artifacts/unity/'+$Task+'.log')
