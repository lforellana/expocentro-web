using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Expocentro.Web.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAdjuntosSolicitud : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdjuntosSolicitud",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SolicitudEventoId = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_AdjuntosSolicitud", x => x.Id);
                    table.CheckConstraint("CK_AdjuntosSolicitud_TamanoBytes", "\"TamanoBytes\" > 0 AND \"TamanoBytes\" <= 5242880");
                    table.ForeignKey(
                        name: "FK_AdjuntosSolicitud_SolicitudesEvento_SolicitudEventoId",
                        column: x => x.SolicitudEventoId,
                        principalTable: "SolicitudesEvento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AdjuntosSolicitud_Usuarios_SubidoPorUsuarioId",
                        column: x => x.SubidoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdjuntosSolicitud_SolicitudEventoId",
                table: "AdjuntosSolicitud",
                column: "SolicitudEventoId");

            migrationBuilder.CreateIndex(
                name: "IX_AdjuntosSolicitud_SubidoPorUsuarioId",
                table: "AdjuntosSolicitud",
                column: "SubidoPorUsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdjuntosSolicitud");
        }
    }
}
