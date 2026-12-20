# Revisión de seguridad

Revisión del código de expocentro-web y del ambiente de Azure (App Service *expocentro-web-dev*)
frente a cinco amenazas comunes de OWASP. Fecha: diciembre 2026.

| Amenaza | Estado |
|---|---|
| 1. Control de acceso roto | ✅ Bien cubierto |
| 2. Inyección | ✅ Bien cubierto |
| 3. Datos sensibles expuestos | ⚠️ Una acción pendiente |
| 4. Configuración insegura | ✅ Cabeceras de seguridad agregadas |
| 5. Componentes vulnerables | ⚠️ Sin fallas conocidas; `integrity` agregado; falta automatizar (Dependabot) |

## 1. Control de acceso roto

**Hallazgo: protegido.**

- Todas las páginas exigen inicio de sesión por defecto (filtro global en `Program.cs`). Las únicas
  páginas públicas son las informativas (inicio, espacios, servicios, cómo llegar, cotización) y las de
  la cuenta (entrar, error de inicio, acceso denegado).
- Los permisos se validan **en el servidor**, no solo en el menú: *Coordinación* y *Eventos externos*
  exigen rol Coordinador o Administrador; *Usuarios* y *Salones* exigen Administrador.
- **Cambiar el número en la URL no da acceso a datos ajenos.** En *Mis solicitudes*, todas las
  consultas filtran por el usuario conectado (`MisSolicitudes()`), y editar exige además que la solicitud
  esté en Borrador. Si un solicitante abre `/Solicitudes/Details/15` y la solicitud no es suya, recibe
  "no encontrado".
- Todos los formularios POST validan el token antifalsificación (CSRF), y las redirecciones después
  del inicio de sesión solo aceptan URLs locales (no hay redirección abierta).
- El acceso de prueba sin Entra ID solo funciona si Entra ID **no** está configurado; en Azure está
  desactivado.
- **Cuentas de demostración** (una por rol, para evaluar la app sin cuenta de la CCIC): apagadas por
  defecto. Se encienden con `Demo__Habilitado=true` y una contraseña de al menos 12 caracteres por
  cuenta en la configuración del App Service; las contraseñas nunca están en el repositorio. Se
  comparan en tiempo constante, hay un máximo de 10 intentos cada 5 minutos por IP, cada inicio de
  sesión queda en la auditoría, sus correos son ficticios (`@expocentro.demo`) y no reciben
  notificaciones, y una cuenta demo no puede modificar usuarios reales. Para apagarlas: quitar
  `Demo__Habilitado` o desactivar la cuenta en *Usuarios*.

**Observaciones menores:**

- El calendario muestra a todos los usuarios el nombre y el salón de todos los eventos. Es intencional
  (consultar disponibilidad), pero conviene confirmarlo con la CCIC si hay eventos confidenciales.
- Cualquier empleado del tenant de la CCIC puede entrar como Solicitante. Si se quiere limitar a
  ciertas personas, activar *Assignment required* en la aplicación empresarial de Entra ID.

## 2. Inyección

**Hallazgo: protegido.**

- **SQL:** todo el acceso a datos usa Entity Framework Core con consultas LINQ parametrizadas. No hay
  SQL armado con texto (`FromSqlRaw`, `ExecuteSqlRaw`). La búsqueda de la bandeja usa `ILike` con
  parámetros.
- **Scripts (XSS):** las vistas Razor codifican todo lo que muestran y no se usa `Html.Raw`. En
  JavaScript, los datos que vienen del servidor (nombres de eventos y salones) pasan por la función
  `escapar()` antes de insertarse en la página.
- **Correos:** el contenido de las notificaciones (nombre del evento, comentarios, motivos) se codifica
  con `HtmlEncoder` antes de armar el HTML.

## 3. Datos sensibles expuestos

**Hallazgo: bien en general; una acción pendiente.**

- No hay contraseñas en el sistema: el inicio de sesión lo hace Microsoft Entra ID.
- No hay secretos en el repositorio ni en su historial de git. El secreto de cliente y la cadena de
  conexión están solo en la configuración del App Service; en desarrollo se usan *user-secrets*.
- Todo el tráfico va por HTTPS: HTTP redirige a HTTPS (301) y se envía la cabecera HSTS. La conexión
  a PostgreSQL usa SSL y el firewall solo permite IPs autorizadas.
- El envío de correos está limitado al buzón `eventos@ccichonduras.org` (RBAC de Exchange), así que
  si el secreto se filtrara no serviría para enviar correo desde otros buzones.
- Los archivos adjuntos de una solicitud se guardan en la base de datos, no en una carpeta pública,
  así que no tienen URL directa. Solo se descargan por `/Adjuntos/Descargar/{id}`, que comprueba que
  quien pide sea el solicitante o Coordinación. Si no, responde 404, igual que si el archivo no
  existiera. Se descargan siempre como adjunto (`Content-Disposition: attachment`), nunca se abren
  dentro del sitio.
