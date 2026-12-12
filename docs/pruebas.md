# Estrategia de pruebas

## Objetivo

Proteger con pruebas automatizadas las reglas de negocio cuyo error tendría más impacto para la
CCIC, y correrlas en cada cambio antes de que llegue a Azure.

## Focos de riesgo y qué los protege

| Foco de riesgo | Qué pasaría si falla | Cómo se protege |
|---|---|---|
| **Doble reserva de un salón** | Dos eventos en el mismo salón y horario: un cliente o un área de la CCIC se queda sin espacio el día del evento | Pruebas automatizadas de `DisponibilidadService` |
| **Salones combinados** | Se aprueba *Forjadores Completo* mientras *Forjadores 1* ya está reservado | Pruebas automatizadas de `DisponibilidadService` |
| **Aforo** | Un evento con más personas que la capacidad del salón (riesgo de seguridad para los asistentes) | Pruebas automatizadas de `DisponibilidadService` |
| **Acceso a datos ajenos o funciones de otro rol** | Un solicitante ve o modifica solicitudes de otros; alguien sin rol aprueba eventos | Políticas en el servidor; pruebas manuales por rol (ver abajo) |
| **Bitácora de auditoría alterada** | Se pierde la evidencia de quién hizo qué | Trigger de solo inserción, probado manualmente con `UPDATE`/`DELETE`/`TRUNCATE` |
| **Notificaciones** | Coordinación no se entera de una solicitud nueva | Prueba manual en Azure con envío real |

## Niveles de prueba

### 1. Pruebas automatizadas (xUnit)

- **Proyecto:** `tests/Expocentro.Web.Tests`
- **Archivos:** `tests/Expocentro.Web.Tests/DisponibilidadServiceTests.cs` (10 pruebas) y
  `tests/Expocentro.Web.Tests/ValidadorArchivosTests.cs` (10 pruebas),
  `tests/Expocentro.Web.Tests/TicketsModeloTests.cs` (5 pruebas) y
  `tests/Expocentro.Web.Tests/TicketServiceTests.cs` (10 pruebas) y
  `tests/Expocentro.Web.Tests/TicketReglasTests.cs` (9 pruebas) y
  `tests/Expocentro.Web.Tests/TicketNotificacionTests.cs` (4 pruebas) y
  `tests/Expocentro.Web.Tests/ReportesTests.cs` (5 pruebas) y
  `tests/Expocentro.Web.Tests/SaludTests.cs` (2 pruebas), 55 en total
- **Herramientas:** xUnit y EF Core InMemory. Cada prueba crea su propia base en memoria con los
  salones y estados iniciales reales del sistema (los mismos `HasData` de `ApplicationDbContext`),
  así que no necesita PostgreSQL ni conexión a Azure.

| Prueba (método `[Fact]`, se muestra con espacios) | Regla que protege |
|---|---|
| `Rechaza_una_reserva_cuando_el_salon_ya_esta_aprobado_en_ese_horario` | Un evento aprobado bloquea el salón |
| Permite reservar con advertencia si solo hay una solicitud en trámite | Las solicitudes enviadas solo advierten |
| Un evento que empieza justo cuando otro termina no choca | Los horarios contiguos son válidos |
| Los eventos cancelados y rechazados liberan el salón | Cancelar o rechazar libera el espacio |
| Una parte reservada bloquea el salón combinado | Forjadores 1 bloquea Forjadores Completo |
| El salón combinado reservado bloquea todas sus partes | Forjadores Completo bloquea Forjadores 2 |
| Las partes de un salón combinado no chocan entre sí | Forjadores 1 y Forjadores 2 pueden usarse a la vez |
| Rechaza una cantidad de personas mayor que la capacidad del salón | Validación de aforo |
| No valida el aforo si la capacidad del salón está por definir | Salones sin capacidad registrada |
| Una solicitud no choca consigo misma al editarla | Editar no genera un falso conflicto |

En `ValidadorArchivosTests` se prueban los archivos adjuntos: se acepta un PDF, PNG o JPG válido;
se rechaza lo que pasa de 5 MB, un archivo vacío, una extensión no permitida, un ejecutable
renombrado a `.pdf` y un PNG con extensión `.jpg`. También se prueba cómo se sanean y recortan los
nombres.

En `TicketServiceTests` se prueban los tickets:
- el código correlativo por área y año (`TI-2026-0001`);
- el historial y las fechas de resolución y cierre al cambiar de estado;
- quién ve cada ticket. El solicitante ve solo los suyos y el agente solo los de su área; un agente
  inactivo ya no ve nada y el Administrador ve todos.

En `TicketReglasTests` se prueba la gestión:
- a qué estados puede pasar un agente: un ticket cerrado no cambia y nada vuelve a Nuevo;
- cuándo se exige comentario;
- la regla de asignación: un agente solo toma tickets sin asignar y el responsable asigna a
  cualquiera;
- quién es responsable de un área.

En `TicketNotificacionTests` se prueban los destinatarios de los correos de tickets: nunca se avisa
a quien hizo la acción y no quedan correos vacíos ni repetidos. También se prueba que la plantilla
escapa el HTML del comentario y omite las filas vacías.

En `ReportesTests` se prueban la métrica clave y el embudo de solicitudes y de tickets con casos
conocidos: una solicitud aprobada y luego cancelada, un evento externo y tickets resueltos antes y
después de su fecha límite. También se prueba que sin datos no se divide entre cero, que el período
incluye el último día completo y que el CSV lleva BOM y escapa comas, comillas y fórmulas.

Para comprobar que las pruebas detectan errores reales, se desactivó a propósito la regla de
salones combinados en el código: la prueba correspondiente falló y se restauró el código.

**Ejecutar en local:**

```bash
dotnet test tests/Expocentro.Web.Tests/Expocentro.Web.Tests.csproj
```

### 2. Pruebas manuales de extremo a extremo

Se hacen antes de cada release, en local y en Azure:

- **Por rol:** con Solicitante, Coordinador y Administrador se verifica que cada uno solo accede a
  sus pantallas, y que cambiar el número en la URL de una solicitud ajena devuelve 404 o acceso
  denegado ([permisos.md](permisos.md)).
- **Flujo completo:** crear solicitud → enviar → Coordinación aprueba o rechaza → llega el correo.
- **Seguridad:** cabeceras HTTP verificadas en la respuesta real del sitio y consola del navegador
  sin bloqueos de CSP ([seguridad.md](seguridad.md)).
- **Auditoría:** cada acción aparece en *Administración → Auditoría* y la base rechaza modificarla
  ([auditoria.md](auditoria.md)).

## Integración continua

- **Workflow:** `.github/workflows/pruebas.yml`
- Corre en **cada pull request** y en **cada push a `main`**: restaura, compila y ejecuta las pruebas
  en Ubuntu con .NET 10, y guarda los resultados (`.trx`) como artefacto.
- Un pull request con pruebas en rojo no debe fusionarse.
- El despliegue a Azure (`main_expocentro-web-dev.yml`) es un workflow aparte que corre al hacer
  merge en `main`.

## Próximos pasos

- Pruebas de la sincronización de roles con Entra ID y de `AuditoriaService`.
- Pruebas de integración de los controladores (autorización por rol) con `WebApplicationFactory`.
- Exigir el workflow de pruebas como *status check* obligatorio en la protección de la rama `main`.
