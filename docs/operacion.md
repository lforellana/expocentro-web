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

**Endpoint de salud: `GET /api/salud`** (`/salud` es un alias con la misma respuesta).

```
GET https://expocentro-web-dev-evbzhaerggg7h2g4.canadacentral-01.azurewebsites.net/api/salud

200 OK
Content-Type: application/json; charset=utf-8
Cache-Control: no-store, no-cache

{"ok":true,"estado":"ok","baseDatos":"ok","duracionMs":3,"hora":"2026-12-12T00:34:29+00:00"}
```

| Respuesta | Significa |
|---|---|
| `200` con `"ok":true` | La app responde y PostgreSQL contesta |
| `503` con `"ok":false, "baseDatos":"falla"` | La app responde pero no llega a la base de datos |
| Sin respuesta, tiempo agotado o 403 «site stopped» | La app está caída, detenida o sin cuota de CPU |

Cómo está hecho:
- **Público y liviano:** sin sesión (no pasa por el filtro de autorización), sin datos de nadie y sin caché.
- **Un solo chequeo a la base:** abre una conexión a PostgreSQL (`Database.CanConnectAsync`), sin consultas a tablas. Si tarda más de **10 segundos**, se da por fallido. Después de un arranque en frío del plan F1, la primera conexión tarda unos 4 s; las siguientes, milisegundos.
- **Siempre la misma forma de JSON.** Nunca incluye el mensaje de error, el nombre del servidor ni la cadena de conexión: el detalle queda solo en los registros.
- El código está en `Services/SaludBaseDatos.cs` (chequeo y respuesta) y `Program.cs`. Se prueba en `SaludTests`.
- La app tiene API propia, así que no hace falta un archivo estático tipo `/salud.json`. Este endpoint prueba algo más que «el sitio está publicado»: también que la app arrancó y llega a la base.

**Monitoreo de disponibilidad: workflow «Disponibilidad»** (`.github/workflows/disponibilidad.yml`).
- GitHub Actions visita `/api/salud` **cada 15 minutos**. También se puede lanzar a mano: Actions → Disponibilidad → *Run workflow*.
- Da la app por disponible con un código 2xx y `"ok":true` en el cuerpo.
- Si falla, reintenta 3 veces, con 20 segundos entre intentos y hasta 60 segundos de espera cada uno, porque el plan F1 se duerme y el primer acceso puede tardar. Si los tres fallan, el workflow termina en **error**.
- **Aviso por correo:** GitHub envía un correo cuando falla un workflow programado. Se configura en GitHub → Settings → Notifications → **Actions**: activar «Send notifications for failed workflows only». El aviso llega a quien hizo el último cambio en la programación (`cron`) del workflow.
- **Historial:** en Actions → Disponibilidad se ven todas las corridas; cada una deja en el resumen el JSON recibido.
- **Costo:** ninguno, porque el repositorio es público y los minutos de Actions son gratis.

Limitaciones del monitoreo con GitHub Actions:
- Las ejecuciones programadas pueden retrasarse algunos minutos cuando GitHub tiene mucha carga.
- GitHub **desactiva** los workflows programados después de 60 días sin actividad en el repositorio. Si eso pasa, se reactiva en Actions → Disponibilidad → *Enable workflow*.
- Cada visita despierta la app, así que en F1 consume un poco de la cuota diaria de CPU.
- Visita desde los servidores de GitHub, no desde Honduras. Si la red de la CCIC no llega a Azure, este monitoreo no lo detecta.
- Para producción conviene sumar un monitor externo con alertas inmediatas. Dos opciones:
  - **Application Insights**, con una prueba de disponibilidad estándar (ver «Pendiente»).
  - Un servicio gratuito como **UptimeRobot** o **Better Stack**: monitor HTTP(s) a `/api/salud` cada 5 minutos, con la palabra clave `"ok":true`.

**Revisión manual:**

```powershell
Invoke-RestMethod https://expocentro-web-dev-evbzhaerggg7h2g4.canadacentral-01.azurewebsites.net/api/salud
```

