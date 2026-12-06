# Monta o pacote MSIX para enviar à Microsoft Store (a Store assina o pacote de graça).
# Antes: compile com build.ps1 e pegue os 3 dados em Partner Center > seu app > Identidade do produto.
#
# Exemplo:
#   powershell -ExecutionPolicy Bypass -File build-msix.ps1 `
#     -IdentityName "12345SeuNome.Pulso" -Publisher "CN=ABCDEF12-3456-7890-ABCD-EF1234567890" -PublisherDisplayName "Seu Nome"
param(
  [Parameter(Mandatory = $true)][string]$IdentityName,
  [Parameter(Mandatory = $true)][string]$Publisher,
  [Parameter(Mandatory = $true)][string]$PublisherDisplayName,
  [string]$Version = "2.1.0.0"
)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$makeappx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue |
  Where-Object { $_.FullName -like "*\x64\*" } | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $makeappx) {
  Write-Host "Falta o makeappx.exe (vem no Windows SDK). Instale com:" -ForegroundColor Yellow
  Write-Host "  winget install --id Microsoft.WindowsSDK.10.0.26100 --source winget"
  exit 1
}
if (-not (Test-Path dist\Pulso.exe)) { throw "Compile antes com build.ps1" }

$stage = "build\msix"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$stage\Assets" | Out-Null
Copy-Item dist\Pulso.exe $stage
Copy-Item store\Assets\*.png "$stage\Assets"
$xml = Get-Content store\AppxManifest.xml -Raw -Encoding UTF8
$xml = $xml.Replace("{{IDENTITY_NAME}}", $IdentityName).Replace("{{PUBLISHER}}", $Publisher).
            Replace("{{PUBLISHER_DISPLAY_NAME}}", $PublisherDisplayName).Replace("{{VERSION}}", $Version)
[IO.File]::WriteAllText((Join-Path (Get-Location) "$stage\AppxManifest.xml"), $xml, (New-Object Text.UTF8Encoding $false))

$out = "dist\Pulso-$Version.msix"
& $makeappx.FullName pack /o /d $stage /p $out
if ($LASTEXITCODE -ne 0) { throw "makeappx falhou" }
Write-Host "Pronto: $out  (envie esse arquivo no Partner Center, em Pacotes)" -ForegroundColor Green
