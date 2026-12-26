using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Emprestimos.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class IsbnBusca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "isbn_busca",
                table: "livros",
                type: "character varying(13)",
                maxLength: 13,
                nullable: false,
                defaultValue: "");

            // Livros existentes: a coluna de busca nasce igual ao ISBN.
            migrationBuilder.Sql("UPDATE livros SET isbn_busca = isbn");

            migrationBuilder.CreateIndex(
                name: "ix_livros_isbn_busca",
                table: "livros",
                column: "isbn_busca");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_livros_isbn_busca",
                table: "livros");

            migrationBuilder.DropColumn(
                name: "isbn_busca",
                table: "livros");
        }
    }
}
