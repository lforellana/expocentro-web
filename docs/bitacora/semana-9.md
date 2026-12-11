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
