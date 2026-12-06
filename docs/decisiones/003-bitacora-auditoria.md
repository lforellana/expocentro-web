# 003 — Bitácora de auditoría en una tabla propia de solo inserción

- **Estado:** Aceptada
- **Fecha:** 2026-12-05

## Contexto

El sistema decide quién usa un salón y quién tiene permisos de Coordinación o de administrador.
Ante una disputa ("yo no cancelé ese evento", "¿quién me quitó el rol?"), la CCIC necesita
responder **quién hizo qué y cuándo** con un registro confiable.

El historial de estados de cada solicitud ya existía, pero no cubría inicios de sesión, accesos
denegados, cambios de usuarios ni de salones, y los logs del servidor se pierden y no los puede
consultar un administrador desde la app.

## Decisión

Se crea la tabla **`RegistrosAuditoria`**, escrita por `AuditoriaService`, y una pantalla de consulta
para administradores (`/Auditoria`).

- Cada registro guarda fecha, usuario (con su nombre y correo de ese momento), acción, registro
  afectado, detalle de cambios ("campo: antes → después") e IP.
- En las modificaciones, el registro se guarda en el mismo `SaveChanges` que la acción.
- Un **trigger de PostgreSQL** rechaza `UPDATE`, `DELETE` y `TRUNCATE`: la tabla es de solo inserción.
- Las acciones se registran explícitamente en cada controlador, con descripciones legibles.

## Alternativas consideradas

| Alternativa | Por qué se descartó |
|---|---|
| **Logs de App Service / Application Insights** | Se rotan o expiran, cuestan según volumen y no los consulta un administrador sin acceso a Azure. |
| **Interceptor automático de EF Core** que registre cada fila modificada | Mucho ruido técnico (tablas intermedias, campos internos) y descripciones poco legibles para la CCIC. |
| **Ampliar el historial de estados** | Solo aplica a solicitudes; no cubre sesiones, usuarios ni salones. |

## Consecuencias

**Positivas**
- Respuesta inmediata a "quién hizo qué" desde la propia app, con filtros e historial por registro.
- Ni la aplicación puede alterar o borrar el pasado.
- Detecta errores además de abusos (en las pruebas reveló un campo borrado por accidente).

**Negativas (aceptadas)**
- **La tabla solo crece:** depurar registros antiguos exige que un DBA desactive el trigger.
- **Disciplina al programar:** cada acción nueva debe llamar a `Registrar`; si se olvida, no queda rastro.
- **Una escritura extra** por acción y, en las creaciones, un segundo `SaveChanges`.
