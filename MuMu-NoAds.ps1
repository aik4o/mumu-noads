[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [ValidateSet('apply', 'status', 'restore', 'desktop', 'help')]
    [string]$Action = 'apply',
    [ValidateRange(0, 2147483647)]
    [Nullable[int]]$VmIndex,
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$')]
    [string]$LauncherPackage,
    [string]$InstallDir
)

$ErrorActionPreference = 'Stop'
if ($env:MUMU_NOADS_UTF8 -eq '1') { [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false) }

function Get-PlainEntry($Path, [bool]$Directory) {
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue
    if ($null -ne $item -and ($item.PSIsContainer -ne $Directory -or
        ($item.Attributes -band [IO.FileAttributes]::ReparsePoint))) {
        throw "路径类型不符合预期，已跳过修改。$Path"
    }
    $item
}

function Get-StartupIndex($Item) {
    $config = Get-Content -LiteralPath $Item.FullName -Encoding UTF8 -Raw | ConvertFrom-Json
    if ($config.info -isnot [array]) {
        throw "开屏广告索引格式未知。$($Item.FullName)"
    }
    $config
}

function Rename-Entry($Path, $Destination) {
    Rename-Item -LiteralPath $Path -NewName ([IO.Path]::GetFileName($Destination))
}

function Update-Cache($Path, [bool]$Directory) {
    $backupPath = "$Path.mumu-noads.bak"
    $item = Get-PlainEntry $Path $Directory
    $backup = Get-PlainEntry $backupPath $Directory
    $name = [IO.Path]::GetFileName($Path)
    $config = $null
    if (!$Directory -and $Action -ne 'restore') {
        if ($item) { $config = Get-StartupIndex $item }
        elseif ($backup -and $Action -eq 'apply') { $config = Get-StartupIndex $backup }
    }
    $protected = $item -and $config -and $config.info.Count -eq 0 -and $item.IsReadOnly

    if ($Action -eq 'status') {
        $state = if (!$item) { '当前不存在' }
                 elseif ($protected) { '广告列表为空且索引为只读' }
                 else { '存在' }
        if ($backup) { $state += '，有可恢复的原始备份' }
        Write-Host "$name　$state"
        return
    }

    if ($Action -eq 'restore' -and !$backup) { return }
    if (!$item -and !$backup) { return }
    if ($Action -eq 'apply' -and $Directory -and (!$item -or
        !(Get-ChildItem -LiteralPath $Path -Force | Select-Object -First 1))) { return }
    if ($Action -eq 'apply' -and $protected) {
        Write-Host "$name　广告列表已经为空且索引为只读"
        return
    }

    $savedPath = $backupPath
    if ($backup) { $savedPath = "$Path.mumu-noads.saved-$([guid]::NewGuid().ToString('N'))" }
    $tempPath = $null
    $moved = $false
    try {
        if ($Action -eq 'apply' -and !$Directory) {
            $tempPath = Join-Path (Split-Path -LiteralPath $Path) ([IO.Path]::GetRandomFileName())
            $config.info = @()
            [IO.File]::WriteAllText($tempPath, ($config | ConvertTo-Json -Compress -Depth 100))
            [IO.File]::SetAttributes($tempPath, [IO.FileAttributes]::ReadOnly)
        }
        if ($item) {
            Rename-Entry $Path $savedPath
            $moved = $true
        }
        if ($Action -eq 'restore') {
            Rename-Entry $backupPath $Path
            Write-Host "$name　已恢复原始备份"
        } elseif ($tempPath) {
            Rename-Entry $tempPath $Path
            Write-Host "$name　已清空开屏广告列表并设为只读"
        } else {
            Write-Host "$name　已移走现有缓存，联网后可能重新生成"
        }
        if ($moved) { Write-Host "原文件保存于 $savedPath" }
    } catch {
        if ($moved -and !(Test-Path -LiteralPath $Path)) { Rename-Entry $savedPath $Path }
        throw
    } finally {
        if ($tempPath -and (Test-Path -LiteralPath $tempPath)) { Remove-Item -LiteralPath $tempPath -Force }
    }
}

function Get-MuMuCli {
    if ($InstallDir) {
        $locations = @($InstallDir)
    } else {
        $uninstall = @('HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*',
            'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*',
            'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*')
        $locations = @(Get-ItemProperty -Path $uninstall -ErrorAction SilentlyContinue |
            Where-Object { $_.DisplayName -match 'MuMu' -and $_.InstallLocation } |
            ForEach-Object { $_.InstallLocation.Trim('"') } | Sort-Object -Unique)
    }
    $candidates = @(foreach ($location in $locations) {
        $candidate = Join-Path $location 'nx_main\mumu-cli.exe'
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { $candidate }
    })
    if ($candidates.Count -ne 1) { throw '无法唯一定位 MuMu 命令行工具。请用 -InstallDir 指定 MuMu 安装目录。' }
    $candidates[0]
}

function Invoke-MuMuCli([string]$CliPath, [string[]]$CliArguments) {
    $ErrorActionPreference = 'Continue'
    $result = & $CliPath @CliArguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "MuMu 命令执行失败。$($result -join ' ')" }
    $result -join "`n"
}

