$ErrorActionPreference = 'Stop'

$compiler = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'Run this build script with Windows PowerShell (powershell.exe).'
}

$outputDir = Join-Path $PSScriptRoot 'dist'
[void][IO.Directory]::CreateDirectory($outputDir)
$output = Join-Path $outputDir 'MuMu-NoAds.exe'
$windowOutput = Join-Path $outputDir 'MuMu-NoAds-GUI.exe'
$script = Join-Path $PSScriptRoot 'MuMu-NoAds.ps1'
$launcher = Join-Path $PSScriptRoot 'MuMu-NoAds.cs'
$windowSource = Join-Path $PSScriptRoot 'MuMu-NoAds-GUI.cs'
$common = @('/nologo', '/platform:anycpu', '/optimize+', '/codepage:65001', "/resource:$script,MuMuNoAds.Script")

& $compiler @common /target:exe /main:Program "/out:$output" $launcher
if ($LASTEXITCODE) { throw 'The console EXE build failed.' }

& $compiler @common /target:winexe /main:MuMuWindow /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$windowOutput" $launcher $windowSource
if ($LASTEXITCODE) { throw 'The graphical EXE build failed.' }

$help = & $output help
if ($LASTEXITCODE -or ($help -join "`n") -notmatch 'MuMu-NoAds\.exe status') {
    throw 'The EXE did not run its embedded script.'
}
Write-Output $output
Write-Output $windowOutput
