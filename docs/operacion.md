# Operación: registros, monitoreo de errores y disponibilidad

Cómo saber si la app está funcionando, dónde mirar cuando algo falla y qué hacer.

## Dónde corre

| Pieza | Recurso en Azure (grupo `rg-expocentro-dev`) | Notas |
|---|---|---|
| Aplicación | App Service `expocentro-web-dev` (Windows, .NET 10, Canada Central) | Plan **F1 (gratuito)**: sin «Always On», sin «Health check», sin SLA |
| Base de datos | PostgreSQL flexible `expocentro-pg-dev-lfo` (v18, Burstable B1ms) | Respaldos automáticos 7 días, sin respaldo geo-redundante ni alta disponibilidad |
| Inicio de sesión | Microsoft Entra ID (tenant de la CCIC) | Ver [entra-id.md](entra-id.md) |
| Correos | Microsoft Graph, buzón `eventos@` | Ver [notificaciones.md](notificaciones.md) |
| Despliegue | GitHub Actions al hacer merge a `main` | Workflow «Pruebas» + «Build and deploy» |

HTTPS: la app solo responde por HTTPS (`httpsOnly`), TLS 1.2 como mínimo y HSTS. Las cabeceras de seguridad están en [seguridad.md](seguridad.md).

## Registros (logs)

**Qué se registra.** La app usa el `ILogger` de ASP.NET Core. Nivel `Information` para la app y `Warning` para el framework (`appsettings.json`).

| Evento | Nivel | Categoría / mensaje |
|---|---|---|
| Error no controlado (pantalla «Algo falló de nuestro lado») | Error | `HomeController` · «Error no controlado en {Ruta} · seguimiento {Seguimiento} · usuario {UsuarioId}» |
| Falla al volver del inicio de sesión de Microsoft | Warning | `Expocentro.EntraId` |
| Correo que no se pudo enviar | Error | `CorreoBackgroundService` |
| Notificación de solicitud o ticket que no se pudo preparar | Error | `NotificacionService`, `TicketNotificacionService` |
| Notificaciones activadas sin remitente o sin secreto | Warning | al arrancar |

**Qué no se registra.** Contraseñas, tokens, el secreto de Entra ni el contenido de los archivos adjuntos. Los registros guardan el id de usuario, no el nombre ni el correo.

**Registros técnicos y auditoría.** Son dos cosas distintas:
- Los *registros* (este documento) sirven para encontrar fallas técnicas. Se pierden con el tiempo.
- La *auditoría* (tabla `RegistrosAuditoria`, pantalla Administración → Auditoría) guarda quién hizo qué en el negocio y no se puede borrar. Ver [auditoria.md](auditoria.md).

**Dónde verlos en Azure.** El proveedor `AddAzureWebAppDiagnostics()` (Program.cs) escribe en los registros de App Service. Hay que activarlos (vienen apagados):

```bash
# Activar registros de la app (nivel Warning) y del servidor web
az webapp log config -g rg-expocentro-dev -n expocentro-web-dev \
  --application-logging filesystem --level warning \
  --web-server-logging filesystem

# Ver en vivo
az webapp log tail -g rg-expocentro-dev -n expocentro-web-dev

# Descargar todo (zip con LogFiles/Application y LogFiles/http)
az webapp log download -g rg-expocentro-dev -n expocentro-web-dev --log-file registros.zip
```

También en el portal: App Service → Supervisión → **Registros de App Service** (activar) y **Secuencia de registro** (ver en vivo).

Limitación: en Windows el registro de la app en el sistema de archivos **se apaga solo después de 12 horas**. Sirve para investigar un problema, no para guardar historia. Para tener historia hay que usar Application Insights (ver «Pendiente»).

**En local** los registros salen en la consola de `dotnet run`.

## Monitoreo de errores

**Cuando un usuario ve un error:**
1. La pantalla de error muestra un **código de seguimiento** (por ejemplo `00-4bf92f…-01`).
2. Pedir ese código al usuario, con la hora aproximada y lo que estaba haciendo.
3. Buscar el código en los registros: la línea «Error no controlado… seguimiento {código}» trae la ruta, el usuario y la excepción completa.

