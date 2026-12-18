using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invex.Repository.Migrations
{
    /// <inheritdoc />
    public partial class StoredProceduresPortifolio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // -----------------------------------------------------------------
            // Transações de Renda Variável (B3)
            // -----------------------------------------------------------------

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_CriarTransacaoRendaVariavel
    @UsuarioId INT,
    @Ticker NVARCHAR(12),
    @NomeAtivo NVARCHAR(120),
    @Categoria INT,
    @TipoOperacao INT,
    @DataOperacao DATE,
    @Quantidade DECIMAL(18,6),
    @PrecoUnitario DECIMAL(18,4),
    @DataCriacao DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.TransacoesRendaVariavel
        (UsuarioId, Ticker, NomeAtivo, Categoria, TipoOperacao, DataOperacao, Quantidade, PrecoUnitario, DataCriacao)
    VALUES
        (@UsuarioId, @Ticker, @NomeAtivo, @Categoria, @TipoOperacao, @DataOperacao, @Quantidade, @PrecoUnitario, @DataCriacao);

    SELECT CAST(SCOPE_IDENTITY() AS INT);
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_AtualizarTransacaoRendaVariavel
    @Id INT,
    @UsuarioId INT,
    @Ticker NVARCHAR(12),
    @NomeAtivo NVARCHAR(120),
    @Categoria INT,
    @TipoOperacao INT,
    @DataOperacao DATE,
    @Quantidade DECIMAL(18,6),
    @PrecoUnitario DECIMAL(18,4)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TransacoesRendaVariavel
    SET
        Ticker = @Ticker,
        NomeAtivo = @NomeAtivo,
        Categoria = @Categoria,
        TipoOperacao = @TipoOperacao,
        DataOperacao = @DataOperacao,
        Quantidade = @Quantidade,
        PrecoUnitario = @PrecoUnitario
    WHERE Id = @Id AND UsuarioId = @UsuarioId;

    SELECT @@ROWCOUNT;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ExcluirTransacaoRendaVariavel
    @Id INT,
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.TransacoesRendaVariavel
    WHERE Id = @Id AND UsuarioId = @UsuarioId;

    SELECT @@ROWCOUNT;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ObterTransacaoRendaVariavelPorId
    @Id INT,
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, UsuarioId, Ticker, NomeAtivo, Categoria, TipoOperacao, DataOperacao, Quantidade, PrecoUnitario, DataCriacao
    FROM dbo.TransacoesRendaVariavel
    WHERE Id = @Id AND UsuarioId = @UsuarioId;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ListarTransacoesRendaVariavelPorUsuario
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, UsuarioId, Ticker, NomeAtivo, Categoria, TipoOperacao, DataOperacao, Quantidade, PrecoUnitario, DataCriacao
    FROM dbo.TransacoesRendaVariavel
    WHERE UsuarioId = @UsuarioId
    ORDER BY DataOperacao ASC, TipoOperacao ASC, Id ASC;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ListarTransacoesRendaVariavelPorTicker
    @UsuarioId INT,
    @Ticker NVARCHAR(12)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, UsuarioId, Ticker, NomeAtivo, Categoria, TipoOperacao, DataOperacao, Quantidade, PrecoUnitario, DataCriacao
    FROM dbo.TransacoesRendaVariavel
    WHERE UsuarioId = @UsuarioId AND Ticker = @Ticker
    ORDER BY DataOperacao ASC, TipoOperacao ASC, Id ASC;
END;");

            // -----------------------------------------------------------------
            // Aplicações de Renda Fixa
            // -----------------------------------------------------------------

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

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ExcluirAplicacaoRendaFixa
    @Id INT,
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.AplicacoesRendaFixa
    WHERE Id = @Id AND UsuarioId = @UsuarioId;

    SELECT @@ROWCOUNT;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ObterAplicacaoRendaFixaPorId
    @Id INT,
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, UsuarioId, NomeTitulo, TipoAplicacao, TipoIndexador, TaxaContratada, ValorAplicado,
           DataAplicacao, DataVencimento, DataResgate, ValorResgatado, DataCriacao
    FROM dbo.AplicacoesRendaFixa
    WHERE Id = @Id AND UsuarioId = @UsuarioId;
END;");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ListarAplicacoesRendaFixaPorUsuario
    @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, UsuarioId, NomeTitulo, TipoAplicacao, TipoIndexador, TaxaContratada, ValorAplicado,
           DataAplicacao, DataVencimento, DataResgate, ValorResgatado, DataCriacao
    FROM dbo.AplicacoesRendaFixa
    WHERE UsuarioId = @UsuarioId
    ORDER BY DataAplicacao ASC, Id ASC;
END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_CriarTransacaoRendaVariavel;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_AtualizarTransacaoRendaVariavel;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ExcluirTransacaoRendaVariavel;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ObterTransacaoRendaVariavelPorId;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ListarTransacoesRendaVariavelPorUsuario;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ListarTransacoesRendaVariavelPorTicker;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_CriarAplicacaoRendaFixa;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_AtualizarAplicacaoRendaFixa;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ExcluirAplicacaoRendaFixa;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ObterAplicacaoRendaFixaPorId;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ListarAplicacoesRendaFixaPorUsuario;");
        }
    }
}
