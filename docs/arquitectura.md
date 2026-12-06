# Arquitectura — Sistema Web Expocentro

Plataforma web de la Cámara de Comercio e Industrias de Cortés (CCIC) para el Expocentro:
información pública de los espacios y, para el personal interno, la gestión de reservas de salones
(solicitudes, aprobación de Coordinación, eventos externos y auditoría).

## 1. Diagrama de contexto

Quién usa el sistema y con qué sistemas externos se comunica.

```mermaid
flowchart TB
    visitante(["👤 Visitante / cliente externo<br/><i>Consulta espacios, servicios<br/>y cómo llegar</i>"])
    solicitante(["👤 Empleado CCIC — Solicitante<br/><i>Solicita salones para<br/>eventos internos</i>"])
    coordinacion(["👤 Coordinación de eventos<br/><i>Aprueba, rechaza y registra<br/>eventos externos</i>"])
    admin(["👤 Administrador TI<br/><i>Usuarios, salones y auditoría</i>"])

    sistema["<b>Sistema Web Expocentro</b><br/>Reservas de salones, calendario,<br/>bandeja de Coordinación y auditoría"]

    entra["<b>Microsoft Entra ID</b><br/>Tenant ccichonduras.org<br/><i>Inicio de sesión y App roles</i>"]
    graph["<b>Microsoft Graph / Exchange Online</b><br/>Buzón eventos@ccichonduras.org<br/><i>Envío de notificaciones</i>"]
    sap["<b>SAP de la CCIC</b><br/><i>Fase futura: eventos externos<br/>por ReferenciaSap</i>"]

    visitante -->|"Navega las páginas públicas (HTTPS)"| sistema
    solicitante -->|"Crea y envía solicitudes (HTTPS)"| sistema
    coordinacion -->|"Revisa y aprueba (HTTPS)"| sistema
    admin -->|"Administra (HTTPS)"| sistema

    sistema -->|"Delega el inicio de sesión (OpenID Connect)"| entra
    sistema -->|"Envía correos (REST, client credentials)"| graph
    sistema -.->|"Sincronización futura"| sap

    graph -->|"Correo de aviso"| solicitante
    graph -->|"Correo de aviso"| coordinacion

    classDef persona fill:#08427b,color:#fff,stroke:#052e56
    classDef propio fill:#1168bd,color:#fff,stroke:#0b4884
    classDef externo fill:#999,color:#fff,stroke:#6b6b6b
    class visitante,solicitante,coordinacion,admin persona
    class sistema propio
    class entra,graph,sap externo
```

## 2. Diagrama de contenedores

Las piezas desplegables del sistema y cómo se comunican.

```mermaid
flowchart TB
    usuario(["👤 Usuarios<br/>(visitantes y personal CCIC)"])

    subgraph azure["Azure — suscripción del proyecto"]
        subgraph appservice["Azure App Service · expocentro-web-dev (Windows)"]
            web["<b>Aplicación web</b><br/>ASP.NET Core MVC · .NET 10<br/><i>Controladores, vistas Razor,<br/>autorización por políticas,<br/>cabeceras de seguridad</i>"]
            cola["<b>Servicio de correo en segundo plano</b><br/>BackgroundService + cola en memoria<br/><i>3 reintentos</i>"]
        end
        db[("<b>Base de datos</b><br/>Azure Database for PostgreSQL<br/>Flexible Server<br/><i>Solicitudes, salones, usuarios,<br/>historial y auditoría (EF Core)</i>")]
    end

    cdn["<b>CDN jsDelivr</b><br/><i>FullCalendar y Bootstrap Icons<br/>con integrity SHA-384</i>"]
    entra["<b>Microsoft Entra ID</b>"]
    graph["<b>Microsoft Graph</b><br/>buzón eventos@"]
    github["<b>GitHub Actions</b><br/><i>Compila y despliega al hacer<br/>merge en main</i>"]

    usuario -->|"HTTPS (HSTS, CSP)"| web
    usuario -->|"Descarga scripts y estilos"| cdn
    usuario -->|"Inicia sesión"| entra
    web -->|"Valida el id_token (OIDC)"| entra
    web -->|"Lee y escribe (Npgsql, SSL)"| db
    web -->|"Encola avisos"| cola
    cola -->|"POST /users/eventos@.../sendMail"| graph
    github -->|"Publica la app"| web

    classDef persona fill:#08427b,color:#fff,stroke:#052e56
    classDef contenedor fill:#438dd5,color:#fff,stroke:#2e6295
    classDef externo fill:#999,color:#fff,stroke:#6b6b6b
    class usuario persona
    class web,cola,db contenedor
    class cdn,entra,graph,github externo
```

## 3. Tecnologías

| Capa | Tecnología |
|---|---|
| Aplicación | ASP.NET Core MVC sobre .NET 10, vistas Razor, Bootstrap 5.3 |
| Datos | PostgreSQL con Entity Framework Core 10 (Npgsql) y migraciones |
| Identidad | Microsoft Entra ID con Microsoft.Identity.Web (OpenID Connect) |
| Correo | Microsoft Graph `sendMail` con Azure.Identity (client credentials) |
| Hospedaje | Azure App Service (Windows) y Azure Database for PostgreSQL Flexible Server |
| Entrega | GitHub Actions: compila y despliega en cada merge a `main` |

## 4. Organización del código

```
expocentro-web/
├── Controllers/      Una pantalla o flujo por controlador (Solicitudes, Coordinacion, Auditoria…)
├── Views/            Vistas Razor de cada controlador
├── Models/           Entidades de la base de datos
├── ViewModels/       Datos de formularios y filtros
├── Services/         Reglas de negocio: disponibilidad, estados, auditoría, notificaciones
├── Seguridad/        Roles, políticas, sincronización con Entra ID, cabeceras de seguridad
├── Data/             ApplicationDbContext (configuración de EF Core y datos iniciales)
└── Migrations/       Historial de cambios del esquema
```

## 5. Atributos de calidad

- **Seguridad:** todas las páginas exigen sesión salvo las públicas; los permisos se validan en el
  servidor con las políticas `Coordinacion` y `Administracion`, y por dueño del dato
  ([permisos.md](permisos.md)). Revisión OWASP en [seguridad.md](seguridad.md).
- **Trazabilidad:** cada cambio de estado queda en `HistorialEstadosSolicitud`, y cada acción
  relevante en la bitácora de solo inserción `RegistrosAuditoria` ([auditoria.md](auditoria.md)).
- **Integridad de reservas:** un evento aprobado bloquea el salón, incluidos los salones combinados
  (reglas en [permisos.md](permisos.md)).
- **Resiliencia del correo:** si Graph falla, la acción del usuario no se afecta; el aviso se
  reintenta en segundo plano ([notificaciones.md](notificaciones.md)).

## 6. Decisiones registradas

| # | Decisión |
|---|---|
| 001 | [Delegar la autenticación en Microsoft Entra ID](decisiones/001-autenticacion-entra-id.md) |
| 002 | [Enviar notificaciones con Microsoft Graph desde un buzón compartido](decisiones/002-notificaciones-microsoft-graph.md) |
| 003 | [Bitácora de auditoría en una tabla propia de solo inserción](decisiones/003-bitacora-auditoria.md) |
| 004 | [Registrar eventos externos manualmente y dejar la integración con SAP para después](decisiones/004-eventos-externos-sin-sap.md) |
