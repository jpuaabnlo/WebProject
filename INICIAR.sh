#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
command -v dotnet >/dev/null || { echo 'Instala el SDK .NET 10.'; exit 1; }
if [[ -z "${ADMIN_EMAIL:-}" ]]; then read -rp 'Correo del administrador: ' ADMIN_EMAIL; fi
if [[ -z "${ADMIN_PASSWORD:-}" ]]; then read -rsp 'Contraseña del administrador: ' ADMIN_PASSWORD; echo; fi
export ADMIN_EMAIL ADMIN_PASSWORD
dotnet run --project TiendaWeb2/TiendaWeb2.csproj --launch-profile http