**Qué esperar del plan gratuito (F1):**
- **Arranque en frío:** sin «Always On», la app se duerme tras unos 20 minutos sin visitas. La primera visita después tarda varios segundos. Es normal en F1.
- **Cuota de CPU:** 60 minutos de CPU al día. Si se agota, Azure detiene la app hasta el día siguiente (error 403 «site stopped»).
- **Sin SLA, sin «Health check» automático y sin ranuras de despliegue.**
- Para producción se recomienda **Basic B1 o superior**: Always On, «Health check» apuntando a `/api/salud` y SLA de 99.95 %.

**Después de cada despliegue:**
1. Los dos workflows de GitHub Actions en verde.
2. `/api/salud` responde `{"ok":true,...}`.
3. `/espacios` responde 200 y `/` redirige al inicio de sesión de Microsoft.
4. Las migraciones de base de datos se aplican **antes** del merge y deben ser compatibles con la versión anterior.

**Si la app no responde:**
1. `az webapp show -g rg-expocentro-dev -n expocentro-web-dev --query state`: si no dice `Running`, iniciarla con `az webapp start`.
2. Si `/api/salud` da 503 (`"baseDatos":"falla"`): revisar que el servidor PostgreSQL esté en estado `Ready` y que las reglas de firewall permitan los servicios de Azure.
3. Revisar la cuota de CPU en el portal: App Service → Cuotas.
4. `az webapp restart -g rg-expocentro-dev -n expocentro-web-dev`.
5. Si el problema empezó con un despliegue: revertir el merge en GitHub (botón *Revert*) y dejar que el workflow vuelva a desplegar.

**Datos:**
- PostgreSQL guarda respaldos automáticos de los últimos **7 días**. Se puede restaurar a un punto en el tiempo desde el portal: servidor → Restaurar. Se crea un servidor nuevo.
- Los archivos adjuntos se guardan en la base de datos, así que entran en el mismo respaldo.

## Cuentas de demostración

Tres cuentas ficticias, una por rol, para que alguien externo (por ejemplo, el docente del curso)
use la app sin una cuenta de Microsoft de la CCIC. Entran por el formulario *Cuentas de
demostración* de `/login`, que solo aparece cuando están encendidas.

| Correo | Rol |
|---|---|
| `demo.solicitante@expocentro.demo` | Solicitante |
| `demo.coordinador@expocentro.demo` | Coordinador |
| `demo.admin@expocentro.demo` | Administrador |

**Encender:** en Azure Portal → App Service → *Variables de entorno*, agregar:

| Nombre | Valor |
|---|---|
| `Demo__Habilitado` | `true` |
| `Demo__ClaveSolicitante` | contraseña de al menos 12 caracteres |
| `Demo__ClaveCoordinador` | otra contraseña |
| `Demo__ClaveAdministrador` | otra contraseña |

Las contraseñas solo se guardan ahí y en la entrega del curso, **nunca en el repositorio**. Una
cuenta sin contraseña (o con menos de 12 caracteres) queda apagada.

**Apagar:** borrar `Demo__Habilitado` (o ponerlo en `false`). Para cortar una sola cuenta sin
reiniciar la app, desactivarla en *Administración → Usuarios*.

**Qué pueden hacer:** lo mismo que su rol, con tres límites: no pueden modificar usuarios reales,
no reciben correos (sus direcciones son ficticias) y cerrar sesión no pasa por Microsoft. Lo que
hagan (solicitudes, aprobaciones, tickets) se guarda en la base de datos como cualquier otro dato,
con su nombre en la auditoría.

## Métricas y reportes del negocio

Pantalla **Reportes** (`/Reportes`). Muestra la métrica clave y el embudo principal del período elegido y permite exportarlos.

**Quién ve qué** (también en [permisos.md](permisos.md)):

| Reporte | Lo ven | Alcance |
|---|---|---|
| Solicitudes de eventos | Coordinación y Administrador | Todas las solicitudes |
| Tickets | Administrador | Todas las áreas (con filtro por área) |
| Tickets | Responsable de un área | Solo su área. Si pide otra área en la URL, se ignora |

Cualquier otro usuario recibe «Acceso denegado». El enlace aparece en el menú una sola vez, en la sección del rol más alto: Administración, Coordinación o Mi área.