function Set-MuMuDesktop {
    if ($null -eq $VmIndex) {
        throw '请用 -VmIndex 指定已启动的实例编号，可在 MuMu 多开器中查看。'
    }
    $cli = Get-MuMuCli
    $vm = Invoke-MuMuCli $cli @('info', '-v', "$VmIndex") | ConvertFrom-Json
    if ("$($vm.index)" -ne "$VmIndex" -or !$vm.is_android_started) {
        throw "实例 $VmIndex 尚未启动完成，请在 MuMu 中打开对应实例。"
    }
    $adb = @('adb', '-v', "$VmIndex", '-c')
    $homeIntent = '-a android.intent.action.MAIN -c android.intent.category.HOME'
    $resolve = "shell cmd package resolve-activity --brief --user 0 $homeIntent"
    $current = Invoke-MuMuCli $cli ($adb + $resolve)
    if ($current -match '(?m)^([\w.]+)/[\w.$]+\s*$') { Write-Host "当前桌面包名 $($Matches[1])" }

    if (!$LauncherPackage) {
        $opened = Invoke-MuMuCli $cli ($adb + 'shell am start --user 0 -W -a android.settings.HOME_SETTINGS')
        if ($opened -notmatch '(?m)^Status: ok\s*$') { throw "无法打开安卓桌面设置。$opened" }
        Write-Host '已打开默认桌面设置。请选择安装好的第三方桌面，恢复时在同一页面选回原桌面。'
        return
    }
    $choices = Invoke-MuMuCli $cli ($adb + "shell cmd package query-activities --brief --user 0 $homeIntent")
    $packagePattern = '(?m)^\s*' + [regex]::Escape($LauncherPackage) + '/[\w.$]+\s*$'
    if ($choices -notmatch $packagePattern) { throw "实例 $VmIndex 中没有可用的桌面应用 $LauncherPackage。" }
    $changed = Invoke-MuMuCli $cli ($adb + "shell cmd package set-home-activity --user 0 $LauncherPackage")
    if ($changed -notmatch '(?m)^Success\s*$' -or (Invoke-MuMuCli $cli ($adb + $resolve)) -notmatch $packagePattern) {
        throw "无法确认默认桌面已切换。$changed"
    }
    Write-Host "实例 $VmIndex 的默认桌面已设为 $LauncherPackage，按 Home 键查看。"
}

$mutex = $null
$locked = $false
try {
    if ($Action -eq 'help') {
        $entryPoint = if ($env:MUMU_NOADS_ENTRY_POINT -eq 'exe') { 'MuMu-NoAds.exe' } else { 'MuMu-NoAds.cmd' }
        Write-Host @"
$entryPoint apply                  退出 MuMu 后处理 Windows 广告缓存
$entryPoint status                 查看广告缓存和备份状态
$entryPoint restore                退出 MuMu 后恢复本工具创建的原始备份
$entryPoint desktop -VmIndex 0     打开指定实例的安卓默认桌面设置
可选 -LauncherPackage 指定已安装的第三方桌面包名，-InstallDir 指定 MuMu 安装目录。
"@
        exit 0
    }
    if ($Action -eq 'desktop') { Set-MuMuDesktop; exit 0 }

    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $mutex = New-Object Threading.Mutex($false, "Global\MuMuNoAds-$sid")
    try { $locked = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked = $true }
    if (!$locked) { throw '另一个去广告脚本正在运行，请等它结束。' }
    $mumuRunning = [bool](Get-Process -Name MuMuNxMain, MuMuNxLauncher, MuMuNxService, MuMuNxDevice, MuMuPlayer, MuMuManager -ErrorAction SilentlyContinue)
    if ($Action -eq 'status') {
        if ($mumuRunning) { Write-Host 'MuMu 正在运行。请完全退出后再清理广告或恢复备份。' }
        else { Write-Host '未发现运行中的 MuMu 进程。' }
    } elseif ($mumuRunning) {
        throw '请先退出 MuMu 主窗口、多开器、托盘和所有模拟器实例，再运行此命令。'
    }

    $netease = Join-Path $env:APPDATA 'Netease'
    $found = $false
    if (Get-PlainEntry $netease $true) {
        foreach ($edition in @('MuMuPlayer', 'MuMuPlayerGlobal', 'MuMuPlayer-12.0')) {
            $appPath = Join-Path $netease $edition
            if (!(Get-PlainEntry $appPath $true)) { continue }
            $dataPath = Join-Path $appPath 'data'
            if (!(Get-PlainEntry $dataPath $true)) { continue }
            $found = $true
            Write-Host "`n$dataPath"
            $startupPath = Join-Path $dataPath 'startupImage'
            if (Get-PlainEntry $startupPath $true) {
                Update-Cache (Join-Path $startupPath 'imageManager.json') $false
            } else { Write-Host '未找到开屏广告缓存目录' }
            foreach ($name in @('ProgramAds', 'msgCenter')) { Update-Cache (Join-Path $dataPath $name) $true }
        }
    }
    if (!$found) { throw '未找到 MuMu 的用户数据目录。请从当前 Windows 账户至少启动一次 MuMu。' }
    if ($Action -eq 'restore') { Write-Host '恢复检查完成，仅恢复由本工具创建的原始备份。' }
    if ($Action -eq 'apply') { Write-Host '处理完成。重新启动 MuMu 查看效果，缺少的缓存会跳过。' }
    exit 0
} catch {
    [Console]::Error.WriteLine($_.Exception.Message)
    exit 1
} finally {
    if ($locked) { $mutex.ReleaseMutex() }
    if ($mutex) { $mutex.Dispose() }
}
