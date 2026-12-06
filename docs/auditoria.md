# Bitácora de auditoría

La tabla `RegistrosAuditoria` guarda **quién hizo qué y cuándo** en el sistema. Un administrador la
consulta en **Administración → Auditoría**.

## Qué se registra

| Categoría | Acciones |
|---|---|
| Sesiones y accesos | Inicio de sesión, cierre de sesión, inicio rechazado (usuario inactivo), acceso denegado a una página sin permiso |
| Solicitudes | Creación, cambios en cada paso (datos generales, montaje, servicios, alimentación), envío, cancelación por el solicitante |
| Coordinación | Tomar en revisión, aprobar, rechazar, cancelar |
| Eventos externos | Registro y modificación |
| Usuarios | Registro automático en el primer inicio de sesión, rol actualizado desde Entra ID, cambios hechos por un administrador |
| Salones | Creación y modificación |
| Archivos adjuntos | Archivo adjuntado (con tipo, tamaño y SHA-256) y archivo eliminado |
| Tickets | Creación, asignación, cambios de estado y de prioridad, comentarios y notas internas, confirmación o reapertura por el solicitante, cancelación, adjuntos subidos y eliminados |
| Áreas de servicio | Cambios en los datos del área (con antes → después), agentes agregados o quitados y cambio de responsable |

Cada registro guarda:

- **Fecha y hora** (en UTC; la pantalla la muestra en hora de Honduras).
- **Usuario**: su Id, y el nombre y correo que tenía en ese momento.
- **Acción** (código como `Coordinacion.Aprobar`) y una **descripción** legible.
- **Registro afectado** (`Entidad` + `EntidadId`), por ejemplo `Solicitud` 17.
- **Detalle de cambios** al modificar, en formato `Campo: antes → después`
  (por ejemplo `Capacidad: 150 → 160`). Los motivos y comentarios de Coordinación también quedan aquí.
- **Dirección IP** del cliente (en Azure se toma de `X-Forwarded-For`).

## Garantías

- **Atómico:** en las modificaciones, el registro se guarda en el mismo `SaveChanges` que la acción:
  o quedan los dos o ninguno. En las creaciones se guarda justo después, porque el Id del registro
  nuevo se conoce al guardar.
- **Solo inserción:** un trigger de PostgreSQL (`auditoria_solo_insercion`) rechaza `UPDATE`,
  `DELETE` y `TRUNCATE` sobre la tabla, aunque vengan de la propia aplicación. La pantalla es de
  solo lectura.
- **Usuarios:** la llave hacia `Usuarios` es `Restrict`; como los usuarios se desactivan y no se
  borran, el historial nunca pierde a su autor.

## Pantalla de consulta

- Filtros: texto (usuario, correo, código, descripción o IP), tipo de acción y rango de fechas.
- 50 registros por página, del más reciente al más antiguo.
- **Abrir** lleva al registro afectado (solicitud, usuario o salón) y **Historial** muestra solo los
  registros de ese elemento.

## Cómo agregar una acción nueva

1. Agregar la constante y su nombre en `Services/AccionesAuditoria.cs`.
2. En el controlador, antes del `SaveChangesAsync`:

   ```csharp
   _auditoria.Registrar(
       AccionesAuditoria.MiAccion,
       "Descripción legible.",
       "Solicitud", solicitud.Id,
       await _auditoria.CambiosAsync(solicitud)); // detalle opcional
   ```

## Retención

Por ahora los registros se conservan indefinidamente. Si en el futuro hay que depurar registros
antiguos, debe hacerlo un administrador de base de datos desactivando temporalmente el trigger,
y dejar constancia de esa depuración.
