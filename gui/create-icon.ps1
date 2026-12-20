Add-Type -AssemblyName System.Drawing
$wxBitmap = New-Object Drawing.Bitmap 64,64
$wxGraphics = [Drawing.Graphics]::FromImage($wxBitmap)
$wxGraphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
$wxGraphics.Clear([Drawing.Color]::FromArgb(20,38,56))
$wxBrush = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(55,184,163))
$wxGraphics.FillEllipse($wxBrush,7,7,50,50)
$wxFont = New-Object Drawing.Font 'Segoe UI',30,([Drawing.FontStyle]::Bold)
$wxGraphics.DrawString('w',$wxFont,[Drawing.Brushes]::White,9,4)
$wxStream = [IO.File]::Create((Join-Path $PSScriptRoot 'app.ico'))
$wxIcon = [Drawing.Icon]::FromHandle($wxBitmap.GetHicon())
$wxIcon.Save($wxStream)
$wxStream.Dispose(); $wxGraphics.Dispose(); $wxBitmap.Dispose(); $wxBrush.Dispose(); $wxFont.Dispose()