**Manual de usuario**
- Manual por rol en `docs/manual.md`, en español: visitantes, inicio de sesión, solicitante (eventos internos y tickets), agente de área, responsable de área, Coordinación, Administración y preguntas frecuentes. Cada sección indica para quién es (línea «Para:»).
- 28 capturas de pantalla tomadas de la aplicación con datos de prueba (`wwwroot/images/manual/`). Los nombres de personas reales se cambiaron por nombres de ejemplo.
- El mismo manual se ve dentro de la app en `/ayuda` (menú **Ayuda** y pie de página). La página lee `docs/manual.md`, así que hay un solo texto que mantener. Muestra primero las secciones del rol de quien la abre: visitante, empleado, agente, responsable, Coordinación o Administración. «Ver el manual completo» muestra todas.
- El Markdown se convierte con Markdig sin permitir HTML, así que el archivo no puede inyectar scripts.
- 6 pruebas automatizadas nuevas: secciones y audiencias, rutas de las imágenes, HTML escapado, que cada captura citada exista y que cada enlace interno lleve a un título. 61 en total.
