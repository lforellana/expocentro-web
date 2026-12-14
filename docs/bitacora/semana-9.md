- Revisión de accesibilidad básica de las pantallas principales (23 pantallas: inicio, calendario, solicitudes de eventos, coordinación, eventos externos, tickets, bandeja de tickets, administración y páginas públicas), recorridas en el navegador con un teléfono de 360 px de ancho, con teclado y con medición automática de contraste, etiquetas y desbordes.

**Contraste (WCAG, mínimo 4.5 a 1 para texto normal)**
- Contador naranja del menú (solicitudes y tickets por atender): blanco sobre naranja daba 2.35:1. Corregido con un naranja oscuro: 5.43:1.
- Títulos de sección del menú lateral («Solicitudes», «Mi área»…): 4.40:1. Corregido: 6.12:1.
- El resto de la paleta ya cumplía: texto gris 4.6–5.0:1, estados 4.5–7.3:1, botones y enlaces 5.6–6.0:1.

**Etiquetas en cada campo**
- Solicitar cotización: las etiquetas no estaban asociadas a su campo (al hacer clic en la etiqueta no pasaba nada y un lector de pantalla no las leía). Corregido, y se agregó autocompletado de nombre, empresa, correo y teléfono.
- Detalle del ticket: el comentario para confirmar o reabrir y el comentario al cambiar de estado solo tenían un texto de ejemplo que desaparecía al escribir. Ahora tienen etiqueta visible («Comentario (obligatorio para reabrir)», «Comentario para el solicitante»).
- Selector de archivos (solicitudes y tickets) y buscador de usuarios: se les dio nombre accesible.
- Botones que eran solo un ícono (eliminar archivo, subir archivo, filtrar, limpiar filtros, cerrar sesión, responsable y quitar agente): ahora dicen qué hacen y sobre qué (por ejemplo «Eliminar» más el nombre del archivo, o «Quitar a» más el nombre del agente).

**Uso con teclado y foco visible**
- Foco visible en toda la app: contorno azul de 3 px al navegar con teclado (ámbar sobre el menú oscuro). Antes el foco de los enlaces del menú casi no se veía y el de los campos era muy tenue.
- Enlace «Saltar al contenido» al inicio de cada página, para no recorrer todo el menú con Tab.
- Menú en el teléfono: cerrado, sus enlaces seguían recibiendo el foco aunque no se veían. Ahora queda fuera del orden de tabulación; al abrirlo el foco entra al menú, Escape lo cierra y devuelve el foco al botón, y el botón anuncia si está abierto o cerrado.
- Las tablas de Inicio, Mis tickets y Bandeja de tickets solo se podían abrir con clic del mouse. Ahora el nombre del evento o del ticket es un enlace real.
- Calendario: las flechas de «anterior» y «siguiente» salían como cuadros vacíos porque la política de seguridad (CSP) bloquea la fuente de íconos del calendario. Ahora son flechas de texto con nombre «Anterior» y «Siguiente».

**Textos alternativos**
- Se revisaron todas las imágenes: el logo tiene texto alternativo; el símbolo de la barra superior y las iniciales del usuario son decorativos y se ocultan al lector de pantalla. Las fotos de fondo de la bienvenida son decorativas. Sin cambios necesarios.

**Teléfono de 360 px sin desplazamiento horizontal**
- 22 de 23 pantallas ya cumplían (las tablas se desplazan dentro de su recuadro, no la página).
- Cómo llegar se salía 8 px a la derecha por el espacio entre columnas. Corregido.
- Detalle del ticket: el título «Descripción» se encimaba con el autor y la fecha. Ahora la cabecera de las tarjetas pasa a dos líneas cuando no cabe.

**Revisión con los 5 principios**
- Visibilidad del estado: cada solicitud y ticket muestra su estado con color, ícono y texto (no solo color); la disponibilidad del salón se anuncia en vivo al lector de pantalla. Sin cambios.
- Consistencia: todas las filas de tabla ahora funcionan igual (clic o Tab + Enter), y el calendario muestra sus controles igual que el resto de botones.
- Prevención de errores: se mantienen las confirmaciones antes de cancelar o eliminar; el comentario obligatorio para reabrir ahora se dice en la etiqueta y no solo en el texto de ejemplo.
- Reconocer antes que recordar: etiquetas visibles en lugar de textos de ejemplo que se borran al escribir.
- Retroalimentación: pendiente, el formulario de Solicitar cotización todavía no envía la información a nadie (es una maqueta); hay que conectarlo o avisar al visitante.

- Verificación: medición automática en Edge (sin desbordes, sin campos sin etiqueta, sin botones sin nombre en todas las pantallas revisadas) y 48 pruebas automatizadas superadas.

