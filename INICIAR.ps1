$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Instala el SDK .NET 10 y vuelve a abrir PowerShell.' }
if (-not $env:ADMIN_EMAIL) { $env:ADMIN_EMAIL = Read-Host 'Correo del administrador (primer arranque)' }
if (-not $env:ADMIN_PASSWORD) {
    $clave = Read-Host 'Contraseña del administrador (8 a 72 caracteres)' -AsSecureString
    $env:ADMIN_PASSWORD = [System.Net.NetworkCredential]::new('', $clave).Password
}
Write-Host 'Abre http://localhost:5187 cuando aparezca Now listening.'
dotnet run --project TiendaWeb2/TiendaWeb2.csproj --launch-profile http
if ($LASTEXITCODE -ne 0) { throw 'No pudo arrancar. Revisa el mensaje anterior.' }