**Filtro por fechas.** Usa «Desde» y «Hasta», con ambos días incluidos y en hora de Honduras. Por defecto toma los últimos 30 días. Tiene atajos: últimos 30 días, este mes, mes anterior y este año. Cuenta las solicitudes y tickets **creados** en el período.

**Solicitudes de eventos**
- **Métrica clave: tasa de aprobación** = aprobadas ÷ (aprobadas + rechazadas), solo de eventos internos.
- **Embudo:** Creadas → Enviadas → Revisadas (Coordinación la tomó o ya decidió) → Aprobadas. Cada etapa muestra la cantidad y el porcentaje respecto a la etapa anterior. Se calcula con el historial de estados, así que una solicitud aprobada y luego cancelada cuenta como aprobada en el embudo.
- Además: respuesta promedio de Coordinación (horas del envío a la decisión), personas en eventos confirmados, eventos externos registrados y eventos confirmados por salón.
- Los eventos externos no entran en el embudo porque Coordinación los registra ya confirmados. Sí cuentan en la ocupación por salón.

**Tickets**
- **Métrica clave: resueltos a tiempo** = tickets resueltos antes de su fecha límite ÷ tickets resueltos. La fecha límite depende de la prioridad: Urgente 2 h, Alta 8 h, Media 24 h, Baja 72 h.
- **Embudo:** Creados → Atendidos (un agente lo tomó o fue asignado) → Resueltos → Cerrados.
- Además: tiempo promedio hasta resolver, abiertos fuera de tiempo hoy, cancelados y una tabla por área.

**Exportación (CSV para Excel)**
- Cada reporte tiene dos botones:
  - **Exportar resumen:** indicadores, embudo y tabla por salón o por área.
  - **Exportar detalle:** una fila por solicitud o ticket.
- El archivo es CSV en UTF-8 con BOM, separado por comas. Excel lo abre con doble clic, con tildes y ñ. Las fechas van en formato `aaaa-mm-dd hh:mm`, hora de Honduras.
- **Minimización de datos:** el detalle no incluye correos ni teléfonos. Los tickets van sin título, descripción ni nombre del solicitante; solo departamento, categoría y quién lo atiende.
- **Protección:** un texto que empieza con `=`, `+`, `-` o `@` se exporta con un apóstrofo adelante, para que Excel no lo ejecute como fórmula (inyección CSV).
- **Auditoría:** cada exportación queda en la bitácora: «Reporte exportado», con el período, el número de filas y el nombre del archivo. Se puede filtrar por el tipo «Reportes».

**Analítica de uso.** La app **no usa herramientas de analítica** (Google Analytics, Clarity, etc.) ni cookies de seguimiento, y no envía datos de uso a terceros. Las métricas se calculan con los datos propios del sistema y se muestran como totales. Así lo dice la [política de privacidad](../expocentro-web/Views/Home/Privacy.cshtml) (`/privacidad`, enlazada en el pie de página). Si en el futuro se agrega una herramienta de analítica, hay que:
1. Actualizar la política de privacidad antes de activarla.
2. Configurarla sin datos personales: sin nombre, correo, id de usuario ni texto de formularios; con IP anonimizada; y sin registrar las URL con ids de solicitudes o tickets.
3. Agregar su dominio a la CSP (`Seguridad/CabecerasSeguridad.cs`).

Los cálculos están en `Services/Reportes/ReporteCalculos.cs` y se prueban en `ReportesTests`.

## Pendiente

- **Application Insights** (nivel gratuito, 5 GB al mes): guarda registros y excepciones con historia, y permite alertas por correo cuando aumentan los errores 5xx. Incluye una **prueba de disponibilidad** que consulta `/api/salud` cada 5 minutos desde varias regiones, con alertas inmediatas; complementa el workflow «Disponibilidad». Hoy no está creado.
- **Alerta de métrica «Http 5xx»** en el App Service, si no se usa Application Insights.
- **Rotar el secreto de Entra ID** antes de producción ([entra-id.md](entra-id.md)).
- **Subir de plan** (B1) al pasar a producción.
