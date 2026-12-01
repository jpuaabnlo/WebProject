# Tienda Web 2 - proyecto final

**Equipo:** Rafael Martínez Pérez, Juan Pablo y Axel Rosas.
**Materia:** Programación Web 2. **Docente:** Patricia Vega.

Tienda de tecnología: ASP.NET Core 10, SQLite, JWT y HTML/CSS/JavaScript. Retoma los conceptos de CRUD, paginación y JWT/API Key del semestre. Es una aplicación independiente: no modifica `nwind` ni necesita el túnel del otro equipo.

Repositorio: https://github.com/RafaelMtp/Proyecto-Final-Web2

## Arranque rápido

1. Instala el **SDK .NET 10**: https://dotnet.microsoft.com/download/dotnet/10.0 . No basta instalar solo el Runtime.
2. Descomprime el ZIP. Abre PowerShell dentro de `Proyecto_Final_Web2`.
3. Ejecuta `powershell -ExecutionPolicy Bypass -File .\INICIAR.ps1`. El script pide el correo y contraseña del primer administrador (8 a 72 caracteres). El ajuste de ejecución solo aplica a ese proceso.
4. Cuando aparezca `Now listening`, abre **http://localhost:5187**. No abras el HTML con doble clic ni cierres la terminal del servidor.

Alternativa manual (misma ventana de PowerShell):

```powershell
$env:ADMIN_EMAIL="admin@ejemplo.local"
$env:ADMIN_PASSWORD="EligeTuPropiaClave123!"
dotnet run --project TiendaWeb2/TiendaWeb2.csproj --launch-profile http
```

La contraseña anterior es un ejemplo: elige la tuya. Las variables crean al **primer** administrador; cambiarlas después no cambia su contraseña. Linux/macOS: `bash INICIAR.sh`. Visual Studio 2026 o VS Code son opcionales; basta el SDK y una terminal.

La primera ejecución restaura NuGet y crea `TiendaWeb2/DatosLocal/tienda.db`, una clave JWT local y 34 productos de muestra. No requiere MySQL. No compartas `DatosLocal`. Conserva la base para no perder cuentas y ventas; no borres una base con datos reales. Para esta entrega parte del ZIP limpio, sin una base de versiones anteriores.

## Recorrido para hoy

1. Registra un cliente en **Ingresar**; inicia sesión, agrega un producto y registra una compra.
2. En **Mis ventas**, comprueba su historial. Cierra sesión.
3. Entra como administrador; en **Administración**, crea un empleado y otro administrador si hace falta.
4. Crea un producto, registra una venta manual con los selectores y descontinúa el producto vendido.
5. Intenta eliminarlo: debe aparecer que un producto vendido no se elimina.
6. Con el empleado, comprueba que no aparecen altas de personal ni botones de eliminar.
7. Con el cliente, visita `/gestion.html`: debe responder **403**. Sin sesión redirige al login.
8. Prueba tres contraseñas incorrectas en otra cuenta: el tercer fallo y los siguientes intentos devuelven **429** durante 15 minutos.

## Permisos

| Acción | Cliente | Empleado | Administrador |
|---|---|---|---|
| Consultar catálogo | Sí | Sí | Sí |
| Comprar / ver compras propias | Sí | No usa cuenta cliente | No usa cuenta cliente |
| Registrar ventas para clientes / ver todas | No | Sí | Sí |
| Crear y modificar productos | No | Sí | Sí |
| Borrar producto nunca vendido | No | No | Sí |
| Dar de baja / reactivar clientes | No | Sí | Sí |
| Crear empleados o administradores / suspender personal | No | No | Sí |

Los clientes se guardan en `Usuarios` con rol `Cliente`. Todo el personal, incluido el administrador inicial, tiene además un registro en `Empleados`.

## Archivos que deben estudiar

- `Program.cs`: configura servicios, base, primer administrador, JWT, permisos de URL y cabeceras.
- `Controllers/AuthController.cs`: registro, login, bloqueo, altas de personal y baja de cuentas.
- `Controllers/ProductosController.cs`: catálogo, paginación, CRUD y endpoint API Key.
- `Controllers/ClientesController.cs`: lista y baja lógica de clientes.
- `Controllers/VentasController.cs`: valida cliente/productos, consulta precios y guarda venta/stock en una transacción.
- `Models/Requests.cs`: DTO de entrada y sus validaciones.
- `Data/TiendaDb.cs`: tablas, índices únicos y relaciones.
- `Services/Seguridad.cs`: hash PBKDF2 y firma de JWT.
- `wwwroot/js/comun.js`: función `api` que añade Bearer, mensajes y sesión.
- `wwwroot/js/catalogo.js`: carrito, búsqueda, scroll y compra.
- `wwwroot/js/gestion.js`: formularios de productos, ventas y personal.

