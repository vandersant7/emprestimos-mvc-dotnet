using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Emprestimos.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class BuscaCatalogo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "autor_busca",
                table: "livros",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "categoria_busca",
                table: "livros",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "titulo_busca",
                table: "livros",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");


            // Preenche as colunas normalizadas dos livros já existentes
            // (minúsculas e sem acentos, como faz o domínio daqui em diante).
            migrationBuilder.Sql(
                "UPDATE livros SET " +
                "titulo_busca = translate(lower(titulo), 'áàâãäéèêëíìîïóòôõöúùûüçñ', 'aaaaaeeeeiiiiooooouuuucn'), " +
                "autor_busca = translate(lower(autor), 'áàâãäéèêëíìîïóòôõöúùûüçñ', 'aaaaaeeeeiiiiooooouuuucn'), " +
                "categoria_busca = translate(lower(categoria), 'áàâãäéèêëíìîïóòôõöúùûüçñ', 'aaaaaeeeeiiiiooooouuuucn')");

            migrationBuilder.CreateIndex(
                name: "ix_livros_autor_busca",
                table: "livros",
                column: "autor_busca");

            migrationBuilder.CreateIndex(
                name: "ix_livros_categoria_busca",
                table: "livros",
                column: "categoria_busca");

            migrationBuilder.CreateIndex(
                name: "ix_livros_titulo_busca",
                table: "livros",
                column: "titulo_busca");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_livros_autor_busca",
                table: "livros");

            migrationBuilder.DropIndex(
                name: "ix_livros_categoria_busca",
                table: "livros");

            migrationBuilder.DropIndex(
                name: "ix_livros_titulo_busca",
                table: "livros");

            migrationBuilder.DropColumn(
                name: "autor_busca",
                table: "livros");

            migrationBuilder.DropColumn(
                name: "categoria_busca",
                table: "livros");

            migrationBuilder.DropColumn(
                name: "titulo_busca",
                table: "livros");
        }
    }
}
