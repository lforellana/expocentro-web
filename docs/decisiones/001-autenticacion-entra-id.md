# 001 — Delegar la autenticación en Microsoft Entra ID

- **Estado:** Aceptada
- **Fecha:** 2026-11-19

## Contexto

El sistema de reservas lo usan empleados de la CCIC con distintos niveles de permiso (Solicitante,
Coordinador, Administrador). Todos ya tienen una cuenta de Microsoft 365 en el tenant
`ccichonduras.org`, que usan a diario para correo y Teams.

Manejar contraseñas propias implicaría guardar hashes, recuperar contraseñas olvidadas, bloquear
cuentas por intentos fallidos y, sobre todo, acordarse de dar de baja a quien deja la institución.
Un proyecto pequeño no puede sostener eso con el nivel de seguridad que exige un sistema interno.

## Decisión

El inicio de sesión se delega en **Microsoft Entra ID** con OpenID Connect
(Microsoft.Identity.Web). La aplicación no guarda contraseñas.

- La app está registrada como *Sistema Integrado CCIC* en el tenant de la CCIC.
- En el primer inicio de sesión el usuario se crea solo en la tabla `Usuarios` como Solicitante.
- Los roles salen de la unión del rol guardado en la base de datos y los *App roles* de Entra ID.
  Si Entra asigna un rol mayor, se guarda en la base (nunca se baja automáticamente).
- Un usuario marcado como inactivo en la app no puede entrar aunque su cuenta de Microsoft exista.
- Para desarrollo local sin Entra ID existe un acceso de prueba que solo se habilita cuando Entra
  no está configurado.

## Alternativas consideradas

| Alternativa | Por qué se descartó |
|---|---|
| **ASP.NET Core Identity** con usuarios y contraseñas en PostgreSQL | Obliga a gestionar contraseñas, recuperación y bajas; los empleados tendrían otra contraseña más. |
| **Proveedor social** (Google, cuentas personales) | No identifica a la persona como empleado de la CCIC ni permite dar de baja de forma centralizada. |
| **Sin inicio de sesión** (formulario abierto con el correo del solicitante) | Cualquiera podría solicitar a nombre de otro; imposible aplicar roles o auditoría confiable. |

## Consecuencias

**Positivas**
- Sin contraseñas que proteger en la base de datos.
- Las bajas son automáticas: si TI desactiva la cuenta en Microsoft 365, ya no puede entrar.
- Hereda la seguridad del tenant (MFA, acceso condicional) sin programarla.
- El mismo registro de la app sirve para enviar correos con Microsoft Graph ([002](002-notificaciones-microsoft-graph.md)).

**Negativas (aceptadas)**
- **Dependencia de Microsoft y del tenant de la CCIC:** si Entra ID no está disponible, nadie puede
  iniciar sesión, y cada cambio (URL de retorno, roles, secreto) requiere a un administrador del tenant.
- **Solo entra personal con cuenta de la CCIC:** los clientes externos no pueden iniciar sesión; sus
  eventos los registra Coordinación ([004](004-eventos-externos-sin-sap.md)).
- **Más configuración inicial:** registro de la app, URLs de retorno, *App roles* y, para el correo,
  un secreto que vence y hay que rotar.
- **Desarrollo local:** se necesita el acceso de prueba para trabajar sin conexión al tenant.
