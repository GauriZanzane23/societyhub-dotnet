$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$cfg = "$HOME\societyhub.properties"
if (-not (Test-Path $cfg)) {
  "db.password=`r`nadmin.password=" | Set-Content $cfg -Encoding ascii
  Start-Process notepad $cfg -Wait
}
$services = "Auth", "Billing", "Community", "Security"
Get-NetTCPConnection -LocalPort 5001,5002,5003,5004 -State Listen -ErrorAction SilentlyContinue |
  ForEach-Object { Stop-Process -Id $_.OwningProcess -Force }
foreach ($s in $services) { dotnet build $s; if ($LASTEXITCODE -ne 0) { throw "$s did not build" } }
foreach ($s in $services) { Start-Process powershell -ArgumentList "-NoExit", "-Command", "dotnet run --no-build --project $s" }
Set-Location societyhub-frontend
npm install
npm run dev
