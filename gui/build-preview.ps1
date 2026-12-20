param(
    [string]$OutputDirectory = (Join-Path ([IO.Path]::GetTempPath()) 'WxLayoutPreview\bin'),
    [switch]$SmokeTest
)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The Windows preview requires the 64-bit .NET Framework 4.8 compiler.'
}

$output = (New-Item -ItemType Directory -Path $OutputDirectory -Force).FullName
$exe = Join-Path $output 'WxLayoutPreview.exe'
$arguments = @(
    '/nologo', '/target:winexe', '/platform:x64', '/codepage:65001',
    "/out:$exe",
    "/win32icon:$(Join-Path $PSScriptRoot 'app.ico')",
    "/resource:$(Join-Path $PSScriptRoot 'MainWindow.xaml'),MainWindow.xaml",
    "/resource:$(Join-Path $PSScriptRoot 'AccountDialog.xaml'),AccountDialog.xaml"
)
foreach ($reference in @('System.Web.Extensions.dll', 'System.Windows.Forms.dll', 'System.Xaml.dll', 'WPF\WindowsBase.dll',
                         'WPF\PresentationFramework.dll', 'WPF\PresentationCore.dll')) {
    $arguments += '/reference:' + (Join-Path $framework $reference)
}
foreach ($source in @('WorkbenchLayout.cs', 'preview\PreviewApp.cs', 'preview\PreviewWindow.cs',
                      'preview\SampleData.cs', 'preview\PreviewSmokeTest.cs')) {
    $arguments += Join-Path $PSScriptRoot $source
}

& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "Preview compilation failed ($LASTEXITCODE)." }
Write-Output $exe

if ($SmokeTest) {
    $report = Join-Path $output ('smoke-' + [guid]::NewGuid().ToString('N') + '.txt')
    $process = Start-Process -FilePath $exe -ArgumentList @('--smoke-test', ('"{0}"' -f $report)) -WindowStyle Hidden -PassThru
    try {
        if (-not $process.WaitForExit(30000)) {
            $process.Kill()
            throw 'Windows preview smoke test timed out.'
        }
        if (Test-Path -LiteralPath $report) { Get-Content -LiteralPath $report -Encoding UTF8 }
        if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $report)) {
            throw "Windows preview smoke test failed ($($process.ExitCode))."
        }
    } finally {
        $process.Dispose()
    }
}
