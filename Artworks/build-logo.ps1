# Renders every TrapShack Shell logo and icon from the vector shapes below.
# Run from anywhere:  powershell -STA -File Artworks\build-logo.ps1
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase, System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$app = Join-Path $root 'TrapShack.Shell'

function New-Brush([string]$hex) { [Windows.Media.BrushConverter]::new().ConvertFromString($hex) }
function New-Shape([string]$data) { [Windows.Media.Geometry]::Parse($data) }

# The mark: a bladed command prompt with a slash cut, drawn in a 1024 x 1024 box
$upper = New-Shape 'M196,262 L372,262 640,512 632,520 365,592 444,512 Z'
$lower = New-Shape 'M196,762 L330,627 592,556 372,762 Z'
$cursor = New-Shape 'M588,670 L862,670 838,762 564,762 Z'

function New-Layer([scriptblock]$draw) {
    $layer = [Windows.Media.DrawingVisual]::new()
    $dc = $layer.RenderOpen(); & $draw $dc; $dc.Close()
    $layer
}
function New-Gradient([string]$top, [string]$bottom) {
    [Windows.Media.LinearGradientBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($top), [Windows.Media.ColorConverter]::ConvertFromString($bottom), 90)
}

function Get-PngStream($bitmap) {
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new(); $encoder.Save($stream)
    $stream
}

# Every size is drawn directly, so edges stay sharp
function Get-Png([int]$size, [scriptblock]$getLayers) {
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($size, $size, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    foreach ($layer in (& $getLayers)) {
        $layer.Transform = [Windows.Media.ScaleTransform]::new($size / 1024, $size / 1024)
        $bitmap.Render($layer)
    }
    , (Get-PngStream $bitmap).ToArray()
}

function Get-Logo([string]$main, [string]$shade) {
    {
        New-Layer { param($dc)
            $tile = [Windows.Rect]::new(0, 0, 1024, 1024)
            $dc.DrawRoundedRectangle((New-Gradient '#141417' '#060607'), $null, $tile, 200, 200)
            $tile.Inflate(-20, -20)
            $dc.DrawRoundedRectangle($null, [Windows.Media.Pen]::new((New-Gradient $main $shade), 40), $tile, 180, 180)
            $dc.PushTransform([Windows.Media.ScaleTransform]::new(1.14, 1.24, 529, 512))
            $dc.DrawGeometry((New-Brush $main), $null, $upper)
            $dc.DrawGeometry((New-Brush $shade), $null, $lower)
            $dc.DrawGeometry((New-Brush $main), $null, $cursor)
        }
    }.GetNewClosure()
}

function Save-Png([string]$path, [int]$size, [scriptblock]$draw) { [IO.File]::WriteAllBytes($path, (Get-Png $size $draw)) }

function Save-Ico([string]$path, [int[]]$sizes, [scriptblock]$draw) {
    $images = $sizes | ForEach-Object { , (Get-Png $_ $draw) }
    $out = [IO.MemoryStream]::new(); $w = [IO.BinaryWriter]::new($out)
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $edge = [byte]($sizes[$i] % 256)
        $w.Write($edge); $w.Write($edge); $w.Write([byte]0); $w.Write([byte]0)
        $w.Write([uint16]1); $w.Write([uint16]32)
        $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
        $offset += $images[$i].Length
    }
    foreach ($image in $images) { $w.Write([byte[]]$image) }
    [IO.File]::WriteAllBytes($path, $out.ToArray())
}

$logo = Get-Logo '#E50920' '#6E040F'
$dev = Get-Logo '#F5A524' '#764F11'
$paused = Get-Logo '#8A8A98' '#424249'
# Shown for results whose own icon cannot be loaded
$missing = {
    New-Layer { param($dc)
        $dc.DrawRoundedRectangle((New-Brush '#3A3A42'), $null, [Windows.Rect]::new(96, 160, 832, 704), 96, 96)
        $dc.DrawRectangle((New-Brush '#E50920'), $null, [Windows.Rect]::new(192, 384, 288, 384))
        foreach ($y in 384, 512, 640) { $dc.DrawRoundedRectangle((New-Brush '#8A8A98'), $null, [Windows.Rect]::new(560, $y, 272, 56), 28, 28) }
        foreach ($x in 192, 288, 384) { $dc.DrawEllipse((New-Brush '#8A8A98'), $null, [Windows.Point]::new($x + 28, 272), 28, 28) }
    }
}

$iconSizes = 16, 24, 32, 48, 64, 128, 256
foreach ($path in "$PSScriptRoot\app.png", "$app\app.png", "$app\Images\app.png", "$root\Plugins\TrapShack.Shell.Plugin.Sys\Images\app.png") { Save-Png $path 256 $logo }
foreach ($path in "$PSScriptRoot\app.ico", "$PSScriptRoot\Logo\logo.ico", "$app\Images\app.ico", "$app\Resources\app.ico") { Save-Ico $path $iconSizes $logo }
foreach ($path in "$app\Images\dev.ico", "$app\Resources\dev.ico") { Save-Ico $path (16, 32, 48) $dev }
Save-Ico "$app\Images\gamemode.ico" (16, 24, 32, 48) $paused
foreach ($size in 16, 32, 48, 64, 128, 256, 512) { Save-Png "$PSScriptRoot\Logo\logo$size.png" $size $logo }
Save-Png "$PSScriptRoot\Logo\logo.png" 1024 $logo
foreach ($path in "$PSScriptRoot\app_error.png", "$PSScriptRoot\Logo\app_error.png") { Save-Png $path 256 $paused }
Save-Png "$app\Images\app_error.png" 48 $paused
Save-Png "$PSScriptRoot\app_missing_img.png" 256 $missing
Save-Png "$app\Images\app_missing_img.png" 96 $missing

# Flat vector version
$svg = { param($shape) $shape.GetFlattenedPathGeometry().ToString([Globalization.CultureInfo]::InvariantCulture) -replace '^F1', '' }
@"
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024" width="1024" height="1024">
  <rect x="20" y="20" width="984" height="984" rx="180" fill="#0B0B0D" stroke="#E50920" stroke-width="40"/>
  <g transform="translate(529 512) scale(1.14 1.24) translate(-529 -512)">
  <path fill="#E50920" d="$(& $svg $upper) $(& $svg $cursor)"/>
  <path fill="#6E040F" d="$(& $svg $lower)"/>
  </g>
</svg>
"@ | Set-Content "$PSScriptRoot\Logo\logo.svg" -Encoding utf8
