# Генерирует src/PasswordGen/app.ico из того же рисунка, что и IconFactory.cs:
# тёмный скруглённый квадрат, мятное кольцо, белый стержень «ключа».
# Запуск: pwsh -File tools\make-icon.ps1
#requires -Version 7.0
Add-Type -AssemblyName System.Drawing

function New-IconPngBytes {
    param([int]$S)
    $k = $S / 32.0
    $bmp = [System.Drawing.Bitmap]::new($S, $S)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.Clear([System.Drawing.Color]::Transparent)

        $bg = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 0x16, 0x16, 0x20))
        $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
        $r = 31.0 * $k; $d = 16.0 * $k
        $path.AddArc(0, 0, $d, $d, 180, 90)
        $path.AddArc($r - $d, 0, $d, $d, 270, 90)
        $path.AddArc($r, $r - $d, $d, $d, 0, 90)
        $path.AddArc(0, $r, $d, $d, 90, 90)
        $path.CloseFigure()
        $g.FillPath($bg, $path)
        $path.Dispose(); $bg.Dispose()

        $accent = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255, 0x53, 0xD8, 0xA9), [single](3.0 * $k))
        $accent.StartCap = $accent.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawEllipse($accent, [single](6 * $k), [single](6 * $k), [single](10 * $k), [single](10 * $k))
        $accent.Dispose()

        $shaft = [System.Drawing.Pen]::new([System.Drawing.Color]::White, [single](3.0 * $k))
        $shaft.StartCap = $shaft.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawLine($shaft, [single](15 * $k), [single](15 * $k), [single](26 * $k), [single](26 * $k))
        $g.DrawLine($shaft, [single](20 * $k), [single](20 * $k), [single](24 * $k), [single](16 * $k))
        $g.DrawLine($shaft, [single](16.5 * $k), [single](16.5 * $k), [single](19.5 * $k), [single](13.5 * $k))
        $shaft.Dispose()
    } finally {
        $g.Dispose()
    }
    $ms = [System.IO.MemoryStream]::new()
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return ,$ms.ToArray()
}

$sizes = 16, 24, 32, 48, 256
$pngs = foreach ($s in $sizes) { , (New-IconPngBytes -S $s) }

$out = Join-Path $PSScriptRoot '..\src\PasswordGen\app.ico'
$fs = [System.IO.File]::Create($out)
$bw = [System.IO.BinaryWriter]::new($fs)
try {
    $bw.Write([uint16]0)                 # reserved
    $bw.Write([uint16]1)                 # type: icon
    $bw.Write([uint16]$sizes.Count)      # count
    $offset = 6 + 16 * $sizes.Count
    foreach ($i in 0..($sizes.Count - 1)) {
        $s = $sizes[$i]
        $bw.Write([byte]($s % 256))      # 256 записывается как 0
        $bw.Write([byte]($s % 256))
        $bw.Write([byte]0)               # цвета палитры
        $bw.Write([byte]0)               # reserved
        $bw.Write([uint16]1)             # planes
        $bw.Write([uint16]32)            # бит на пиксель
        $bw.Write([uint32]$pngs[$i].Length)
        $bw.Write([uint32]$offset)
        $offset += $pngs[$i].Length
    }
    foreach ($p in $pngs) { $bw.Write($p) }
} finally {
    $bw.Dispose(); $fs.Dispose()
}
"app.ico: $((Get-Item $out).Length) байт, размеры: $($sizes -join ', ')"
