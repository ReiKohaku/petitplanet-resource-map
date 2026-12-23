# 一键构建 Windows 发布包（星布谷地资源地图·快照版）
# 用法：在项目根目录执行  powershell -ExecutionPolicy Bypass -File build_release.ps1
# 可选：指定 Python 运行时目录  ... -PythonRuntime "C:\Path\To\Python313"
param(
    [string]$PythonRuntime = ""
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root

function Fail([string]$msg) {
    Write-Host ""
    Write-Host "[构建失败] $msg" -ForegroundColor Red
    Write-Host ""
    exit 1
}

Write-Host "== 星布谷地资源地图 · 一键构建 ==" -ForegroundColor Green

# --- 1. dotnet SDK ---
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Fail "未找到 dotnet。请安装 .NET SDK（建议 8.0+，安装时包含桌面开发/.NET Desktop 工作负载）。"
}
$sdks = & dotnet --list-sdks
if (-not $sdks -or $sdks.Count -eq 0) {
    Fail "dotnet 已安装但未检测到任何 SDK（当前可能只有运行时）。请安装 .NET SDK。"
}
Write-Host "[OK] .NET SDK:" -ForegroundColor Cyan
$sdks | ForEach-Object { Write-Host "     $_" }

# --- 2. Python 与依赖 ---
$py = Get-Command python -ErrorAction SilentlyContinue
if (-not $py) { Fail "未找到 python。请安装 Python 3.11+（Windows x64）并加入 PATH。" }
& python -c "import PIL" 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "正在安装构建依赖 Pillow..." -ForegroundColor Yellow
    & python -m pip install pillow
    if ($LASTEXITCODE -ne 0) { Fail "Pillow 安装失败，请手动执行 python -m pip install pillow。" }
}
Write-Host "[OK] Python 与 Pillow 可用" -ForegroundColor Cyan

# --- 3. 发布资产（来自 GitHub Release ZIP）---
foreach ($d in @('runtime', 'icons', 'map-assets')) {
    if (-not (Test-Path -LiteralPath $d)) {
        Fail "缺少资产目录 '$d'。请从 GitHub Release 下载对应版本的 ZIP，解压后把 runtime/、icons/、map-assets/ 放到项目根目录（与 build_release.ps1 同级）。"
    }
}
Write-Host "[OK] 发布资产齐全" -ForegroundColor Cyan

# --- 4. 编译 WPF 启动器 ---
Write-Host "" 
Write-Host "正在编译启动器（net48 WPF）..." -ForegroundColor Yellow
& dotnet build "launcher\ResourceMapLauncher.csproj" -c Release
if ($LASTEXITCODE -ne 0) { Fail "启动器编译失败，请根据上面的错误信息修复源码后重试。" }
$exe = "launcher\bin\Release\net48\ResourceMapLauncher.exe"
if (-not (Test-Path -LiteralPath $exe)) { Fail "编译未生成 $exe。" }
Write-Host "[OK] 启动器已编译" -ForegroundColor Cyan

# --- 5. 打包发布包 ---
Write-Host ""
Write-Host "正在打包发布包..." -ForegroundColor Yellow
if ($PythonRuntime) { $env:PP_BUILD_PYTHON = $PythonRuntime }
& python build_snapshot_release.py
if ($LASTEXITCODE -ne 0) { Fail "打包失败，请根据上面的错误信息修复后重试。" }

Write-Host ""
Write-Host "== 构建完成 ==" -ForegroundColor Green
Write-Host "目录：dist\星布谷地资源地图-快照版\" -ForegroundColor Green
Write-Host "压缩包：dist\星布谷地资源地图-快照版.zip" -ForegroundColor Green
if (Test-Path -LiteralPath "dist\SHA256.txt") {
    Write-Host "校验值：" -ForegroundColor Green
    Get-Content -LiteralPath "dist\SHA256.txt"
}
