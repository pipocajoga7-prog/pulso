# Assina o Pulso.exe com um certificado de assinatura de código (.pfx) que você comprou.
# Só é necessário para distribuir o .exe fora da Microsoft Store sem o aviso do Windows.
# A senha é pedida na hora e não fica salva em lugar nenhum.
#
# Exemplo:
#   powershell -ExecutionPolicy Bypass -File sign.ps1 -Pfx "C:\caminho\meu-certificado.pfx"
param(
  [Parameter(Mandatory = $true)][string]$Pfx,
  [string]$File = "dist\Pulso.exe",
  [string]$Timestamp = "http://timestamp.digicert.com"
)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$signtool = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
  Where-Object { $_.FullName -like "*\x64\*" } | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $signtool) {
  Write-Host "Falta o signtool.exe (vem no Windows SDK). Instale com:" -ForegroundColor Yellow
  Write-Host "  winget install --id Microsoft.WindowsSDK.10.0.26100 --source winget"
  exit 1
}
$sec = Read-Host "Senha do certificado" -AsSecureString
$plain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
& $signtool.FullName sign /fd SHA256 /tr $Timestamp /td SHA256 /d "Pulso" /f $Pfx /p $plain $File
$plain = $null
if ($LASTEXITCODE -eq 0) { & $signtool.FullName verify /pa $File }
