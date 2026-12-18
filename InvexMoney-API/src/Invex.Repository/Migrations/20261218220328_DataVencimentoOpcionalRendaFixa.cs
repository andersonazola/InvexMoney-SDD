using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invex.Repository.Migrations
{
    /// <inheritdoc />
    public partial class DataVencimentoOpcionalRendaFixa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "DataVencimento",
                table: "AplicacoesRendaFixa",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "date");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_CriarAplicacaoRendaFixa
    @UsuarioId INT,
    @NomeTitulo NVARCHAR(120),
    @TipoAplicacao INT,
    @TipoIndexador INT,
    @TaxaContratada DECIMAL(18,4),
    @ValorAplicado DECIMAL(18,2),
    @DataAplicacao DATE,
    @DataVencimento DATE = NULL,
    @DataResgate DATE = NULL,
    @ValorResgatado DECIMAL(18,2) = NULL,
    @DataCriacao DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.AplicacoesRendaFixa
        (UsuarioId, NomeTitulo, TipoAplicacao, TipoIndexador, TaxaContratada, ValorAplicado,
         DataAplicacao, DataVencimento, DataResgate, ValorResgatado, DataCriacao)
    VALUES
        (@UsuarioId, @NomeTitulo, @TipoAplicacao, @TipoIndexador, @TaxaContratada, @ValorAplicado,
         @DataAplicacao, @DataVencimento, @DataResgate, @ValorResgatado, @DataCriacao);

    SELECT CAST(SCOPE_IDENTITY() AS INT);
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_AtualizarAplicacaoRendaFixa
    @Id INT,
    @UsuarioId INT,
    @NomeTitulo NVARCHAR(120),
    @TipoAplicacao INT,
    @TipoIndexador INT,
    @TaxaContratada DECIMAL(18,4),
    @ValorAplicado DECIMAL(18,2),
    @DataAplicacao DATE,
    @DataVencimento DATE = NULL,
    @DataResgate DATE = NULL,
    @ValorResgatado DECIMAL(18,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.AplicacoesRendaFixa
    SET
        NomeTitulo = @NomeTitulo,
        TipoAplicacao = @TipoAplicacao,
        TipoIndexador = @TipoIndexador,
        TaxaContratada = @TaxaContratada,
        ValorAplicado = @ValorAplicado,
        DataAplicacao = @DataAplicacao,
        DataVencimento = @DataVencimento,
        DataResgate = @DataResgate,
        ValorResgatado = @ValorResgatado
    WHERE Id = @Id AND UsuarioId = @UsuarioId;

    SELECT @@ROWCOUNT;
END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "DataVencimento",
                table: "AplicacoesRendaFixa",
                type: "date",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_CriarAplicacaoRendaFixa
    @UsuarioId INT,
    @NomeTitulo NVARCHAR(120),
    @TipoAplicacao INT,
    @TipoIndexador INT,
    @TaxaContratada DECIMAL(18,4),
    @ValorAplicado DECIMAL(18,2),
    @DataAplicacao DATE,
    @DataVencimento DATE,
    @DataResgate DATE = NULL,
    @ValorResgatado DECIMAL(18,2) = NULL,
    @DataCriacao DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.AplicacoesRendaFixa
        (UsuarioId, NomeTitulo, TipoAplicacao, TipoIndexador, TaxaContratada, ValorAplicado,
         DataAplicacao, DataVencimento, DataResgate, ValorResgatado, DataCriacao)
    VALUES
        (@UsuarioId, @NomeTitulo, @TipoAplicacao, @TipoIndexador, @TaxaContratada, @ValorAplicado,
         @DataAplicacao, @DataVencimento, @DataResgate, @ValorResgatado, @DataCriacao);

    SELECT CAST(SCOPE_IDENTITY() AS INT);
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_AtualizarAplicacaoRendaFixa
    @Id INT,
    @UsuarioId INT,
    @NomeTitulo NVARCHAR(120),
    @TipoAplicacao INT,
    @TipoIndexador INT,
    @TaxaContratada DECIMAL(18,4),
    @ValorAplicado DECIMAL(18,2),
    @DataAplicacao DATE,
    @DataVencimento DATE,
    @DataResgate DATE = NULL,
    @ValorResgatado DECIMAL(18,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.AplicacoesRendaFixa
    SET
        NomeTitulo = @NomeTitulo,
        TipoAplicacao = @TipoAplicacao,
        TipoIndexador = @TipoIndexador,
        TaxaContratada = @TaxaContratada,
        ValorAplicado = @ValorAplicado,
        DataAplicacao = @DataAplicacao,
        DataVencimento = @DataVencimento,
        DataResgate = @DataResgate,
        ValorResgatado = @ValorResgatado
    WHERE Id = @Id AND UsuarioId = @UsuarioId;

    SELECT @@ROWCOUNT;
END;");
        }
    }
}
