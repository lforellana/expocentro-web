# 004 — Registrar eventos externos manualmente y dejar la integración con SAP para después

- **Estado:** Aceptada
- **Fecha:** 2026-11-19

## Contexto

Los salones del Expocentro se usan tanto para eventos internos de la CCIC como para eventos de
clientes externos, que se contratan y facturan en SAP. Para evitar choques de horario, el calendario
debe mostrar **ambos**.

Integrar con SAP requiere acceso a su API, credenciales y acuerdos con el área que lo administra,
lo que no estaba disponible para el MVP.

## Decisión

Coordinación **registra a mano** los eventos externos en la app. Quedan como reserva confirmada
(estado Aprobada) y bloquean el salón igual que un evento interno aprobado.

- Cada evento externo puede guardar su **`ReferenciaSap`** (única) para vincularlo con SAP.
- La integración futura usará `ReferenciaSap` como llave para crear o actualizar los eventos.

## Alternativas consideradas

| Alternativa | Por qué se descartó |
|---|---|
| **Integrar con SAP desde el MVP** | Bloquearía el proyecto hasta obtener acceso, credenciales y la API de SAP. |
| **Ignorar los eventos externos** | El calendario quedaría incompleto y se aprobarían eventos internos en salones ya contratados. |
| **Importar una hoja de cálculo exportada de SAP** | Proceso manual igual, con riesgo de duplicados y sin validación de choques al momento. |

## Consecuencias

**Positivas**
- El MVP entrega valor sin depender de SAP: un solo calendario con todos los eventos.
- La validación de disponibilidad funciona igual para internos y externos.
- `ReferenciaSap` deja preparada la integración sin rehacer el modelo.

**Negativas (aceptadas)**
- **Doble digitación:** Coordinación ingresa el evento en SAP y en la app, con riesgo de diferencias.
- **Depende de la disciplina de Coordinación:** un evento no registrado no bloquea el salón.
