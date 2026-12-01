INSTITUTO TECNOLÓGICO SUPERIOR<br/>DEL SUR DE GUANAJUATO

Ingeniería en Sistemas Computacionales

<b>PROYECTO FINAL</b><br/>Programación Web 2

Tienda de tecnología con JWT y API Key

<b>Integrantes</b><br/>Rafael Martínez Pérez<br/>Juan Pablo<br/>Axel Rosas

<b>Docente</b><br/>Patricia Vega

Guía de instalación, demostración y estudio<br/>30 de noviembre de 2026

<b>Estado:</b> código corregido y probado localmente. La publicación, el dominio y el certificado público necesitan el hosting del equipo. No se contrataron servicios.


---


1. Arránquenlo antes de estudiar

Esta versión usa <b>ASP.NET Core 10 + SQLite</b>. No necesitas MySQL. Es independiente de nwind y del túnel del otro equipo; conserva los conceptos de las actividades JWT/API Key.

Pasos en Windows

1. Instala el <b>SDK .NET 10</b>, descomprime el ZIP y abre PowerShell en la carpeta <b>Proyecto_Final_Web2</b>. No basta instalar solo el Runtime.

2. Ejecuta el iniciador. Te pedirá un correo y una contraseña de 8 a 72 caracteres para el primer administrador:

```
powershell -ExecutionPolicy Bypass -File .\INICIAR.ps1
```

El permiso del comando aplica solo a ese proceso. Si prefieres iniciar manualmente, elige tus propios datos:

```
$env:ADMIN_EMAIL="admin@ejemplo.local"
$env:ADMIN_PASSWORD="EligeTuPropiaClave123!"
dotnet run --project TiendaWeb2/TiendaWeb2.csproj --launch-profile http
```

3. Espera el mensaje <b>Now listening</b> y abre <b>http://localhost:5187</b>. Mantén abierta la terminal. Los HTML no se abren con doble clic.

4. El primer arranque crea la base local, la clave JWT y 34 productos de muestra. Registra un cliente desde Ingresar. Los empleados y nuevos administradores se crean desde Administración.

Para no perder tiempo

Si dotnet no se reconoce, instala el SDK y abre otra terminal. Si falta una dependencia, revisa Internet para restaurar NuGet. Si el puerto 5187 está ocupado, cierra otra ejecución del proyecto. Si ya existe un administrador, cambiar ADMIN_PASSWORD no cambia su contraseña.

La base está en <b>TiendaWeb2/DatosLocal/tienda.db</b>. Usa el ZIP limpio para comenzar; conserva esta carpeta después de empezar a trabajar. No la subas a GitHub ni borres una base con datos reales.

Prueba automática sin afectar su tienda

```
python pruebas/verificar_todo.py
```

Necesita Python 3 y .NET 10. Compila y levanta otra instancia con una base temporal. Se revisaron <b>80 casos de API y 19 de interfaz</b> con servidor real. Los resultados están en documentacion/RESULTADOS_*.json.


---


2. Qué hace cada parte

Parte | Responsabilidad

Frontend: wwwroot/ | HTML dibuja pantallas; CSS da formato; JavaScript atiende botones y consulta la API con fetch.

Controladores: Controllers/ | Reciben peticiones, comprueban permisos y aplican reglas de negocio.

DTO: Models/Requests.cs | Define los datos de entrada y sus validaciones. Un registro público no recibe un rol.

Base: Data/TiendaDb.cs | EF Core consulta SQLite; define tablas, relaciones e índices únicos.

Servicios: Services/ | Seguridad.cs crea hashes y JWT. TextoPlanoAttribute valida los campos sin HTML.

Arranque: Program.cs | Registra servicios, crea la base y el primer administrador, configura JWT, URL y cabeceras.

Permisos que deben poder explicar

Acción | Cliente | Empleado | Administrador

Comprar y ver compras propias | Sí | Cuenta cliente aparte | Cuenta cliente aparte

Ventas manuales / todas las ventas | No | Sí | Sí

Crear y editar productos | No | Sí | Sí

Eliminar producto no vendido | No | No | Sí

Baja lógica de clientes | No | Sí | Sí

Crear personal / suspender personal | No | No | Sí

<b>Importante:</b> ocultar botones no es la protección principal. La API revisa roles y el servidor bloquea las URL privadas antes de entregar el HTML.

Tres archivos JavaScript para ubicar rápido

<b>comun.js:</b> api(), mensajes y sesión.<br/><b>catalogo.js:</b> filtros, scroll, carrito y compra.<br/><b>gestion.js:</b> productos, clientes, ventas y personal.


---


3. JWT, API Key y acceso por URL

Qué pasa al iniciar sesión

1. login.js envía correo y contraseña a POST /api/auth/login.<br/>2. AuthController consulta la cuenta, los intentos y el hash de la contraseña.<br/>3. Tokens.Generar firma un JWT de dos horas.<br/>4. El navegador guarda el token en sessionStorage y envía Authorization: Bearer a las APIs.<br/>5. Program.cs comprueba firma, emisor, audiencia, vencimiento, cuenta activa y rol antes de autorizar.

