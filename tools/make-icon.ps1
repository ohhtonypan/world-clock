# 生成 assets/clock.ico（一个深色圆角底 + 白色表盘指针的 64x64 图标）
# 仅在需要重新设计图标时运行，仓库中已提交生成好的 .ico
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Split-Path -Parent $root
$ico  = Join-Path $repo 'assets\clock.ico'

$bmp = New-Object System.Drawing.Bitmap 64, 64
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$path.AddArc(2, 2, 24, 24, 180, 90)
$path.AddArc(38, 2, 24, 24, 270, 90)
$path.AddArc(38, 38, 24, 24, 0, 90)
$path.AddArc(2, 38, 24, 24, 90, 90)
$path.CloseFigure()

$bg = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 19, 21, 27))
$g.FillPath($bg, $path)

$penW = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 240, 240, 245)), 3.5
$penW.StartCap = 'Round'
$penW.EndCap = 'Round'
$g.DrawEllipse($penW, 14, 14, 36, 36)
$g.DrawLine($penW, 32, 32, 32, 20)
$g.DrawLine($penW, 32, 32, 41, 36)

# 顶部墨西哥国旗色小条
$penF = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 206, 17, 38)), 3
$g.DrawLine($penF, 20, 10, 44, 10)

$icon = [System.Drawing.Icon]::FromHandle($bmp.GetHicon())
$fs = [System.IO.File]::Create($ico)
$icon.Save($fs)
$fs.Close()

$g.Dispose()
$bmp.Dispose()
Write-Host "已生成: $ico" -ForegroundColor Green