- La validación de los archivos subidos está en `expocentro-web/Services/ValidadorArchivos.cs` y se
  hace en el servidor, sin confiar en lo que diga el navegador:
  - Tamaño máximo de 5 MB (`tamano > TamanoMaximoBytes`, con `TamanoMaximoBytes = 5 * 1024 * 1024`).
    Además, el límite de la petición es de 10 MB y la base tiene un `CHECK` sobre `TamanoBytes`.
  - Solo se aceptan las extensiones `.pdf`, `.png`, `.jpg` y `.jpeg`.
  - Los primeros bytes del archivo deben coincidir con la extensión (`%PDF-`, la firma de PNG o la de
    JPEG). Por eso un `.exe` renombrado a `.pdf` se rechaza.
  - Al nombre del archivo se le quitan la ruta y los caracteres peligrosos (`../../x.pdf` queda
    como `x.pdf`).
  - Se permiten como máximo 5 archivos por solicitud, y un archivo duplicado (mismo SHA-256) se
    rechaza.

**Acción pendiente:** rotar el secreto de cliente de Entra ID antes de producción, porque su valor se
compartió fuera de Azure durante la configuración. También anotar su fecha de vencimiento: al vencer,
los correos dejan de salir.

## 4. Configuración insegura

**Hallazgo: errores bien manejados; faltan cabeceras de seguridad.**

- Fuera de desarrollo, los errores muestran una página genérica (`/Home/Error`) sin detalles internos.
  Los errores de inicio de sesión llevan a una pantalla amigable y el detalle queda solo en el log.
- Los paneles de administración (*Usuarios*, *Salones*) exigen el rol Administrador.
- Los usuarios nuevos entran con el rol mínimo (Solicitante), y la sincronización con Entra ID solo
  sube roles, nunca los asigna por defecto.

**Faltan:** la respuesta del sitio en Azure no incluye estas cabeceras de seguridad:

| Cabecera | Para qué sirve |
|---|---|
| `X-Content-Type-Options: nosniff` | Evita que el navegador interprete archivos con otro tipo |
| `X-Frame-Options: DENY` (o `frame-ancestors` en CSP) | Evita que el sitio se cargue dentro de otro (clickjacking) |
| `Referrer-Policy: strict-origin-when-cross-origin` | No filtra rutas internas a otros sitios |
| `Content-Security-Policy` | Limita de dónde se cargan scripts y estilos |

Además, las cabeceras `Server` y `X-Powered-By` revelan la tecnología del servidor.

**Corrección:** el middleware `Seguridad/CabecerasSeguridad.cs` agrega las cuatro cabeceras (más
`Permissions-Policy`). La CSP solo permite scripts propios, de jsDelivr y los scripts en línea que llevan el
*nonce* de la petición. `Server` se quita en Kestrel (`Program.cs`) y en IIS/Azure (`web.config`), junto con
`X-Powered-By`.

## 5. Componentes vulnerables

**Hallazgo: sin fallas conocidas.**

- `dotnet list package --vulnerable --include-transitive`: **ningún paquete vulnerable**.
- Hay actualizaciones disponibles: Azure.Identity 1.17.2 → 1.21.0 (recomendada), y EF Core / Npgsql
  10 → 11 (versión mayor; planificar, no es urgente).
- Las librerías del navegador están en versiones sin fallas conocidas: Bootstrap 5.3.3,
  jQuery 3.7.1.

**Recomendaciones:**

- FullCalendar y Bootstrap Icons se cargan desde un CDN (jsDelivr) **sin** atributo `integrity`. Si el
  CDN se comprometiera, se ejecutaría código ajeno en la app. **Corregido:** ahora llevan `integrity`
  (SHA-384) y `crossorigin`; si el archivo del CDN cambia, el navegador no lo ejecuta. Al actualizar la
  versión de estas librerías hay que recalcular el hash.
- Activar **Dependabot** en GitHub (`.github/dependabot.yml`) para recibir avisos y PRs automáticos
  cuando un paquete NuGet o una acción de GitHub tenga una falla publicada.

## Resumen de acciones

| Prioridad | Acción |
|---|---|
| Alta | Rotar el secreto de cliente de Entra ID |
| ~~Media~~ | ~~Agregar cabeceras de seguridad y quitar `Server` / `X-Powered-By`~~ ✅ Corregido |
| ~~Media~~ | ~~Agregar `integrity` a los scripts del CDN~~ ✅ Corregido |
| Baja | Activar Dependabot y actualizar Azure.Identity |
| Baja | Decidir si se activa *Assignment required* en Entra ID |
