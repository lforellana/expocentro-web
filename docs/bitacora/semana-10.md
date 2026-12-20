**Manual de usuario**
- Manual por rol en `docs/manual.md`, en español: visitantes, inicio de sesión, solicitante (eventos internos y tickets), agente de área, responsable de área, Coordinación, Administración y preguntas frecuentes. Cada sección indica para quién es (línea «Para:»).
- 28 capturas de pantalla tomadas de la aplicación con datos de prueba (`wwwroot/images/manual/`). Los nombres de personas reales se cambiaron por nombres de ejemplo.
- El mismo manual se ve dentro de la app en `/ayuda` (menú **Ayuda** y pie de página). La página lee `docs/manual.md`, así que hay un solo texto que mantener. Muestra primero las secciones del rol de quien la abre: visitante, empleado, agente, responsable, Coordinación o Administración. «Ver el manual completo» muestra todas.
- El Markdown se convierte con Markdig sin permitir HTML, así que el archivo no puede inyectar scripts.
- 6 pruebas automatizadas nuevas: secciones y audiencias, rutas de las imágenes, HTML escapado, que cada captura citada exista y que cada enlace interno lleve a un título. 61 en total.

**Presentación del producto**
- Página única `/presentacion.html` para quien decide y para el usuario, con 8 secciones: problema, solución, funcionalidades, arquitectura, tecnologías, manual de uso resumido, cliente y autor.
- Autocontenida: un solo archivo HTML, estilos en línea, sin JavaScript ni CSS de terceros. Lleva 4 capturas como imágenes `data:` (JPEG comprimidas) y 2 diagramas SVG en línea (arquitectura y ciclo de una solicitud). Pesa unos 300 KB.
- Más de 1,400 palabras, responsiva (meta viewport; revisada a 1280 y 375 px sin desbordes), con enlaces a la app en vivo, al repositorio y al manual, y el token de propiedad.

**Cuentas de demostración**
- Tres cuentas ficticias, una por rol (`demo.solicitante`, `demo.coordinador` y `demo.admin` en `@expocentro.demo`), para que el docente pruebe la app sin una cuenta de la CCIC. Entran con correo y contraseña en `/login`.
- Vienen apagadas. Se encienden con variables del App Service (`Demo__Habilitado` y una contraseña de 12 caracteres o más por cuenta). Las contraseñas no están en el repositorio.
- Protecciones: comparación en tiempo constante, máximo 10 intentos cada 5 minutos por IP, inicio de sesión registrado en la auditoría, sin correos a las direcciones ficticias y sin permiso para modificar usuarios reales. Al cerrar sesión no se pasa por Microsoft.
- Con Entra ID, la sesión ahora se lee de la cookie y Microsoft solo se usa para iniciarla (esquema por defecto: cookies; challenge: OpenID Connect). Así una sola cookie sirve para los dos tipos de cuenta.
- 7 pruebas automatizadas nuevas: 68 en total.
