param([string]$Compiler)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'artifacts\standalone'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if ($dotnet -and (dotnet --list-sdks)) {
    dotnet run --project (Join-Path $PSScriptRoot 'SpaceTests\SpaceTests.csproj') --configuration Release -- (Join-Path $output 'results.xml')
    exit $LASTEXITCODE
}
if (-not $Compiler) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $vswhere) {
        $install = & $vswhere -latest -property installationPath
        $Compiler = Join-Path $install 'MSBuild\Current\Bin\Roslyn\csc.exe'
    }
}
if (-not $Compiler -or -not (Test-Path -LiteralPath $Compiler)) { throw 'Install .NET 8 SDK or provide a Roslyn C# compiler.' }
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'code\Assets\RealmOfInk\Spatial\Math') -Filter '*.cs' | ForEach-Object FullName)
$sources += Join-Path $root 'code\Assets\RealmOfInk\Tests\EditMode\SpaceCases.cs'
$sources += Join-Path $root 'code\Assets\RealmOfInk\Tests\EditMode\CourtyardCases.cs'
$sources += Join-Path $PSScriptRoot 'SpaceTests\Program.cs'
$executable = Join-Path $output 'SpaceTests.exe'
& $Compiler /nologo /warnaserror+ /optimize+ /langversion:9 /target:exe ("/out:"+$executable) ("/reference:"+(Join-Path $framework 'System.Numerics.dll')) @sources
if ($LASTEXITCODE -ne 0) { throw 'Standalone C# compilation failed.' }
& $executable (Join-Path $output 'results.xml')
exit $LASTEXITCODE
