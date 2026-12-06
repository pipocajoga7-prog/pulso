# Monta o pacote MSIX para enviar à Microsoft Store (a Store assina o pacote de graça).
# Antes: compile com build.ps1.
# Os valores padrão abaixo vêm de Partner Center > Pulso Auto Clicker > Identidade do produto
# (não são segredos: ficam dentro do pacote que qualquer pessoa instala).
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File build-msix.ps1
#   powershell -ExecutionPolicy Bypass -File build-msix.ps1 -Version 2.2.0.0
#   powershell -ExecutionPolicy Bypass -File build-msix.ps1 -MakeAppx "C:\caminho\makeappx.exe"
param(
  [string]$IdentityName = "Noton.PulsoAutoClicker",
  [string]$Publisher = "CN=E4F742FA-CA4B-4DF5-8FDD-27FA6E09F479",
  [string]$PublisherDisplayName = "Noton",
  [string]$DisplayName = "Pulso Auto Clicker",
  [string]$Version = "2.1.0.0",
  [string]$MakeAppx = ""
)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

if ($MakeAppx) { $tool = Get-Item $MakeAppx }
else
{
  $tool = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -like "*\x64\*" } | Sort-Object FullName -Descending | Select-Object -First 1
}
if (-not $tool) {
  Write-Host "Falta o makeappx.exe. Opções:" -ForegroundColor Yellow
  Write-Host "  1) winget install --id Microsoft.WindowsSDK.10.0.26100 --source winget"
  Write-Host "  2) Baixar o pacote NuGet Microsoft.Windows.SDK.BuildTools (22 MB), extrair e passar -MakeAppx <caminho>\bin\<versão>\x64\makeappx.exe"
  exit 1
}
if (-not (Test-Path dist\Pulso.exe)) { throw "Compile antes com build.ps1" }

$stage = "build\msix"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$stage\Assets" | Out-Null
Copy-Item dist\Pulso.exe $stage
Copy-Item store\Assets\*.png "$stage\Assets"
Remove-Item "$stage\Assets\StoreListing-300.png" -ErrorAction SilentlyContinue
$xml = Get-Content store\AppxManifest.xml -Raw -Encoding UTF8
$xml = $xml.Replace("{{IDENTITY_NAME}}", $IdentityName).Replace("{{PUBLISHER}}", $Publisher).
            Replace("{{PUBLISHER_DISPLAY_NAME}}", $PublisherDisplayName).Replace("{{DISPLAY_NAME}}", $DisplayName).
            Replace("{{VERSION}}", $Version)
[IO.File]::WriteAllText((Join-Path (Get-Location) "$stage\AppxManifest.xml"), $xml, (New-Object Text.UTF8Encoding $false))

$out = "dist\PulsoAutoClicker-$Version.msix"
& $tool.FullName pack /o /d $stage /p $out
if ($LASTEXITCODE -ne 0) { throw "makeappx falhou" }
Remove-Item build -Recurse -Force
Write-Host "Pronto: $out  (envie esse arquivo no Partner Center, em Pacotes)" -ForegroundColor Green