Qué contiene el JWT

Dato | Significado

sub | Identificador del usuario.

name / role | Nombre y rol de la cuenta.

iss / aud | Quién lo emite y a qué aplicación se dirige.

nbf / exp | Desde cuándo es válido y cuándo vence.

jti | Identificador de este token.

El JWT está <b>firmado, no cifrado</b>. Se puede leer su contenido; la firma permite detectar cambios. No lleva contraseña, hash ni API Key. Decodificarlo no demuestra que sea válido: el servidor verifica la firma.

Por qué hay también una cookie

Al escribir una URL en el navegador, este no añade el Bearer guardado en sessionStorage. Por eso el login establece una cookie HttpOnly para que el servidor proteja gestion.html y cuenta.html. Esa cookie solo abre páginas: las APIs siguen exigiendo Bearer. Tiene SameSite=Strict y usa Secure cuando hay HTTPS.

Sin sesión, una URL privada redirige al login; con un rol incorrecto devuelve 403. Salir limpia el token y la cookie del navegador. Una copia externa del JWT no se revoca al salir: vence a las dos horas; una cuenta suspendida es rechazada mientras siga inactiva.

API Key: comunicación entre sistemas

GET /api/productos/integracion exige <b>x-api-key</b>, comparada con INTEGRATION_API_KEY del servidor. Devuelve código, nombre y existencia. No da permisos de administrador. La clave se comparte con el servidor consumidor, nunca se escribe en el JavaScript público.


---


4. Ventas, datos y validaciones

El recorrido de una compra

El carrito envía identificadores y cantidades. VentasController comprueba que el cliente esté activo y que los productos existan, estén disponibles y tengan stock. Vuelve a consultar los precios de SQLite, calcula total y subtotales, descuenta existencias y guarda la venta. Todo se confirma dentro de una <b>transacción</b>.

Ejemplo: el producto cuesta $299.00. Aunque alguien envíe un precio de $1 desde el navegador, la API usa 29900 centavos de la base. Si compra dos, registra 59800 centavos. Los enteros evitan errores de redondeo con importes monetarios.

Tabla | Qué guarda

Usuarios | Clientes y personal: nombre, correo, rol, estado, hash/salt e intentos.

Empleados | Vincula un usuario de personal; incluye al administrador inicial.

Productos | Código, descripción, precio en centavos, stock y disponibilidad.

Ventas | Cliente, fecha y total.

Detalles | Productos, cantidades y precios históricos de cada venta.

Reglas que ya están implementadas

• Correo y código de producto únicos, también respaldados por índices en SQLite.<br/>• Registro público siempre crea Cliente; solo un administrador crea personal.<br/>• No vender productos descontinuados, sin stock, repetidos o con cantidad inválida.<br/>• No comprar a nombre de otro cliente.<br/>• No eliminar un producto vendido; se descontinúa para conservar el historial.<br/>• Baja lógica: Activo=false conserva los datos y bloquea acceso.<br/>• No desactivar la propia cuenta administradora.

Seguridad en palabras sencillas

<b>Contraseña:</b> hash PBKDF2-SHA256 con salt distinto por cuenta; no se guarda en texto plano.<br/><b>Acceso:</b> tres fallos bloquean 15 minutos; también se limita la cantidad de peticiones por IP.<br/><b>XSS:</b> se rechazan etiquetas en los textos y se muestra contenido con textContent; CSP limita scripts.<br/><b>Clickjacking:</b> X-Frame-Options: DENY y frame-ancestors 'none' impiden embeber la página en un iframe.


---


5. Demostración de 8 a 10 minutos

Paso | Acción y explicación

1. Cliente | Registrar una cuenta, iniciar sesión y mostrar el catálogo. Explicar que el rol no lo elige el cliente.

2. Compra | Agregar un producto y comprar. Mostrar Mis ventas. El total viene de la API.

3. Administrador | Cerrar sesión e ingresar con el administrador. Crear un empleado y mostrar la opción Administrador.

4. Producto | Agregar un producto con stock y precio. Repetir su código para mostrar el rechazo.

5. Venta manual | Seleccionar un cliente y un producto. Registrar una venta. Verificar el stock y el total.

6. Historial | Intentar eliminar el producto vendido: debe rechazarse. Descontinuarlo desde Editar.

7. Baja lógica | Dar de baja un cliente; explicar que permanece guardado y su JWT deja de ser aceptado mientras esté inactivo.

8. Roles | Ingresar como empleado: no hay altas de personal ni eliminación. Como cliente, abrir /gestion.html: HTTP 403.

9. Tres intentos | Usar una cuenta de prueba; introducir tres contraseñas incorrectas. El tercer fallo indica el bloqueo.

10. Código | Ubicar [Authorize], Tokens.Generar, el precio consultado a la base y BeginTransactionAsync.

Reparto sugerido; los tres deben conocer el flujo

<b>Rafa:</b> interfaz, fetch, carrito, filtros y recorrido de la compra.<br/><b>Juan Pablo:</b> login, JWT, API Key, roles y protección por URL.<br/><b>Axel:</b> base de datos, ventas, transacción, stock y baja lógica.

