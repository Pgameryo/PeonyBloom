param(
    [string]$Ours = "$PSScriptRoot/../captures/seq",
    [string]$Reference = "$PSScriptRoot/../reference/frames",
    [string]$Out = "$PSScriptRoot/../captures/compare.png",
    [int]$Columns = 8
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$w = 480; $h = 270
$sheet = New-Object System.Drawing.Bitmap ($w * $Columns), ($h * 2)
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.InterpolationMode = 'HighQualityBicubic'
$row = 0
foreach ($dir in $Reference, $Ours) {
    $files = @(Get-ChildItem $dir -Filter *.png | Sort-Object Name)
    if ($files.Count -eq 0) { throw "No PNG frames in $dir" }
    for ($i = 0; $i -lt $Columns; $i++) {
        $f = $files[[int][math]::Round($i * ($files.Count - 1) / [math]::Max(1, $Columns - 1))]
        $img = [System.Drawing.Image]::FromFile($f.FullName)
        $g.DrawImage($img, $i * $w, $row * $h, $w, $h)
        $img.Dispose()
    }
    $row++
}
$g.Dispose()
$path = [System.IO.Path]::GetFullPath($Out)
New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
$sheet.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
$sheet.Dispose()
Write-Output $path
