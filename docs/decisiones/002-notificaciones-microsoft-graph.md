# 002 — Enviar notificaciones con Microsoft Graph desde un buzón compartido

- **Estado:** Aceptada
- **Fecha:** 2026-11-24

## Contexto

Antes del sistema, las reservas se coordinaban por correo y nadie sabía en qué estado estaba una
solicitud. Con el flujo digital, Coordinación debe enterarse cuando llega una solicitud y el
solicitante cuando se aprueba, se rechaza o se cancela, sin tener que entrar a revisar la app.

Los correos deben salir desde una dirección institucional reconocible, no desde la cuenta personal
de un empleado, y un fallo de correo no debe impedir aprobar o enviar una solicitud.

## Decisión

Los avisos se envían con **Microsoft Graph** (`sendMail`) desde el **buzón compartido**
`eventos@ccichonduras.org`, usando el mismo registro de Entra ID de la app con *client credentials*.

- El permiso de envío se limita **solo a ese buzón** con RBAC para aplicaciones de Exchange Online.
- Los correos se encolan en memoria y un servicio en segundo plano los envía con hasta 3 reintentos.
- Si la configuración falta, los correos solo se escriben en el log (útil en desarrollo).

## Alternativas consideradas

| Alternativa | Por qué se descartó |
|---|---|
| **SMTP** con usuario y contraseña de un buzón | Microsoft está retirando la autenticación básica en Exchange Online; habría que guardar la contraseña de un buzón. |
| **Servicio externo** (SendGrid, Mailgun) | Otro proveedor, otra cuenta y costo; además, los correos saldrían de un dominio ajeno o habría que configurar DNS de la CCIC. |
| **Permiso `Mail.Send` de Graph para toda la organización** | Más simple, pero la app podría enviar correo como cualquier empleado. |
| **Envío dentro de la misma petición** (sin cola) | Si Graph tarda o falla, el usuario esperaría o vería un error al aprobar. |

## Consecuencias

**Positivas**
- Los correos salen de una dirección institucional y no requieren licencia (buzón compartido).
- Si el secreto se filtrara, solo serviría para enviar desde `eventos@`, no desde otros buzones.
- La acción del usuario nunca falla por culpa del correo.

**Negativas (aceptadas)**
- **La cola vive en memoria:** si la app se reinicia justo antes de enviar, un aviso puede perderse.
- **El secreto de cliente vence** y hay que rotarlo; al vencer, los correos dejan de salir.
- **Configuración en Exchange** que requiere a un administrador del tenant y PowerShell.
