# 使用 Windows 自带的 .NET Framework 编译器构建 WorldClock.exe
# 无需安装 .NET SDK / Visual Studio
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw '找不到 csc.exe，请确认已安装 .NET Framework 4.x'
}

$sources = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName }
if (-not $sources) { throw 'src 目录下没有找到 .cs 源文件' }

$out = Join-Path $root 'dist\WorldClock.exe'
New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null

& $csc /nologo /target:winexe /optimize+ `
    "/out:$out" `
    "/win32icon:$root\assets\clock.ico" `
    /r:System.Windows.Forms.dll `
    /r:System.Drawing.dll `
    $sources

if ($LASTEXITCODE -ne 0) { throw "编译失败（csc 退出码 $LASTEXITCODE）" }
Write-Host "已生成: $out" -ForegroundColor Green
