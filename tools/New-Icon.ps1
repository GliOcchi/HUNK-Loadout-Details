# Original geometric icon. Windows-only authoring helper; builds use the supplied PNG.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$bmp = New-Object Drawing.Bitmap 256,256
$g = [Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([Drawing.ColorTranslator]::FromHtml('#101A23'))
$border = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#8BD5CA')), 4
$g.DrawRectangle($border,12,12,231,231)
$accent = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#8BD5CA'))
$white = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#F3F1DF'))
$muted = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#324651'))
$font = New-Object Drawing.Font 'Arial',42,([Drawing.FontStyle]::Bold),([Drawing.GraphicsUnit]::Pixel)
$small = New-Object Drawing.Font 'Arial',18,([Drawing.FontStyle]::Bold),([Drawing.GraphicsUnit]::Pixel)
$g.DrawString('HUNK',$font,$white,30,28)
$g.DrawString('LOADOUT DETAILS',$small,$accent,30,87)
foreach ($row in 0..2) {
    $y = 134 + $row * 28
    $g.FillRectangle($muted,31,$y,192,13)
    $g.FillRectangle($accent,31,$y,(170 - $row * 37),13)
}
$g.DrawString('%  /s  +', $small, $white, 78, 217)
$bmp.Save((Join-Path $PSScriptRoot '../icon.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose(); $border.Dispose(); $accent.Dispose(); $white.Dispose(); $muted.Dispose(); $font.Dispose(); $small.Dispose()
