$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$outExe = Join-Path $root 'HoverDronePet.exe'

$sources = @(
    (Join-Path $root 'src\SoundEffects.cs'),
    (Join-Path $root 'src\DroneRenderer.cs'),
    (Join-Path $root 'src\Program.cs')
)

$wpfDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$refs = @(
    'System.dll',
    'System.Core.dll',
    'System.Drawing.dll',
    'System.Windows.Forms.dll',
    'System.Xaml.dll',
    (Join-Path $wpfDir 'PresentationCore.dll'),
    (Join-Path $wpfDir 'PresentationFramework.dll'),
    (Join-Path $wpfDir 'WindowsBase.dll')
)

if (Test-Path $outExe) { Remove-Item $outExe -Force }

Add-Type -Path $sources -ReferencedAssemblies $refs -OutputAssembly $outExe -OutputType WindowsApplication

Write-Output "Built successfully: $outExe"