**Códigos HTTP y lo que ve el usuario:**

| Código | Qué ve el usuario | Dónde se registra |
|---|---|---|
| 404 | Página propia «No encontramos esta página» con enlace para volver. También cuando alguien intenta ver un ticket o solicitud ajena (no se revela que existe) | Registro HTTP del servidor web |
| 400, 405 | Página propia «No pudimos completar la solicitud» (por ejemplo, un formulario vencido) | Registro HTTP |
| 403 | Pantalla «Acceso denegado» | Auditoría («Acceso denegado») y registro HTTP |
| 500 | Pantalla «Algo falló de nuestro lado» con código de seguimiento | Registro de la app (Error) |

**Revisión semanal (10 minutos):**
- Workflows de GitHub Actions en verde.
- Alertas de Dependabot y advertencias de paquetes vulnerables en el build.
- Auditoría: picos de «Acceso denegado» o de inicios de sesión fallidos.
- Si los registros estuvieron activos: líneas `Error`.
- Bandeja de entrada de `eventos@`: rebotes de correos de notificación.

## Disponibilidad

**Chequeo de salud: `GET /salud`.** Es público, no requiere sesión y no expone datos.
- `200 Healthy`: la app responde y se conecta a PostgreSQL.
- `503 Unhealthy`: la app responde pero no llega a la base de datos.
- Sin respuesta o error de conexión: la app está caída o el App Service está detenido.

```powershell
Invoke-WebRequest https://expocentro-web-dev-evbzhaerggg7h2g4.canadacentral-01.azurewebsites.net/salud
```

**Qué esperar del plan gratuito (F1):**
- **Arranque en frío:** sin «Always On», la app se duerme tras unos 20 minutos sin visitas. La primera visita después tarda varios segundos. Es normal en F1.
- **Cuota de CPU:** 60 minutos de CPU al día. Si se agota, Azure detiene la app hasta el día siguiente (error 403 «site stopped»).
- **Sin SLA, sin «Health check» automático y sin ranuras de despliegue.**
- Para producción se recomienda **Basic B1 o superior**: Always On, «Health check» apuntando a `/salud` y SLA de 99.95 %.

**Después de cada despliegue:**
1. Los dos workflows de GitHub Actions en verde.
2. `/salud` responde `Healthy`.
3. `/espacios` responde 200 y `/` redirige al inicio de sesión de Microsoft.
4. Las migraciones de base de datos se aplican **antes** del merge y deben ser compatibles con la versión anterior.

**Si la app no responde:**
1. `az webapp show -g rg-expocentro-dev -n expocentro-web-dev --query state`: si no dice `Running`, iniciarla con `az webapp start`.
2. Si `/salud` da 503: revisar que el servidor PostgreSQL esté en estado `Ready` y que las reglas de firewall permitan los servicios de Azure.
3. Revisar la cuota de CPU en el portal: App Service → Cuotas.
4. `az webapp restart -g rg-expocentro-dev -n expocentro-web-dev`.
5. Si el problema empezó con un despliegue: revertir el merge en GitHub (botón *Revert*) y dejar que el workflow vuelva a desplegar.

**Datos:**
- PostgreSQL guarda respaldos automáticos de los últimos **7 días**. Se puede restaurar a un punto en el tiempo desde el portal: servidor → Restaurar. Se crea un servidor nuevo.
- Los archivos adjuntos se guardan en la base de datos, así que entran en el mismo respaldo.

## Pendiente

- **Application Insights** (nivel gratuito, 5 GB al mes): guarda registros y excepciones con historia, y permite alertas por correo cuando aumentan los errores 5xx. Incluye una **prueba de disponibilidad** que consulta `/salud` cada 5 minutos desde varias regiones. Hoy no está creado.
- **Alerta de métrica «Http 5xx»** en el App Service, si no se usa Application Insights.
- **Rotar el secreto de Entra ID** antes de producción ([entra-id.md](entra-id.md)).
- **Subir de plan** (B1) al pasar a producción.