**Aplicación instalable (PWA)**
- HTTPS: la app solo responde por HTTPS, con TLS 1.2 como mínimo y HSTS (ya estaba).
- Manifest (`manifest.webmanifest`) con nombre, nombre corto, íconos de 192 y 512 px (y uno «maskable» para Android), `start_url`, `display: standalone` y color del tema; enlazado desde todas las páginas. Incluye accesos directos a Mis tickets, Calendario y Nueva solicitud.
- Ícono para iPhone: `apple-touch-icon` de 180 px.
- Service worker con estrategia clara: la cáscara (estilos, scripts, logos, página sin conexión) se guarda al instalar; las páginas públicas piden red primero y guardan una copia; las pantallas con datos del usuario (solicitudes, tickets, calendario) van siempre a la red y no se guardan en el dispositivo. Al cerrar sesión se borran las páginas guardadas.
- Pantalla sin conexión: si no hay señal la app abre una página propia que explica qué se puede hacer (ver Espacios, Servicios y Cómo llegar ya visitados) y qué necesita conexión, en lugar del error del navegador.
- Verificado en Edge: manifest sin errores, service worker activo, «instalable» sin observaciones, y modo sin conexión probado.

**Presentación en buscadores y al compartir**
- `<title>` con el nombre de la app y `<html lang="es">` (ya estaban).
- Favicon propio: se reemplazó el `favicon.ico` de la plantilla por el símbolo de Expocentro (16, 32 y 48 px).
- Meta description en todas las páginas (una general y una propia en Espacios, Servicios, Cómo llegar y Solicitar cotización).
- Open Graph: `og:title`, `og:description` y `og:image` (imagen de 1200 × 630 con el logo y la foto de Expocentro) para la tarjeta al compartir el enlace.
- `robots.txt`: solo las páginas públicas se pueden recorrer; solicitudes, tickets y administración quedan fuera.
- Página 404 propia con el diseño de la app y enlace para volver (también para errores 400/405); la pantalla de error 500 se tradujo y muestra un código de seguimiento.

**Operación**
- Nuevo documento `docs/operacion.md`: dónde corre la app, qué se registra, cómo ver los registros en Azure, cómo seguir un error a partir del código de seguimiento, chequeo de disponibilidad y qué hacer si la app no responde.
- Chequeo de salud en `/salud` (app y base de datos).
- Los registros de la app ahora llegan a los registros de Azure App Service; el error no controlado se registra con su código de seguimiento.

**Reportes del negocio**
- Nueva pantalla Reportes con filtro por fechas (atajos: últimos 30 días, este mes, mes anterior, este año).
- Solicitudes de eventos: métrica clave «tasa de aprobación», embudo Creadas → Enviadas → Revisadas → Aprobadas, respuesta promedio de Coordinación y eventos confirmados por salón.
- Tickets: métrica clave «resueltos a tiempo» (dentro de la fecha límite de su prioridad), embudo Creados → Atendidos → Resueltos → Cerrados y resumen por área.
- Exportación a CSV que abre directo en Excel (resumen y detalle), sin correos ni teléfonos, con protección contra fórmulas y registrada en la auditoría.
- Permisos: eventos para Coordinación y Administrador; tickets para el Administrador y para el responsable de cada área (solo la suya). Matriz de permisos actualizada.
- Política de privacidad propia (`/privacidad`, enlazada en el pie de página): la app no usa analítica de terceros ni cookies de seguimiento.
- 5 pruebas automatizadas nuevas (embudo, métrica clave, período y CSV): 53 en total.

**Endpoint de salud y monitoreo de disponibilidad**
- `GET /api/salud`: público, sin sesión y sin caché. Responde JSON `{"ok":true,...}` con 200 si la app y la base de datos responden, y 503 con `"ok":false` si no. Tiempo máximo de 10 s (la primera conexión tras un arranque en frío tarda unos 4 s) y sin detalles del error. `/salud` queda como alias.
- Workflow «Disponibilidad» en GitHub Actions: visita `/api/salud` cada 15 minutos, con 3 reintentos por el arranque en frío del plan F1. Si falla, GitHub avisa por correo.
- 2 pruebas automatizadas nuevas (respuesta sana y con falla, sin filtrar el error): 55 en total.

**Página de inicio pública**
- La dirección principal (`/`) llevaba a los visitantes sin sesión directo al inicio de sesión de Microsoft, así que los buscadores, las tarjetas al compartir y el validador veían la página de Microsoft: sin meta description, sin Open Graph y sin manifest. Ahora, sin sesión, `/` muestra una bienvenida pública de Expocentro, con enlaces a Espacios, Servicios, Cómo llegar y Cotización y un botón para iniciar sesión. Con sesión sigue mostrando el panel del empleado.
- Página de inicio de sesión propia en `/login`: explica el acceso con la cuenta de Microsoft de la CCIC (OAuth 2.0 / OpenID Connect con Microsoft Entra ID; la app nunca ve la contraseña) y tiene el botón «Iniciar sesión con Microsoft». Los enlaces «Iniciar sesión» del sitio llevan ahí.
- Código de verificación del curso publicado en `/verificacion.txt` y en la etiqueta `<meta name="verificacion">`.
