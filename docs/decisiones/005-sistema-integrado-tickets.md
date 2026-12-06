# 005 — Sistema integrado: un módulo de tickets común para TI, Marketing y Servicios Generales

- **Estado:** Aceptada
- **Fecha:** 2026-12-06

## Contexto

Los empleados de la CCIC piden servicios a varias áreas además de Eventos, por ejemplo:
- a TI, que arreglen un equipo o les den un acceso;
- a Marketing, un arte o una publicación;
- a Servicios Generales, una reparación o un traslado.

Hoy esos pedidos llegan por correo o por WhatsApp. Por eso no queda registro, no se sabe quién los
atiende y no se mide cuánto tardan.

Además, la app debe crecer como **sistema integrado**. Más adelante se agregarán otros módulos, como
el control de versiones de documentos institucionales y los tutoriales. Las solicitudes de eventos
pasan a ser un tipo más de solicitud.

## Decisión

Agregar a la misma aplicación un **módulo de tickets genérico**, compartido por todas las áreas:

- **El área es un dato y no código.** `AreasServicio` (TI, Marketing, Servicios Generales) tiene sus
  propias `CategoriasTicket`. Para agregar un área nueva basta con insertar registros, sin
  programar.
- **Un solo flujo de estados** (`EstadosTicket`) y **prioridades con tiempo de respuesta**
  (`PrioridadesTicket`). Con ese tiempo se calcula la fecha límite de cada ticket.
- **Agentes por área** (`AgentesArea`), en lugar de nuevos roles globales. Un usuario puede ser
  Solicitante en el sistema y a la vez agente de TI. El rol global (Solicitante, Coordinador o
  Administrador) sigue controlando Eventos y la administración.
- **Ticket independiente del evento**, con un enlace **opcional** a `SolicitudesEvento`. Sirve para
  casos como "arte para el evento X" o "soporte técnico para el evento Y".
- **Conversación, historial y adjuntos** en tablas propias:
  - `ComentariosTicket` incluye notas internas que solo ven los agentes.
  - Los adjuntos se validan con el mismo `ValidadorArchivos` que los de las solicitudes de eventos.
- **Las URLs actuales no cambian.** El módulo nuevo vive en `/Tickets`, y Eventos sigue en
  `/Solicitudes` y `/Coordinacion`.
- **Cada módulo futuro** tendrá sus propias tablas y su propio controlador. Compartirá solo los
  usuarios, los departamentos, la autenticación y la bitácora de auditoría.

## Alternativas consideradas

| Alternativa | Por qué se descartó |
|---|---|
| **Un módulo distinto por área** (TicketsTI, TicketsMarketing…) | Triplica tablas, pantallas y reglas que son iguales; agregar un área exigiría programar. |
| **Herramienta externa** (Jira Service Management, osTicket, Freshdesk) | Licencias y otro inicio de sesión; los datos quedan fuera del sistema y no se ligan a los eventos ni a los departamentos. |
| **Una aplicación separada por módulo** | Duplica la autenticación, los usuarios y el despliegue; para el tamaño de la CCIC, un monolito modular es más simple de operar. |
| **Roles globales nuevos** (AgenteTI, AgenteMarketing…) | Los roles de Entra ID crecerían con cada área y un usuario solo puede tener un rol en la app. |

## Consecuencias

**Positivas**
- Todos los pedidos internos quedan registrados, con su responsable y su fecha límite.
- Un área nueva, como Recursos Humanos o Legal, se agrega con datos y no con código.
- El enlace opcional al evento permite ver, desde el evento, todo lo que se pidió para él.
- El modelo pasa de 13 a 22 tablas y de 17 a 34 relaciones. Las reglas se cumplen en la base de datos
  mediante llaves foráneas `RESTRICT`, índices únicos y restricciones `CHECK` (la fecha límite debe
  ser posterior a la de creación, las horas de respuesta deben ser mayores que 0 y los adjuntos no
  pueden pasar de 5 MB).

**Negativas (aceptadas)**
- La aplicación crece y concentra más responsabilidades. Para mitigarlo, el código de cada módulo
  va en sus propios archivos (por ejemplo, `Models/Tickets/` y `ApplicationDbContext.Tickets.cs`).
- Las áreas todavía no tienen buzón compartido. Mientras no lo tengan, los avisos de tickets nuevos
  irán a los agentes del área (`CorreoNotificacion` vacío).
- Hay que dar de alta a los agentes de cada área en *Administración → Áreas de servicio* antes de
  usar el módulo. Mientras un área no tenga agentes, solo el Administrador ve sus tickets.
