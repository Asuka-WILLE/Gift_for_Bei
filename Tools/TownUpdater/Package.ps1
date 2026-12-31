param([string]$Version='v1.9.0+local')
$ErrorActionPreference='Stop'
if ($Version -notmatch '^v\d+\.\d+\.\d+(\+local)?$') { throw 'Expected vX.Y.Z or vX.Y.Z+local' }
& "$PSScriptRoot\Build.ps1"
$builds=(Resolve-Path "$PSScriptRoot\..\..\Builds").Path
$game=(Resolve-Path "$builds\TownUpdate_Win64").Path
$parts=@('呆呆萌萌团团镇.exe','呆呆萌萌团团镇_Data','MonoBleedingEdge','TuanjieCrashHandler64.exe','TuanjiePlayer.dll')
foreach ($part in $parts) { if (!(Test-Path -LiteralPath (Join-Path $game $part))) {throw "Missing $part"} }
Copy-Item -LiteralPath "$builds\TownUpdater\小团镇更新器.exe" -Destination $game -Force
Set-Content -LiteralPath "$game\town-version.txt" -Value $Version -Encoding ASCII -NoNewline
$parts+=@('小团镇更新器.exe','town-version.txt')
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipName=if ($Version.EndsWith('+local')) { '小团镇-天气与装饰修复版-Win64.zip' } else { "DaidaimengmengTuanTuanTown-$Version-Win64.zip" }
$target=Join-Path $builds $zipName
$temp=Join-Path $builds ("town-"+[guid]::NewGuid().ToString('N')+".zip")
$archive=[IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($part in $parts) {
        $item=Get-Item -LiteralPath (Join-Path $game $part)
        $files=if ($item.PSIsContainer) { Get-ChildItem -LiteralPath $item.FullName -Recurse -File } else { $item }
        foreach ($file in $files) {
            $entry='Daidaimengmeng_Win64/'+$file.FullName.Substring($game.Length+1).Replace('\','/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,$entry,[IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
} finally { $archive.Dispose() }
Move-Item -LiteralPath $temp -Destination $target -Force
Get-FileHash -LiteralPath $target
