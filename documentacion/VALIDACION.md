# Validación realizada el 30 de noviembre de 2026

- SDK .NET 10.0.404; backend ASP.NET Core 10 con SQLite real.
- Compilación Release: 0 errores, 0 advertencias.
- 80 comprobaciones de API: registro, JWT, roles, URL, validaciones, API Key, compras, bloqueo y concurrencia.
- 19 comprobaciones de navegador Chromium/Playwright 1.62.1; formularios reales, pantalla móvil y sin errores JavaScript.
- Auditoría NuGet con dependencias transitivas: sin vulnerabilidades reportadas por las fuentes consultadas en esta revisión.
- Resultado detallado: RESULTADOS_API.json y RESULTADOS_INTERFAZ.json.
- Las pruebas emplean una base temporal y credenciales aleatorias. No contienen datos del equipo.
- Publicación pública, dominio y certificado: no probados; requieren un hosting real.

Para repetir: `python pruebas/verificar_todo.py`. Para incluir navegador, sigue README.md.