Preparación antes de pasar

Tengan creadas una cuenta cliente, una de empleado y el administrador. Recuerden las contraseñas. Dejen lista una cuenta aparte para bloquearla. No bloqueen al administrador durante la primera parte. Mantengan el servidor encendido y prueben el recorrido una vez.

<b>Frase de presentación:</b> “Nuestro proyecto es una tienda web con una API en ASP.NET Core. El cliente puede registrarse y comprar; el personal trabaja según su rol. El servidor valida los permisos y registra cada venta con el precio real de la base de datos”.


---


6. Preguntas que deben dominar

¿Autenticación y autorización son lo mismo?

No. Autenticación identifica al usuario al entrar; autorización decide qué acciones puede hacer según su rol.

¿Qué es un endpoint?

Una ruta y un método de la API que resuelven una operación. POST /api/ventas registra una venta; GET /api/ventas consulta las permitidas.

¿Qué pasa si cambian el rol dentro del JWT?

La firma deja de coincidir. Además, el servidor contrasta el rol del token con la cuenta guardada en la base.

¿401, 403, 409 y 429 qué significan?

401: falta una sesión válida. 403: hay sesión, pero no permiso. 409: conflicto, por ejemplo código repetido o stock insuficiente. 429: bloqueo temporal o demasiadas peticiones.

¿Para qué sirve async/await?

Permite esperar la respuesta HTTP o de la base sin bloquear por esa espera. El código que necesita el resultado continúa después de await.

¿Por qué no aceptan el precio del carrito?

El navegador lo controla el usuario y lo puede modificar. El backend consulta el precio de la base y calcula el total.

¿Qué significa una transacción?

Agrupa los cambios: venta, detalles y stock se guardan juntos. Si la operación falla, no debe quedar una venta incompleta.

¿Qué es un DTO y por qué usarlo?

Un objeto con los campos permitidos de entrada. Evita recibir directamente toda la entidad; por ejemplo, un cliente no envía su rol ni un hash de contraseña.

¿Dónde está la inyección de dependencias?

Program.cs registra TiendaDb con AddDbContext y Tokens con AddSingleton. ASP.NET Core los entrega a los constructores de los controladores.

¿Por qué SQLite y qué falta para entregar todo?

SQLite simplifica la práctica porque la base es un archivo. El código y las pruebas locales están listos; todavía falta publicar en un hosting y demostrar dominio adquirido y HTTPS público.


---


7. Entrega, publicación y referencias

Qué está verificado

Compilación .NET 10 sin errores ni advertencias; 80 comprobaciones de API y 19 de interfaz usando SQLite y servidor reales. Incluyen permisos, formularios, hash, bloqueo, token inválido/vencido, API Key, venta, precio manipulado, stock y compras simultáneas. Los casos están detallados en los JSON de documentacion/.

La app registra ventas académicas; no procesa cobros con tarjeta. La verificación local no garantiza la configuración de un hosting ajeno.

Qué entregar y qué falta

Elemento | Estado

Código, frontend, pruebas y guía | Incluidos en el ZIP.

Historial de Git | Incluido en el archivo .bundle; se importa con git clone.

Repositorio GitHub | github.com/RafaelMtp/Proyecto-Final-Web2. El repositorio contiene el código; no es el hosting de la app.

Hosting público | Pendiente de cuenta y despliegue del equipo.

Dominio adquirido y TLS/HTTPS | Pendientes de dominio, DNS y certificado en el hosting.

Las plantillas de despliegue están en <b>despliegue/</b>. La guía detallada está en <b>documentacion/PUBLICAR_Y_SEGURIDAD.md</b>. No se contrataron servicios ni se compró dominio. GitHub Pages no puede ejecutar esta API .NET.

Orden para publicar

Compilar con dotnet publish; configurar secretos y una ruta persistente para SQLite; desplegar en un hosting compatible; apuntar el dominio; activar TLS; probar otra vez roles y ventas desde la URL pública. No subir la base, claves ni contraseñas al repositorio.

Referencias técnicas consultadas el 30/11/2026

<link href="https://learn.microsoft.com/dotnet/core/install/windows" color="#174f83">Instalación de .NET - https://learn.microsoft.com/dotnet/core/install/windows</link>

<link href="https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication" color="#174f83">Autenticación JWT - https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication</link>

<link href="https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html" color="#174f83">Almacenamiento de contraseñas - https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html</link>

<link href="https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html" color="#174f83">Prevención de XSS - https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html</link>

<link href="https://cheatsheetseries.owasp.org/cheatsheets/Clickjacking_Defense_Cheat_Sheet.html" color="#174f83">Defensa contra clickjacking - https://cheatsheetseries.owasp.org/cheatsheets/Clickjacking_Defense_Cheat_Sheet.html</link>

<link href="https://learn.microsoft.com/aspnet/core/host-and-deploy/linux-nginx" color="#174f83">Publicar con Nginx - https://learn.microsoft.com/aspnet/core/host-and-deploy/linux-nginx</link>