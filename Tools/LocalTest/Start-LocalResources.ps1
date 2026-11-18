#requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
try {
    # 从脚本位置定位工程，避免双击启动时依赖当前工作目录。
    $projectRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
    $resourceRoot = Join-Path $projectRoot 'ServerData\StandaloneWindows64'
    $hashPath = Join-Path $resourceRoot 'Assets\catalog_0.1.hash'
    if (-not (Test-Path -LiteralPath $hashPath -PathType Leaf)) {
        throw 'No catalog_0.1.hash found. Build Project > Build > NewClient first.'
    }

    # 优先使用已有运行时，其次寻找系统 Python；这里只负责静态资源服务。
    $pythonPath = Join-Path $env:USERPROFILE '.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe'
    $pythonArguments = @()
    if (-not (Test-Path -LiteralPath $pythonPath -PathType Leaf)) {
        $pythonCommand = Get-Command py.exe -ErrorAction SilentlyContinue
        if ($null -ne $pythonCommand) {
            $pythonPath = $pythonCommand.Source
            $pythonArguments = @('-3')
        }
        else {
            $pythonCommand = Get-Command python.exe -ErrorAction SilentlyContinue
            if ($null -eq $pythonCommand) { throw 'Python 3 is required to serve local resources.' }
            $pythonPath = $pythonCommand.Source
        }
    }

    Write-Host 'MMORPG local resource server' -ForegroundColor Cyan
    Write-Host ('Root: {0}' -f $resourceRoot)
    Write-Host 'URL:  http://127.0.0.1:8000/Assets/catalog_0.1.hash'
    Write-Host 'Keep this window open while testing. Press Ctrl+C to stop.'
    Write-Host ''
    # 仅绑定本机回环地址；云端资源服务需要另外部署。
    & $pythonPath @pythonArguments -m http.server 8000 --bind 127.0.0.1 --directory $resourceRoot
    exit $LASTEXITCODE
}
catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
