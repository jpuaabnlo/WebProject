using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using TiendaWeb2.Data;
using TiendaWeb2.Models;
using TiendaWeb2.Services;

var builder = WebApplication.CreateBuilder(args);

bool enAzureAppService = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
string carpeta = Path.Combine(builder.Environment.ContentRootPath, "DatosLocal");
string? homeAzure = enAzureAppService ? Environment.GetEnvironmentVariable("HOME") : null;
string rutaDbPorDefecto = !string.IsNullOrWhiteSpace(homeAzure)
    ? Path.Combine(homeAzure, "data", "tienda.db")
    : Path.Combine(carpeta, "tienda.db");
string? dbPathConfig = Environment.GetEnvironmentVariable("DB_PATH");
string rutaDb = !string.IsNullOrWhiteSpace(dbPathConfig) ? dbPathConfig : rutaDbPorDefecto;
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(rutaDb))!);

string secreto = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "";
if (string.IsNullOrWhiteSpace(secreto) && builder.Environment.IsDevelopment())
{
    // En desarrollo generamos una clave local que no se sube a Git.
    Directory.CreateDirectory(carpeta);
    string rutaSecreto = Path.Combine(carpeta, "jwt.local.key");
    if (!File.Exists(rutaSecreto)) File.WriteAllText(rutaSecreto, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    secreto = File.ReadAllText(rutaSecreto).Trim();
}
if (Encoding.UTF8.GetByteCount(secreto) < 32)
    throw new InvalidOperationException("Configura JWT_SECRET con mínimo 32 bytes (en producción es obligatorio).");

builder.Services.AddDbContext<TiendaDb>(o => o.UseSqlite($"Data Source={rutaDb}"));
builder.Services.AddSingleton(new Tokens(secreto));
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 131072);
builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
    o.InvalidModelStateResponseFactory = ctx => new BadRequestObjectResult(new {
        mensaje = "Revisa los campos: texto, correo, contraseña, precio y cantidades válidos.",
        errores = ctx.ModelState.Where(x => x.Value!.Errors.Count > 0).Select(x => x.Key).ToArray()
    }));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx => {
                // Las APIs siempre piden Bearer; la cookie solo abre páginas.
                if (!ctx.Request.Path.StartsWithSegments("/api"))
                    ctx.Token = ctx.Request.Cookies["tienda_pagina"];
                return Task.CompletedTask;
            },
            OnTokenValidated = async ctx => {
                var db = ctx.HttpContext.RequestServices.GetRequiredService<TiendaDb>();
                string? rol = ctx.Principal!.FindFirstValue("role");
                if (!int.TryParse(ctx.Principal!.FindFirstValue("sub"), out int id) ||
                    !await db.Usuarios.AnyAsync(u => u.Id == id && u.Activo && u.Rol == rol))
                    ctx.Fail("Cuenta inactiva o permiso modificado.");
            },
            OnChallenge = async ctx => {
                ctx.HandleResponse();
                ctx.Response.StatusCode = 401;
                await ctx.Response.WriteAsJsonAsync(new { mensaje = "Inicia sesión: token ausente, inválido o vencido." });
            },
            OnForbidden = ctx => {
                ctx.Response.StatusCode = 403;
                return ctx.Response.WriteAsJsonAsync(new { mensaje = "Tu rol no tiene permiso para esta acción." });
            }
        };
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = "TiendaWeb2",
            ValidateAudience = true, ValidAudience = "TiendaWeb2Web",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secreto)),
            ValidateLifetime = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ClockSkew = TimeSpan.FromSeconds(15),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddHttpsRedirection(o => o.HttpsPort = 443);
