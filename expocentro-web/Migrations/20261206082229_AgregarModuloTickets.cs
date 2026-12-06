using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Expocentro.Web.Migrations
{
    /// <inheritdoc />
    public partial class AgregarModuloTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AreasServicio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Prefijo = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Icono = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CorreoNotificacion = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AreasServicio", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EstadosTicket",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    EsFinal = table.Column<bool>(type: "boolean", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstadosTicket", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PrioridadesTicket",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    HorasRespuesta = table.Column<int>(type: "integer", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrioridadesTicket", x => x.Id);
                    table.CheckConstraint("CK_PrioridadesTicket_HorasRespuesta", "\"HorasRespuesta\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "AgentesArea",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AreaServicioId = table.Column<int>(type: "integer", nullable: false),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    EsResponsable = table.Column<bool>(type: "boolean", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    FechaAsignacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentesArea", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgentesArea_AreasServicio_AreaServicioId",
                        column: x => x.AreaServicioId,
                        principalTable: "AreasServicio",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgentesArea_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CategoriasTicket",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AreaServicioId = table.Column<int>(type: "integer", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriasTicket", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CategoriasTicket_AreasServicio_AreaServicioId",
                        column: x => x.AreaServicioId,
                        principalTable: "AreasServicio",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tickets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Codigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Titulo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CategoriaTicketId = table.Column<int>(type: "integer", nullable: false),
                    PrioridadTicketId = table.Column<int>(type: "integer", nullable: false),
                    EstadoTicketId = table.Column<int>(type: "integer", nullable: false),
                    SolicitanteUsuarioId = table.Column<int>(type: "integer", nullable: false),
                    DepartamentoId = table.Column<int>(type: "integer", nullable: false),
                    AsignadoUsuarioId = table.Column<int>(type: "integer", nullable: true),
                    SolicitudEventoId = table.Column<int>(type: "integer", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FechaLimite = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FechaResolucion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FechaCierre = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tickets", x => x.Id);
                    table.CheckConstraint("CK_Tickets_FechaLimite", "\"FechaLimite\" > \"FechaCreacion\"");
                    table.ForeignKey(
                        name: "FK_Tickets_CategoriasTicket_CategoriaTicketId",
                        column: x => x.CategoriaTicketId,
                        principalTable: "CategoriasTicket",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_Departamentos_DepartamentoId",
                        column: x => x.DepartamentoId,
                        principalTable: "Departamentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_EstadosTicket_EstadoTicketId",
                        column: x => x.EstadoTicketId,
                        principalTable: "EstadosTicket",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_PrioridadesTicket_PrioridadTicketId",
                        column: x => x.PrioridadTicketId,
                        principalTable: "PrioridadesTicket",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_SolicitudesEvento_SolicitudEventoId",
                        column: x => x.SolicitudEventoId,
                        principalTable: "SolicitudesEvento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Tickets_Usuarios_AsignadoUsuarioId",
                        column: x => x.AsignadoUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_Usuarios_SolicitanteUsuarioId",
                        column: x => x.SolicitanteUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdjuntosTicket",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TicketId = table.Column<int>(type: "integer", nullable: false),
                    NombreArchivo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TipoContenido = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    Contenido = table.Column<byte[]>(type: "bytea", nullable: false),
                    HashSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    SubidoPorUsuarioId = table.Column<int>(type: "integer", nullable: false),
                    FechaSubida = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdjuntosTicket", x => x.Id);
                    table.CheckConstraint("CK_AdjuntosTicket_TamanoBytes", "\"TamanoBytes\" > 0 AND \"TamanoBytes\" <= 5242880");
                    table.ForeignKey(
                        name: "FK_AdjuntosTicket_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AdjuntosTicket_Usuarios_SubidoPorUsuarioId",
                        column: x => x.SubidoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComentariosTicket",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TicketId = table.Column<int>(type: "integer", nullable: false),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    Texto = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    EsInterno = table.Column<bool>(type: "boolean", nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComentariosTicket", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComentariosTicket_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComentariosTicket_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HistorialEstadosTicket",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TicketId = table.Column<int>(type: "integer", nullable: false),
                    EstadoTicketId = table.Column<int>(type: "integer", nullable: false),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Comentario = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialEstadosTicket", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorialEstadosTicket_EstadosTicket_EstadoTicketId",
                        column: x => x.EstadoTicketId,
                        principalTable: "EstadosTicket",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HistorialEstadosTicket_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HistorialEstadosTicket_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "AreasServicio",
                columns: new[] { "Id", "Activo", "CorreoNotificacion", "Descripcion", "Icono", "Nombre", "Prefijo" },
                values: new object[,]
                {
                    { 1, true, null, "Equipos, impresoras, accesos, correo, red y aplicaciones.", "bi-pc-display", "Tecnología de la Información", "TI" },
                    { 2, true, null, "Diseño, redes sociales, material impreso, fotografía y video.", "bi-megaphone", "Marketing", "MKT" },
                    { 3, true, null, "Mantenimiento de instalaciones, limpieza, mobiliario y transporte.", "bi-tools", "Servicios Generales y Mantenimiento", "SG" }
                });

            migrationBuilder.InsertData(
                table: "EstadosTicket",
                columns: new[] { "Id", "Activo", "Descripcion", "EsFinal", "Nombre", "Orden" },
                values: new object[,]
                {
                    { 1, true, "Recibido, sin asignar.", false, "Nuevo", 1 },
                    { 2, true, "Un agente del área lo tomó.", false, "Asignado", 2 },
                    { 3, true, null, false, "En proceso", 3 },
                    { 4, true, "Esperando información del solicitante o de un tercero.", false, "En espera", 4 },
                    { 5, true, "El agente lo resolvió; el solicitante puede confirmar o reabrir.", false, "Resuelto", 5 },
                    { 6, true, null, true, "Cerrado", 6 },
                    { 7, true, null, true, "Cancelado", 7 }
                });

            migrationBuilder.InsertData(
                table: "PrioridadesTicket",
                columns: new[] { "Id", "Activo", "HorasRespuesta", "Nombre", "Orden" },
                values: new object[,]
                {
                    { 1, true, 72, "Baja", 1 },
                    { 2, true, 24, "Media", 2 },
                    { 3, true, 8, "Alta", 3 },
                    { 4, true, 2, "Urgente", 4 }
                });

            migrationBuilder.InsertData(
                table: "CategoriasTicket",
                columns: new[] { "Id", "Activo", "AreaServicioId", "Descripcion", "Nombre" },
                values: new object[,]
                {
                    { 1, true, 1, null, "Equipo de cómputo" },
                    { 2, true, 1, null, "Impresoras" },
                    { 3, true, 1, null, "Software y aplicaciones" },
                    { 4, true, 1, null, "Accesos y contraseñas" },
                    { 5, true, 1, null, "Correo y Microsoft 365" },
                    { 6, true, 1, null, "Red e internet" },
                    { 7, true, 1, null, "Soporte técnico para evento" },
                    { 8, true, 1, null, "Otro" },
                    { 9, true, 2, null, "Diseño gráfico" },
                    { 10, true, 2, null, "Redes sociales" },
                    { 11, true, 2, null, "Material impreso" },
                    { 12, true, 2, null, "Fotografía y video" },
                    { 13, true, 2, null, "Publicación en sitio web" },
                    { 14, true, 2, null, "Comunicado interno" },
                    { 15, true, 2, null, "Otro" },
                    { 16, true, 3, null, "Electricidad" },
                    { 17, true, 3, null, "Plomería" },
                    { 18, true, 3, null, "Aire acondicionado" },
                    { 19, true, 3, null, "Mobiliario" },
                    { 20, true, 3, null, "Limpieza" },
                    { 21, true, 3, null, "Transporte y mensajería" },
                    { 22, true, 3, null, "Otro" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdjuntosTicket_SubidoPorUsuarioId",
                table: "AdjuntosTicket",
                column: "SubidoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_AdjuntosTicket_TicketId",
                table: "AdjuntosTicket",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentesArea_AreaServicioId_UsuarioId",
                table: "AgentesArea",
                columns: new[] { "AreaServicioId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AgentesArea_UsuarioId",
                table: "AgentesArea",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_AreasServicio_Nombre",
                table: "AreasServicio",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AreasServicio_Prefijo",
                table: "AreasServicio",
                column: "Prefijo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasTicket_AreaServicioId_Nombre",
                table: "CategoriasTicket",
                columns: new[] { "AreaServicioId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComentariosTicket_TicketId",
                table: "ComentariosTicket",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_ComentariosTicket_UsuarioId",
                table: "ComentariosTicket",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EstadosTicket_Nombre",
                table: "EstadosTicket",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistorialEstadosTicket_EstadoTicketId",
                table: "HistorialEstadosTicket",
                column: "EstadoTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialEstadosTicket_TicketId",
                table: "HistorialEstadosTicket",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialEstadosTicket_UsuarioId",
                table: "HistorialEstadosTicket",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PrioridadesTicket_Nombre",
                table: "PrioridadesTicket",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_AsignadoUsuarioId",
                table: "Tickets",
                column: "AsignadoUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_CategoriaTicketId",
                table: "Tickets",
                column: "CategoriaTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Codigo",
                table: "Tickets",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_DepartamentoId",
                table: "Tickets",
                column: "DepartamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_EstadoTicketId",
                table: "Tickets",
                column: "EstadoTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_PrioridadTicketId",
                table: "Tickets",
                column: "PrioridadTicketId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_SolicitanteUsuarioId",
                table: "Tickets",
                column: "SolicitanteUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_SolicitudEventoId",
                table: "Tickets",
                column: "SolicitudEventoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdjuntosTicket");

            migrationBuilder.DropTable(
                name: "AgentesArea");

            migrationBuilder.DropTable(
                name: "ComentariosTicket");

            migrationBuilder.DropTable(
                name: "HistorialEstadosTicket");

            migrationBuilder.DropTable(
                name: "Tickets");

            migrationBuilder.DropTable(
                name: "CategoriasTicket");

            migrationBuilder.DropTable(
                name: "EstadosTicket");

            migrationBuilder.DropTable(
                name: "PrioridadesTicket");

            migrationBuilder.DropTable(
                name: "AreasServicio");
        }
    }
}
