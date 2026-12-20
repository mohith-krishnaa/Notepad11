# Generates app.ico (a blue rounded square with a white document glyph) using System.Drawing.
param([string]$OutFile = (Join-Path $PSScriptRoot 'app.ico'))
Add-Type -AssemblyName System.Drawing

function New-IconPng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = [single]($size / 48.0)

    # rounded blue square
    $r = [single](12 * $s)
    $d = $r * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc($size - $d, 0, $d, $d, 270, 90)
    $path.AddArc($size - $d, $size - $d, $d, $d, 0, 90)
    $path.AddArc(0, $size - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $blue = [System.Drawing.Color]::FromArgb(255, 0, 103, 192)
    $brush = New-Object System.Drawing.SolidBrush $blue
    $g.FillPath($brush, $path)
    # subtle top highlight
    $hl = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(28, 255, 255, 255))
    $g.SetClip($path)
    $g.FillEllipse($hl, -10 * $s, -34 * $s, 68 * $s, 52 * $s)
    $g.ResetClip()

    # document outline
    $penW = [single](2.6 * $s)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $penW
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

    function P([single]$x, [single]$y) { return New-Object System.Drawing.PointF ($x * $s), ($y * $s) }
    $pts = @(
        (P 15 11), (P 28 11), (P 35 18), (P 35 37), (P 15 37)
    )
    $g.DrawPolygon($pen, [System.Drawing.PointF[]]$pts)
    $g.DrawLines($pen, [System.Drawing.PointF[]]@((P 28 11), (P 28 18), (P 35 18)))
    $g.DrawLine($pen, (P 19 24), (P 31 24))
    $g.DrawLine($pen, (P 19 30), (P 31 30))

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()
    $ms.Dispose()
    $bmp.Dispose()
    return ,$bytes
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$frames = @()
foreach ($sz in $sizes) { $frames += ,(New-IconPng $sz) }

$fs = [System.IO.File]::Create($OutFile)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0)            # reserved
$bw.Write([uint16]1)            # type: icon
$bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $bw.Write([byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([byte]($(if ($sz -ge 256) { 0 } else { $sz })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$frames[$i].Length)
    $bw.Write([uint32]$offset)
    $offset += $frames[$i].Length
}
foreach ($f in $frames) { $bw.Write($f) }
$bw.Flush(); $bw.Close(); $fs.Close()
Write-Output "Wrote $OutFile ($((Get-Item $OutFile).Length) bytes)"