builder.Services.Configure<ForwardedHeadersOptions>(o => {
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    if (enAzureAppService)
    {
        // En Azure App Service el balanceador interno reenvía HTTPS desde una IP dinámica.
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
    }
    else if (System.Net.IPAddress.TryParse(Environment.GetEnvironmentVariable("TRUSTED_PROXY_IP"), out var ip))
    {
        // Solo confía en el proxy local o en la IP configurada.
        o.KnownProxies.Add(ip);
    }
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) => {
        ctx.HttpContext.Response.Headers["Retry-After"] = "60";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new { mensaje = "Demasiados intentos. Espera un minuto." }, ct);
    };
    o.AddPolicy("acceso", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
        }));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TiendaDb>();
    db.Database.EnsureCreated();
    if (!db.Productos.Any() && (app.Environment.IsDevelopment() || Environment.GetEnvironmentVariable("SEED_DEMO") == "1"))
    {
        db.Productos.AddRange(
            new Producto { Codigo = "TEC-01", Nombre = "Mouse gamer", Descripcion = "Mouse para computadora", PrecioCentavos = 29900, Existencia = 24 },
            new Producto { Codigo = "TEC-02", Nombre = "Teclado mecánico", Descripcion = "Teclado USB", PrecioCentavos = 89900, Existencia = 18 },
            new Producto { Codigo = "TEC-03", Nombre = "Audífonos", Descripcion = "Audífonos con micrófono", PrecioCentavos = 49900, Existencia = 30 },
            new Producto { Codigo = "TEC-04", Nombre = "Mousepad", Descripcion = "Tapete para escritorio", PrecioCentavos = 15900, Existencia = 50 },
            new Producto { Codigo = "TEC-05", Nombre = "Control USB", Descripcion = "Control de videojuegos", PrecioCentavos = 59900, Existencia = 15 },
            new Producto { Codigo = "TEC-06", Nombre = "Cable USB-C", Descripcion = "Cable de un metro", PrecioCentavos = 9900, Existencia = 60 });
        // Algunos artículos adicionales sirven para probar la paginación.
        string[] extras = { "Adaptador USB", "Hub USB", "Soporte laptop", "Webcam", "Bocina Bluetooth",
            "Micrófono", "Cargador rápido", "Cable HDMI", "Lámpara LED", "Memoria USB",
            "Tarjeta microSD", "Ventilador USB", "Base de monitor", "Control inalámbrico", "Funda laptop",
            "Audífonos Bluetooth", "Soporte celular", "Router", "Repetidor WiFi", "Cargador portátil",
            "Mochila laptop", "Limpiador de pantallas", "Protector teclado", "Lector de tarjetas",
            "Base de carga", "Cable Ethernet", "Concentrador HDMI", "Soporte de audífonos" };
        for (int i = 0; i < extras.Length; i++)
            db.Productos.Add(new Producto { Codigo = $"TEC-{i + 7:00}", Nombre = extras[i],
                Descripcion = "Artículo de tecnología", PrecioCentavos = 9900 + i * 2500, Existencia = 20 + i });
    }
    // Crea el primer administrador, también en Empleados.
    string? email = Environment.GetEnvironmentVariable("ADMIN_EMAIL")?.Trim().ToLowerInvariant();
    string? password = Environment.GetEnvironmentVariable("ADMIN_PASSWORD");
    if (!db.Usuarios.Any(u => u.Rol == "Administrador"))
    {
        if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)
            || password is null || password.Length < 8 || password.Length > 72)
            throw new InvalidOperationException("Configura ADMIN_EMAIL y ADMIN_PASSWORD (8 a 72 caracteres) para el primer arranque.");
        var (hash, salt) = Claves.Crear(password);
        var admin = new Usuario { Nombre = "Administrador", Correo = email, ClaveHash = hash,
            ClaveSalt = salt, Rol = "Administrador" };
        db.Usuarios.Add(admin);
        db.Empleados.Add(new Empleado { Usuario = admin });
    }
    foreach (var usuario in db.Usuarios.Where(u => u.Rol != "Cliente" && !db.Empleados.Any(e => e.UsuarioId == u.Id)).ToList())
        db.Empleados.Add(new Empleado { Usuario = usuario });
    db.SaveChanges();
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    ctx.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; " +
        "connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.Headers["Cache-Control"] = "no-store";
    await next();
});
app.UseExceptionHandler(error => error.Run(async ctx =>
{
    var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    bool conflicto = ex is DbUpdateException || ex is SqliteException { SqliteErrorCode: 5 or 6 or 19 };
    ctx.Response.StatusCode = conflicto ? 409 : 500;
    await ctx.Response.WriteAsJsonAsync(new { mensaje = conflicto
        ? "La operación coincide con otro cambio o un dato duplicado. Actualiza e intenta de nuevo."
        : "No se pudo completar la operación. Revisa el servidor." });
}));
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
// Protege las URL antes de servir el HTML.
app.Use(async (ctx, next) =>
{
    string ruta = (ctx.Request.Path.Value ?? "").TrimEnd('/').ToLowerInvariant();
    string[] roles = ruta switch {
        "/gestion.html" => new[] { "Administrador", "Empleado" },
        "/cuenta.html" => new[] { "Cliente" },
        _ => Array.Empty<string>()
    };
    if (roles.Length > 0)
    {
        ctx.Response.Headers["Cache-Control"] = "no-store";
        if (ctx.User.Identity?.IsAuthenticated != true) { ctx.Response.Redirect("/login.html"); return; }
        if (!roles.Any(ctx.User.IsInRole)) {
            ctx.Response.StatusCode = 403;
            await ctx.Response.WriteAsync("Acceso denegado. Tu cuenta no puede abrir esta pantalla.");
            return;
        }
    }
    await next();
});
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.Run();
