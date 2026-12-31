param([switch]$Test)
$ErrorActionPreference='Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$out = Join-Path $root 'Builds\TownUpdater'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$common = @('/nologo','/optimize+','/codepage:65001','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Web.Extensions.dll',"$PSScriptRoot\Update.cs","$PSScriptRoot\Source.cs")
& $csc /target:winexe "/out:$out\小团镇更新器.exe" @common "$PSScriptRoot\Window.cs"
if ($LASTEXITCODE) { throw 'Updater compilation failed' }
if ($Test) {
    & $csc /target:exe "/out:$out\Verify.exe" @common "$PSScriptRoot\Verify.cs"
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & "$out\Verify.exe" (Join-Path $root 'Builds\DaidaimengmengTuanTuanTown-v1.8.0-Win64.zip')
    if ($LASTEXITCODE) { throw 'Updater tests failed' }
}
