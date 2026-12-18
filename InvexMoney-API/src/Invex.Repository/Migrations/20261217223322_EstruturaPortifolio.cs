using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invex.Repository.Migrations
{
    /// <inheritdoc />
    public partial class EstruturaPortifolio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AplicacoesRendaFixa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    NomeTitulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    TipoAplicacao = table.Column<int>(type: "int", nullable: false),
                    TipoIndexador = table.Column<int>(type: "int", nullable: false),
                    TaxaContratada = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ValorAplicado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DataAplicacao = table.Column<DateTime>(type: "date", nullable: false),
                    DataVencimento = table.Column<DateTime>(type: "date", nullable: false),
                    DataResgate = table.Column<DateTime>(type: "date", nullable: true),
                    ValorResgatado = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicacoesRendaFixa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AplicacoesRendaFixa_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TransacoesRendaVariavel",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Ticker = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    NomeAtivo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Categoria = table.Column<int>(type: "int", nullable: false),
                    TipoOperacao = table.Column<int>(type: "int", nullable: false),
                    DataOperacao = table.Column<DateTime>(type: "date", nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(18,6)", nullable: false),
                    PrecoUnitario = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransacoesRendaVariavel", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransacoesRendaVariavel_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacoesRendaFixa_Usuario_Data",
                table: "AplicacoesRendaFixa",
                columns: new[] { "UsuarioId", "DataAplicacao" });

            migrationBuilder.CreateIndex(
                name: "IX_TransacoesRendaVariavel_Usuario_Ticker_Data",
                table: "TransacoesRendaVariavel",
                columns: new[] { "UsuarioId", "Ticker", "DataOperacao", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacoesRendaFixa");

            migrationBuilder.DropTable(
                name: "TransacoesRendaVariavel");
        }
    }
}
