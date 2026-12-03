# Gera app.ico (16-256 px) desenhando o ícone num grid de 256. Rode: powershell -File scripts\make_icon.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\app.ico'

function RR([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); $p
}
function C([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
function Fill($g, $path, $brush) { $g.FillPath($brush, $path) }

function Draw([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform($s / 256.0, $s / 256.0)

    # Monitor de trás (o do RPG, virado para os jogadores)
    Fill $g (RR 92 20 152 108 16) (New-Object System.Drawing.SolidBrush (C '#8A94A6'))
    Fill $g (RR 102 30 132 82 8) (New-Object System.Drawing.SolidBrush (C '#2B4A73'))
    Fill $g (RR 156 128 24 18 2) (New-Object System.Drawing.SolidBrush (C '#8A94A6'))

    # Monitor da frente (o seu), com gradiente azul do Windows 11
    Fill $g (RR 10 84 180 126 18) (New-Object System.Drawing.SolidBrush (C '#E8EBF0'))
    $scr = RR 21 95 158 92 9
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.PointF 21, 95), (New-Object System.Drawing.PointF 179, 187), (C '#0067C0'), (C '#4CC2FF')
    Fill $g $scr $grad
    # a "janela espelhada" dentro da tela
    Fill $g (RR 46 112 92 56 6) (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(200, 255, 255, 255)))
    Fill $g (RR 46 112 92 14 6) (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 255, 255)))
    Fill $g (RR 86 210 28 16 2) (New-Object System.Drawing.SolidBrush (C '#E8EBF0'))
    Fill $g (RR 56 224 88 14 7) (New-Object System.Drawing.SolidBrush (C '#E8EBF0'))

    # Cursor
    $pts = @(@(0,0),@(0,62),@(16,48),@(27,72),@(39,67),@(28,43),@(48,43)) | ForEach-Object { New-Object System.Drawing.PointF ($_[0] * 1.15 + 172), ($_[1] * 1.15 + 150) }
    $pen = New-Object System.Drawing.Pen (C '#1B1F27'), 9
    $pen.LineJoin = 'Round'
    $g.DrawPolygon($pen, $pts)
    $g.FillPolygon([System.Drawing.Brushes]::White, $pts)
    $g.Dispose(); $bmp
}

$sizes = 16, 24, 32, 48, 64, 256
$pngs = foreach ($s in $sizes) { $b = Draw $s; $ms = New-Object IO.MemoryStream; $b.Save($ms, 'Png'); $b.Dispose(); , $ms.ToArray() }

$fs = [IO.File]::Create($out); $w = New-Object IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $d = $sizes[$i] % 256
    $w.Write([byte]$d); $w.Write([byte]$d); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
"ok: $out"