## Autenticación y seguridad

El login devuelve un JWT de dos horas. `sessionStorage` permite enviarlo con `Authorization: Bearer` a las APIs. Una cookie `HttpOnly` con el mismo JWT permite al servidor proteger las URL HTML antes de entregarlas. Esa cookie **no** autoriza la API por sí sola. Se usa `SameSite=Strict` y `Secure` cuando la conexión es HTTPS. El cierre de sesión borra ambas copias del navegador; no revoca copias de tokens previamente robadas. Una cuenta desactivada no puede usar su token mientras permanezca inactiva.

La API valida firma HS256, emisor, audiencia, caducidad, cuenta activa y rol actual. Un JWT está **firmado**, no cifrado: su contenido se puede leer; no lleva contraseña ni API Key. El servidor calcula los precios de las ventas; los enviados por el navegador no se utilizan. Los importes se guardan en centavos enteros.

Textos normalizados y validados, rechazo de etiquetas en campos de texto, `textContent` y CSP reducen el riesgo XSS. La política `frame-ancestors 'none'` y `X-Frame-Options: DENY` bloquean iframes. Las contraseñas nuevas usan PBKDF2-SHA256, salt individual y 600 000 iteraciones. Tres fallos bloquean una cuenta 15 minutos; hay además un límite de 30 peticiones de registro/login por minuto e IP.

## API Key

Configura `INTEGRATION_API_KEY` antes de arrancar la app. No la pongas en HTML/JS ni Git. El endpoint es `GET /api/productos/integracion` con cabecera `x-api-key`. Ejemplo en PowerShell, usando variables de tu sesión:

```powershell
$env:INTEGRATION_API_KEY="CLAVE_ALEATORIA_COMPARTIDA_CON_EL_OTRO_SERVIDOR"
# Reinicia el servidor con esa variable y prueba desde otra terminal:
Invoke-RestMethod http://localhost:5187/api/productos/integracion -Headers @{"x-api-key"="LA_MISMA_CLAVE"}
```

Este endpoint solo entrega código, nombre y existencias de productos disponibles. La API Key identifica a un sistema, no concede permisos de administrador y no sustituye el JWT de un usuario. Si no se configura, se rechaza el acceso.

## Pruebas reproducibles

```powershell
python pruebas/verificar_todo.py
```

Compila y arranca una instancia real aislada con SQLite temporal; no toca la base del equipo ni necesita que su servidor esté encendido. Requiere Python 3 y .NET 10. Si Python se llama `py`, utiliza `py pruebas/verificar_todo.py`.

Pruebas opcionales de navegador (requieren Node.js):

```powershell
npm install
npx playwright install chromium
$env:PROBAR_NAVEGADOR="1"
python pruebas/verificar_todo.py
```

Resultados de la revisión del 30/11/2026: 80 comprobaciones API y 19 de interfaz con servidor real. La compilación final se realiza sin errores ni advertencias. Detalle en `documentacion/RESULTADOS_API.json` y `RESULTADOS_INTERFAZ.json`. Estas pruebas no verifican un hosting externo.

## Publicación y Git

Lee `documentacion/PUBLICAR_Y_SEGURIDAD.md`. Hay plantillas para Linux con Nginx y systemd en `despliegue/`. Hosting, dominio adquirido y certificado público **siguen pendientes**: no se contrataron servicios ni se gastó dinero. GitHub Pages no ejecuta esta API .NET.

Para trabajar en el repositorio compartido, ejecuta `git clone https://github.com/RafaelMtp/Proyecto-Final-Web2.git`.

Para importar el historial local del bundle: `git clone Proyecto_Final_Web2_Git.bundle Proyecto_Final_Web2`. Para subirlo a un repositorio vacío, consulta `documentacion/COMO_SUBIR_GITHUB.txt`.

## Límites de la práctica

Es un registro de ventas académico: no cobra tarjetas ni procesa pagos. SQLite está pensado aquí para una instancia pequeña con almacenamiento persistente. `EnsureCreated` crea la base inicial; no migra una base antigua al cambiar tablas. El token en `sessionStorage` mantiene el estilo de la práctica, pero sigue siendo accesible al JavaScript de su origen. No se implementaron recuperación de contraseña ni renovación automática de JWT: tras dos horas hay que volver a ingresar.
