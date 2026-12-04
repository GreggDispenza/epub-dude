# Builds the MSIX / Microsoft Store images for EPUB Dude from the approved icon artwork in \brand:
#   EPUB_Dude.ico (exact hand-made sizes 16-256), EPUB_Dude_Atlas.png + .json (more exact sizes),
#   EPUB_Dude_Master_MaskSafe_1024.png (master, used for sizes the artwork doesn't have).
# Usage: powershell -File make_store_assets.ps1 [-Assets <folder>] [-Listing <folder>]
param(
  [string]$Assets = (Join-Path $PSScriptRoot '..\store\package-assets'),
  [string]$Listing = (Join-Path $PSScriptRoot '..\store\listing')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$brand = Join-Path $PSScriptRoot '..\..\brand'
$master = [Drawing.Bitmap]::FromFile((Resolve-Path (Join-Path $brand 'EPUB_Dude_Master_MaskSafe_1024.png')))
$atlas = [Drawing.Bitmap]::FromFile((Resolve-Path (Join-Path $brand 'EPUB_Dude_Atlas.png')))
$frames = (Get-Content (Join-Path $brand 'EPUB_Dude_Atlas.json') -Raw | ConvertFrom-Json).frames
$bg = $master.GetPixel(4, 4)   # the icon's own black, for padding wide tiles

# exact-size square artwork: the atlas' generic_<n> frame if there is one, else the master scaled down
function Get-Square([int]$n) {
  $f = $frames.PSObject.Properties["generic_$n.png"]
  $bmp = New-Object Drawing.Bitmap $n, $n
  $g = [Drawing.Graphics]::FromImage($bmp)
  $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.SmoothingMode = 'HighQuality'
  if ($f) {
    $r = $f.Value.frame
    $g.DrawImage($atlas, (New-Object Drawing.Rectangle 0, 0, $n, $n), (New-Object Drawing.Rectangle $r.x, $r.y, $r.w, $r.h), 'Pixel')
  } else {
    $g.DrawImage($master, (New-Object Drawing.Rectangle 0, 0, $n, $n))
  }
  $g.Dispose(); return $bmp
}
function Save-Png($bmp, $folder, $name) { $bmp.Save((Join-Path $folder $name), [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose() }

New-Item -ItemType Directory -Force $Assets, $Listing | Out-Null
foreach ($sc in 100, 200, 400) {
  $k = $sc / 100; $q = "scale-$sc"
  Save-Png (Get-Square ([int](150 * $k))) $Assets "Square150x150Logo.$q.png"     # Start tile: the icon fills it
  Save-Png (Get-Square ([int](44 * $k))) $Assets "Square44x44Logo.$q.png"        # app list / taskbar
  Save-Png (Get-Square ([int](50 * $k))) $Assets "StoreLogo.$q.png"              # package logo
  # wide tile: the icon centred on its own black
  $w = [int](310 * $k); $h = [int](150 * $k)
  $wide = New-Object Drawing.Bitmap $w, $h
  $g = [Drawing.Graphics]::FromImage($wide); $g.Clear($bg)
  $sq = Get-Square $h; $g.DrawImage($sq, [int](($w - $h) / 2), 0, $h, $h); $sq.Dispose(); $g.Dispose()
  Save-Png $wide $Assets "Wide310x150Logo.$q.png"
}
# exact sizes for the taskbar and Start list (Windows picks these instead of scaling a blurry one)
foreach ($t in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) {
  foreach ($suffix in '', '_altform-unplated', '_altform-lightunplated') {
    Save-Png (Get-Square $t) $Assets "Square44x44Logo.targetsize-$t$suffix.png"
  }
}
Save-Png (Get-Square 300) $Listing 'store-logo-300.png'
Save-Png (Get-Square 1080) $Listing 'store-logo-1080.png'
# 9:16 poster art (Windows 11 uses it as the main Store logo): the icon (which carries the name) on its own black,
# with a one-line description below
foreach ($size in @(@(720, 1080), @(1440, 2160))) {
  $w = $size[0]; $h = $size[1]; $k = $w / 1440
  $poster = New-Object Drawing.Bitmap $w, $h
  $g = [Drawing.Graphics]::FromImage($poster); $g.Clear($bg)
  $g.InterpolationMode = 'HighQualityBicubic'; $g.SmoothingMode = 'HighQuality'; $g.TextRenderingHint = 'AntiAliasGridFit'
  $ic = [int](1320 * $k); $sq = Get-Square $ic
  $g.DrawImage($sq, [int](($w - $ic) / 2), [int](300 * $k), $ic, $ic); $sq.Dispose()
  $fmt = New-Object Drawing.StringFormat; $fmt.Alignment = 'Center'
  $sub = New-Object Drawing.Font 'Segoe UI', ([single](76 * $k)), ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel)
  $grey = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(190, 190, 190))
  $g.DrawString('E-book reader for Windows', $sub, $grey, (New-Object Drawing.RectangleF 0, ([single](1700 * $k)), $w, ([single](130 * $k))), $fmt)
  $sub.Dispose(); $grey.Dispose(); $g.Dispose()
  Save-Png $poster $Listing "store-poster-$w`x$h.png"
}
$master.Dispose(); $atlas.Dispose()
"Store assets -> $Assets`nListing logos -> $Listing"
