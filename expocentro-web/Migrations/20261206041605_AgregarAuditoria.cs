using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Expocentro.Web.Migrations
{
    /// <inheritdoc />
    public partial class AgregarAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RegistrosAuditoria",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UsuarioId = table.Column<int>(type: "integer", nullable: true),
                    UsuarioNombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    UsuarioCorreo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Accion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Entidad = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    EntidadId = table.Column<int>(type: "integer", nullable: true),
                    Descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Detalle = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    DireccionIp = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosAuditoria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistrosAuditoria_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAuditoria_Accion",
                table: "RegistrosAuditoria",
                column: "Accion");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAuditoria_Entidad_EntidadId",
                table: "RegistrosAuditoria",
                columns: new[] { "Entidad", "EntidadId" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAuditoria_Fecha",
                table: "RegistrosAuditoria",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosAuditoria_UsuarioId",
                table: "RegistrosAuditoria",
                column: "UsuarioId");

            // La bitácora es de solo inserción: la base de datos rechaza
            // UPDATE, DELETE y TRUNCATE aunque vengan de la aplicación.
            migrationBuilder.Sql("""
                CREATE FUNCTION auditoria_solo_insercion() RETURNS trigger AS $$
                BEGIN
                    RAISE EXCEPTION 'La bitácora de auditoría no se puede modificar ni borrar';
                END;
                $$ LANGUAGE plpgsql;

                CREATE TRIGGER trg_auditoria_sin_cambios
                    BEFORE UPDATE OR DELETE ON "RegistrosAuditoria"
                    FOR EACH ROW EXECUTE FUNCTION auditoria_solo_insercion();

                CREATE TRIGGER trg_auditoria_sin_truncate
                    BEFORE TRUNCATE ON "RegistrosAuditoria"
                    FOR EACH STATEMENT EXECUTE FUNCTION auditoria_solo_insercion();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegistrosAuditoria");

            // Los triggers se borran con la tabla
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS auditoria_solo_insercion();");
        }
    }
}
