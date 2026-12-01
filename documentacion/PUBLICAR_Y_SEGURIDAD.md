# Publicación real: pendiente del hosting y dominio del equipo

El código y las pruebas locales están terminados. Estos pasos requieren una cuenta/servidor externo y un dominio comprado; no se han ejecutado ni contratado servicios. Un dominio gratuito del proveedor no demuestra por sí mismo el requisito de **adquirir** un dominio.

## Ruta preparada: VPS Linux con Nginx

1. El responsable elige el hosting y verifica su costo antes de contratar. Debe permitir ASP.NET Core 10, almacenamiento persistente y acceso de administración.
2. Instala en el servidor el runtime ASP.NET Core 10, Nginx y Certbot con el plugin de Nginx siguiendo su documentación oficial. En tu computadora ejecuta:
   `dotnet publish TiendaWeb2/TiendaWeb2.csproj -c Release -o publicar`.
3. Crea el usuario de servicio `web2`. Copia el contenido de `publicar` a `/var/www/web2`. Crea `/var/lib/web2` y permite escritura solo al usuario de servicio. El código publicado puede ser de lectura para ese usuario.
4. Copia `despliegue/web2.env.example` a `/etc/web2.env`; reemplaza **todos** los valores de ejemplo por datos elegidos por el responsable. Usa secretos distintos y aleatorios; `openssl rand -hex 32` genera uno. Protege el archivo con permisos `600` y propietario `root`. Nunca lo subas a GitHub.
5. Copia `despliegue/web2.service` a `/etc/systemd/system/web2.service`. Verifica que `dotnet` esté en `/usr/bin/dotnet`. Ejecuta `sudo systemctl daemon-reload` y `sudo systemctl enable --now web2`. Consulta fallos con `sudo journalctl -u web2 -n 80` sin compartir secretos.
6. Compra o utiliza el dominio **propio del equipo**; crea el registro DNS A de la tienda apuntando a la IP pública del VPS. No inventes ni copies la IP de un ejemplo.
7. Copia `despliegue/nginx.conf.example` a la configuración de sitios de Nginx y cambia `tienda.tu-dominio.example` por el nombre real. Activa el sitio, ejecuta `sudo nginx -t` y recarga Nginx. Abre solo 80/443 para la web; la aplicación escucha en `127.0.0.1:5187`.
8. Con el DNS resuelto, ejecuta `sudo certbot --nginx -d TU_DOMINIO_REAL` y elige redirección HTTPS. Verifica `sudo certbot renew --dry-run` y su temporizador de renovación.
9. Abre `https://TU_DOMINIO_REAL`, registra una cuenta de prueba y repite la demostración. Comprueba certificado válido, cookie `Secure`, URL privada bloqueada, cliente sin permisos administrativos, API Key y ventas.
10. Haz copia segura de la base y de la clave JWT. Para copiar SQLite de forma sencilla, detén el servicio, copia la base a un respaldo protegido y reinicia; no publiques ese respaldo.

La aplicación reconoce `X-Forwarded-Proto` y `X-Forwarded-For` del proxy local. Si cambias de arquitectura, configura `TRUSTED_PROXY_IP` con la IP real del proxy autorizado y limita el acceso al puerto interno. No confíes en cualquier cabecera enviada desde Internet.

En producción, `JWT_SECRET` es obligatorio y no se genera una clave de desarrollo. El catálogo inicia vacío salvo que se configure `SEED_DEMO=1`. Define `ADMIN_EMAIL` y `ADMIN_PASSWORD` para crear el primer administrador. Tras crearlo puedes retirar esas variables; no sirven para restablecer contraseñas.

## Si utilizan Azure

Publica la aplicación .NET en App Service; configura variables de entorno y una ruta **persistente** para `DB_PATH`. No guardes SQLite en un sistema de archivos temporal ni escales este diseño a varias instancias. Revisa las cabeceras del proxy, enlaza un dominio del equipo y configura el certificado TLS. El portal y el plan elegido determinan el costo y las opciones disponibles. No se proporciona una URL publicada porque no hay una cuenta de hosting configurada.

## Evidencias que todavía faltan

- URL pública accesible desde otro dispositivo.
- Dominio propio adquirido/configurado y certificado válido.
- Pruebas de login, roles, ventas y persistencia después de reiniciar el hosting.

## Fuentes

- Microsoft: https://learn.microsoft.com/aspnet/core/host-and-deploy/linux-nginx?view=aspnetcore-10.0
- Microsoft: https://learn.microsoft.com/azure/app-service/tutorial-secure-domain-certificate
- Certbot: https://certbot.eff.org/instructions
