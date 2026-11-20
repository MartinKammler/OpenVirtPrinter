<#
.SYNOPSIS
    Writes every size of the OpenVirtPrinter icon the app and packages need.

.DESCRIPTION
    The icon is a printer with a leaf - printing, and printing less: several
    pages on one sheet. Its master is branding\icon-1024.png, a 1024-pixel
    image with a transparent background; this script only scales it.

    Small sizes are reached by halving step by step rather than in one jump.
    A single bicubic pass from 1024 down to 16 samples only a few of the pixels
    it covers and comes out ragged, and 16 is the size that matters most: the
    notification area.

.EXAMPLE
    .\New-Icon.ps1
#>
[CmdletBinding()]
param(
    [string]$Repo = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function Resize-Bitmap([System.Drawing.Bitmap]$source, [int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $attributes = New-Object System.Drawing.Imaging.ImageAttributes
    try {
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        # Mirrored edges, or the outermost pixels fade as if half transparent.
        $attributes.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)
        $g.DrawImage($source, (New-Object System.Drawing.Rectangle(0, 0, $size, $size)),
                     0, 0, $source.Width, $source.Height, [System.Drawing.GraphicsUnit]::Pixel, $attributes)
    }
    finally {
        $attributes.Dispose()
        $g.Dispose()
    }
    return $bmp
}

function New-IconBitmap([int]$size) {
    $current = $script:master
    $owned = $false
    # Halve while still more than twice too big, then one last step.
    while ($current.Width -ge 2 * $size) {
        $next = Resize-Bitmap $current ([int]($current.Width / 2))
        if ($owned) { $current.Dispose() }
        $current = $next
        $owned = $true
    }
    if ($current.Width -ne $size -or -not $owned) {
        $next = Resize-Bitmap $current $size
        if ($owned) { $current.Dispose() }
        $current = $next
    }
    return $current
}

function Save-Png([int]$width, [int]$height, [string]$path) {
    # Non-square tiles get the square icon centred on transparency.
    $side = [Math]::Min($width, $height)
    $square = New-IconBitmap $side
    $canvas = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($canvas)
    try {
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.DrawImageUnscaled($square, [int](($width - $side) / 2), [int](($height - $side) / 2))
    }
    finally { $g.Dispose() }

    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
    $canvas.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $canvas.Dispose(); $square.Dispose()
    Write-Host ("  {0,-52} {1}x{2}" -f (Split-Path -Leaf $path), $width, $height)
}

function Save-Ico([int[]]$sizes, [string]$path) {
    # Every image is a PNG inside the .ico, which Windows has understood since
    # Vista and keeps the 256-pixel entry from being enormous.
    $pngs = foreach ($size in $sizes) {
        $bmp = New-IconBitmap $size
        $stream = New-Object System.IO.MemoryStream
        $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose()
        [pscustomobject]@{ Size = $size; Bytes = $stream.ToArray() }
    }

    $out = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter($out)
    $writer.Write([uint16]0)               # reserved
    $writer.Write([uint16]1)               # type: icon
    $writer.Write([uint16]$pngs.Count)

    $offset = 6 + 16 * $pngs.Count
    foreach ($png in $pngs) {
        $writer.Write([byte]($(if ($png.Size -ge 256) { 0 } else { $png.Size })))
        $writer.Write([byte]($(if ($png.Size -ge 256) { 0 } else { $png.Size })))
        $writer.Write([byte]0)             # palette
        $writer.Write([byte]0)             # reserved
        $writer.Write([uint16]1)           # colour planes
        $writer.Write([uint16]32)          # bits per pixel
        $writer.Write([uint32]$png.Bytes.Length)
        $writer.Write([uint32]$offset)
        $offset += $png.Bytes.Length
    }
    foreach ($png in $pngs) { $writer.Write($png.Bytes) }
    $writer.Flush()

    [System.IO.File]::WriteAllBytes($path, $out.ToArray())
    $writer.Dispose(); $out.Dispose()
    Write-Host ("  {0,-52} {1} sizes" -f (Split-Path -Leaf $path), $pngs.Count)
}

Write-Host "Scaling the OpenVirtPrinter icon" -ForegroundColor Cyan
$script:master = New-Object System.Drawing.Bitmap((Join-Path $Repo "branding\icon-1024.png"))
try {
    Save-Ico @(16, 20, 24, 32, 48, 64, 128, 256) (Join-Path $Repo "src\OpenVirtPrinter.App\Assets\OpenVirtPrinter.ico")

    $tiles = Join-Path $Repo "packaging\Assets"
    Save-Png 44 44 (Join-Path $tiles "Square44x44Logo.png")
    Save-Png 24 24 (Join-Path $tiles "Square44x44Logo.targetsize-24_altform-unplated.png")
    Save-Png 150 150 (Join-Path $tiles "Square150x150Logo.png")
    Save-Png 50 50 (Join-Path $tiles "StoreLogo.png")
    Save-Png 310 150 (Join-Path $tiles "Wide310x150Logo.png")
    Save-Png 256 256 (Join-Path $Repo "docs\images\icon.png")
}
finally { $script:master.Dispose() }

Write-Host ""
Write-Host "Done. Check the 16-pixel one at its own size - that is the one that has to work." -ForegroundColor Green
