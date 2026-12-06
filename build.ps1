# Compila o Pulso.exe usando o compilador C# que já vem no Windows (.NET Framework 4.8).
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$fw  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
New-Item -ItemType Directory -Force dist | Out-Null
& "$fw\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu `
  /win32icon:assets\pulso.ico /win32manifest:src\app.manifest /out:dist\Pulso.exe `
  "/r:$wpf\PresentationFramework.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\WindowsBase.dll" `
  "/r:$fw\System.Xaml.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll `
  "/resource:src\Pulso.xaml,Pulso.xaml" "/resource:assets\pulso.ico,pulso.ico" "/resource:assets\logo.png,logo.png" `
  src\Pulso.cs
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar" }
Write-Host "dist\Pulso.exe gerado."
