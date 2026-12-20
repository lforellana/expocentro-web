# Matriz de permisos

Roles de la aplicación (definidos en `Seguridad/Roles.cs`):

| Rol | Quién | Cómo se asigna |
|---|---|---|
| **Solicitante** | Cualquier empleado de la CCIC | Automático la primera vez que inicia sesión con Entra ID |
| **Coordinador** | Personal de Coordinación de eventos | *App role* `Coordinador` en Entra ID **o** pantalla *Usuarios* |
| **Administrador** | Responsable del sistema (TI) | *App role* `Administrador` en Entra ID **o** pantalla *Usuarios* |

Los roles efectivos son la **unión** del rol guardado en la tabla `Usuarios` y los *App roles* del token de Entra ID.
Al iniciar sesión, si el *App role* de Entra ID es mayor que el rol guardado
(Solicitante < Coordinador < Administrador), se actualiza el rol en la tabla `Usuarios`; así, por ejemplo,
el usuario empieza a recibir las notificaciones de Coordinación. El rol guardado **nunca se baja**
automáticamente: si se quita el *App role* en Entra ID, hay que bajar el rol también en la pantalla *Usuarios*.
Un usuario marcado como inactivo no puede iniciar sesión.

**Cuentas de demostración** (`@expocentro.demo`, una por rol): entran con correo y contraseña en
`/login` solo si están encendidas en la configuración (ver [operacion.md](operacion.md)). Tienen los
permisos de su rol, salvo que **no pueden modificar usuarios reales**.

## Acciones por rol

Leyenda: ✅ permitido · 🔒 solo sobre datos propios · ❌ no permitido

| Acción | Anónimo | Solicitante | Coordinador | Administrador |
|---|:-:|:-:|:-:|:-:|
| Ver espacios, servicios, cómo llegar, cotización | ✅ | ✅ | ✅ | ✅ |
| Ver la página de bienvenida (`/` sin sesión) | ✅ | — | — | — |
| Página de inicio de sesión (`/login`) | ✅ | — | — | — |
| Ver panel de inicio (`/` con sesión) | ❌ | ✅ | ✅ | ✅ |
| Ver calendario de ocupación de salones | ❌ | ✅ | ✅ | ✅ |
| Crear solicitud de evento interno | ❌ | ✅ | ✅ | ✅ |
| Editar solicitud (datos, montaje, servicios, alimentación) | ❌ | 🔒 en Borrador | 🔒 en Borrador | 🔒 en Borrador |
| Enviar solicitud a Coordinación | ❌ | 🔒 | 🔒 | 🔒 |
| Ver detalle e historial de una solicitud | ❌ | 🔒 | ✅ todas | ✅ todas |
| Subir y descargar archivos adjuntos de una solicitud | ❌ | 🔒 | ✅ todas | ✅ todas |
| Eliminar un archivo adjunto | ❌ | 🔒 los que subió | ✅ | ✅ |
| Cancelar solicitud | ❌ | 🔒 antes de que termine el evento | ✅ con motivo | ✅ con motivo |
| Ver bandeja de Coordinación | ❌ | ❌ | ✅ | ✅ |
| Tomar en revisión / aprobar / rechazar | ❌ | ❌ | ✅ | ✅ |
| Registrar y editar eventos externos | ❌ | ❌ | ✅ | ✅ |
| Crear tickets a TI, Marketing o Servicios Generales | ❌ | ✅ | ✅ | ✅ |
| Ver un ticket, comentarlo y adjuntar archivos | ❌ | 🔒 propios y de su área si es agente | 🔒 propios y de su área si es agente | ✅ todos |
| Notas internas en un ticket | ❌ | 🔒 agente del área | 🔒 agente del área | ✅ |
| Cancelar un ticket | ❌ | 🔒 propio, mientras no esté resuelto | 🔒 propio | 🔒 propio |
| Confirmar la solución o reabrir un ticket resuelto | ❌ | 🔒 propio | 🔒 propio | 🔒 propio |
| Bandeja de tickets del área | ❌ | 🔒 agente del área | 🔒 agente del área | ✅ todas |
| Tomar un ticket sin asignar, cambiar su estado o prioridad | ❌ | 🔒 agente del área | 🔒 agente del área | ✅ |
| Asignar o reasignar un ticket a otro agente | ❌ | 🔒 responsable del área | 🔒 responsable del área | ✅ |
| Administrar áreas de servicio y sus agentes | ❌ | ❌ | ❌ | ✅ |
| Administrar usuarios (rol, departamento, activo) | ❌ | ❌ | ❌ | ✅ |
| Administrar salones (capacidad, salones combinados, activo) | ❌ | ❌ | ❌ | ✅ |
| Consultar la bitácora de auditoría | ❌ | ❌ | ❌ | ✅ |
| Ver y exportar reportes de solicitudes de eventos | ❌ | ❌ | ✅ | ✅ |
| Ver y exportar reportes de tickets | ❌ | 🔒 responsable del área, solo su área | 🔒 responsable del área, solo su área | ✅ todas las áreas |
| Ver la política de privacidad | ✅ | ✅ | ✅ | ✅ |
| Manual de usuario (`/ayuda`; muestra primero las secciones del rol) | ✅ | ✅ | ✅ | ✅ |

