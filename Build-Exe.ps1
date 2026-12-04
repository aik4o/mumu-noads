$ErrorActionPreference = 'Stop'

$compiler = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'Run this build script with Windows PowerShell (powershell.exe).'
}

$outputDir = Join-Path $PSScriptRoot 'dist'
[void][IO.Directory]::CreateDirectory($outputDir)
$output = Join-Path $outputDir 'MuMu-NoAds.exe'
$script = Join-Path $PSScriptRoot 'MuMu-NoAds.ps1'
$launcher = Join-Path $PSScriptRoot 'MuMu-NoAds.cs'

& $compiler /nologo /target:exe /platform:anycpu /optimize+ /codepage:65001 "/out:$output" "/resource:$script,MuMuNoAds.Script" $launcher
if ($LASTEXITCODE) { throw 'The EXE build failed.' }

$help = & $output help
if ($LASTEXITCODE -or ($help -join "`n") -notmatch 'MuMu-NoAds\.exe status') {
    throw 'The EXE did not run its embedded script.'
}
Write-Output $output
