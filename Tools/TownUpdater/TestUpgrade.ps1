# Run in Windows PowerShell 5.1 to load the actual .NET Framework updater.
param(
    [Parameter(Mandatory=$true)][string]$Updater,
    [Parameter(Mandatory=$true)][string]$OldZip,
    [Parameter(Mandatory=$true)][string]$NewZip,
    [switch]$Offline
)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$OldZip=(Resolve-Path -LiteralPath $OldZip).Path
$NewZip=(Resolve-Path -LiteralPath $NewZip).Path
$Updater=(Resolve-Path -LiteralPath $Updater).Path
if ((Get-FileHash -LiteralPath $OldZip).Hash -ne 'DCCD9C54B4DBF25905F307920734D0460C6EB3EDB11E98D1618790DE96A0CB2D') {throw 'Not the v1.9.0 release'}
$test=Join-Path $env:TEMP ('TownUpgrade-'+[Guid]::NewGuid().ToString('N'))
$game=Join-Path $test 'Daidaimengmeng_Win64'
Write-Output "Test directory: $test"
[IO.Compression.ZipFile]::ExtractToDirectory($OldZip,$test)
Copy-Item -LiteralPath $Updater -Destination (Join-Path $game 'TownUpdater.exe')
$updaterType=[Reflection.Assembly]::LoadFrom((Join-Path $game 'TownUpdater.exe')).GetType('TownUpdater.TownUpdate',$true)
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$install=$updaterType.GetMethod('Install',$flags)
$installed=$updaterType.GetMethod('Installed',$flags)
if ($installed.Invoke($null,@([string]$game)) -ne 'v1.9.0') { throw 'Expected v1.9.0' }
$local=$null
if ($Offline) {
    $release=[Activator]::CreateInstance($updaterType.GetNestedType('Release','NonPublic'))
    $asset=[Activator]::CreateInstance($updaterType.GetNestedType('Asset','NonPublic'))
    $release.tag_name='v2.0.0'
    $asset.name=[IO.Path]::GetFileName($NewZip)
    $asset.size=(Get-Item -LiteralPath $NewZip).Length
    $asset.digest='sha256:'+(Get-FileHash -LiteralPath $NewZip).Hash.ToLowerInvariant()
    $asset.browser_download_url='https://github.com/Asuka-WILLE/Gift_for_Bei/releases/download/v2.0.0/'+$asset.name
    $release.assets=@($asset)
    $local=$NewZip
} else {
    $release=$updaterType.GetMethod('Latest',$flags).Invoke($null,$null)
}
if ($release.tag_name -ne 'v2.0.0') {throw "Expected v2.0.0, got $($release.tag_name)"}
$report=[Action[string]]{param($message) [Console]::WriteLine($message)}
$backup=$install.Invoke($null,@([string]$game,$release.PSObject.BaseObject,$report,$local))
if ($installed.Invoke($null,@([string]$game)) -ne 'v2.0.0') {throw 'Missing installed version'}
function Compare-PlayerFiles([string]$archivePath,[string]$installedPath) {
    $zip=[IO.Compression.ZipFile]::OpenRead($archivePath)
    $sha=[Security.Cryptography.SHA256]::Create()
    $count=0
    try {
        foreach ($entry in $zip.Entries) {
            if (!$entry.Name) {continue}
            $relative=$entry.FullName.Substring('Daidaimengmeng_Win64/'.Length)
            if ($relative -eq '小团镇更新器.exe') {
                if ($installedPath -eq $backup) {continue} # updater is not managed
                $relative='TownUpdater.exe'
            }
            $dest=Join-Path $installedPath $relative
            $stream=$entry.Open()
            try {$expected=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}
            finally {$stream.Dispose()}
            if ((Get-FileHash -LiteralPath $dest).Hash -ne $expected) {throw "Mismatch: $relative"}
            $count++
        }
        Write-Output "Verified $count files in $installedPath"
    } finally {$sha.Dispose();$zip.Dispose()}
}
foreach ($old in 'TuanjiePlayer.dll','TuanjieCrashHandler64.exe') {
    if (Test-Path -LiteralPath (Join-Path $game $old)) {throw "Leftover runtime: $old"}
}
Compare-PlayerFiles $OldZip $backup
Compare-PlayerFiles $NewZip $game
$null=$install.Invoke($null,@([string]$game,$release.PSObject.BaseObject,$report,'invalid.zip'))
if (@(Get-ChildItem -Directory -LiteralPath (Split-Path $backup)).Count -ne 1) {throw 'Repeated update'}
Write-Output 'PASS v1.9.0 to v2.0.0, backup and repeat check'