## Reglas de propiedad del dato

- Un solicitante solo ve y modifica solicitudes donde `SolicitanteUsuarioId` es su propio Id
  (filtro en `SolicitudesController.MisSolicitudes()`); las ajenas devuelven 404.
- Solo se modifica una solicitud en estado **Borrador**. Después del envío, solo cambia de estado.
- En el calendario, todos ven la ocupación de los salones, pero solo pueden abrir el detalle de
  sus propias solicitudes (Coordinación puede abrir todas).
- Los adjuntos siguen la misma regla: si alguien pide un archivo de una solicitud ajena, recibe 404
  (`AdjuntosController.PuedeAcceder`). En una solicitud cancelada o rechazada ya no se pueden subir
  ni eliminar archivos.
- **Tickets:** quien ve un ticket lo decide `TicketService.VisiblesAsync`. Lo ve el solicitante, los
  agentes activos del área (tabla `AgentesArea`) y el Administrador. Ser Coordinador de eventos no da
  acceso a los tickets. Para cualquier otro usuario, un ticket ajeno o sus adjuntos responden 404.
  Las notas internas (`EsInterno`) se filtran en el servidor, así que el solicitante nunca las
  recibe.
- **Agentes:** el Administrador los da de alta en *Administración → Áreas de servicio*. Un agente
  solo puede tomar un ticket sin asignar para sí mismo. El responsable del área asigna y reasigna a
  cualquier agente activo (`TicketService.PuedeAsignar`). Los cambios de estado siguen
  `TicketEstados.SiguientesParaAgente`, y resolver, cancelar o poner en espera exige un comentario.
  Un agente que se quita del área pierde la bandeja y el acceso a los tickets del área en ese mismo
  momento.
- Todo cambio de estado queda en `HistorialEstadosSolicitud` con el nombre de quien lo hizo.
- Un administrador no puede quitarse a sí mismo el rol de administrador ni desactivarse.

## Reglas de disponibilidad

- Un evento **Aprobado** (interno o externo) bloquea el salón: no se puede crear, enviar ni aprobar
  otro evento que se traslape en el mismo salón.
- Las solicitudes **Enviadas** o **En revisión** que se traslapan solo generan advertencia;
  Coordinación decide cuál aprobar.
- **Salones combinados:** un salón que *forma parte de* otro (ej. *Salon Forjadores 1* de
  *Salon Forjadores Completo*) choca con el combinado, y el combinado choca con todas sus partes.
  Las partes entre sí (Forjadores 1 y Forjadores 2) no chocan.
- La cantidad de personas no puede superar la capacidad máxima del salón. Si la capacidad está
  *por definir*, no se valida el aforo.
- Los eventos **Cancelados** o **Rechazados** liberan el salón.

## Flujo de estados

```
Borrador ──enviar──▶ Enviada ──revisar──▶ En revisión
                        │                    │
                        ├──aprobar───────────┼──▶ Aprobada
                        └──rechazar──────────┴──▶ Rechazada

Borrador / Enviada / En revisión / Aprobada ──cancelar──▶ Cancelada
Evento externo: se registra directamente como Aprobada.
```
