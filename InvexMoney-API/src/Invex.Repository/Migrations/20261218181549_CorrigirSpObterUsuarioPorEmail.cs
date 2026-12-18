using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Invex.Repository.Migrations
{
    /// <inheritdoc />
    public partial class CorrigirSpObterUsuarioPorEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Projeta UsuarioId AS Id para o Dapper preencher Usuario.Id no Login e o JWT emitir o ID real na claim "sub".
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ObterUsuarioPorEmail
    @Email NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        UsuarioId AS Id,
        Nome,
        Email,
        Senha,
        DataCriacao
    FROM dbo.Usuarios
    WHERE Email = @Email;
END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE dbo.sp_ObterUsuarioPorEmail
    @Email NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        UsuarioId,
        Nome,
        Email,
        Senha,
        DataCriacao
    FROM dbo.Usuarios
    WHERE Email = @Email;
END;");
        }
    }
}
