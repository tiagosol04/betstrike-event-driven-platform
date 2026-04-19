using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlataformaResultados.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Jogos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoJogo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DataJogo = table.Column<DateOnly>(type: "date", nullable: false),
                    HoraInicio = table.Column<TimeOnly>(type: "time", nullable: false),
                    EquipaCasa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EquipaFora = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GolosCasa = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    GolosFora = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Jogos", x => x.Id);
                    table.CheckConstraint("CK_Jogos_EquipasDiferentes", "[EquipaCasa] <> [EquipaFora]");
                    table.CheckConstraint("CK_Jogos_Estado", "[Estado] IN (1,2,3,4,5)");
                    table.CheckConstraint("CK_Jogos_GolosCasa", "[GolosCasa] >= 0");
                    table.CheckConstraint("CK_Jogos_GolosFora", "[GolosFora] >= 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Jogos_CodigoJogo",
                table: "Jogos",
                column: "CodigoJogo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Jogos");
        }
    }
}
