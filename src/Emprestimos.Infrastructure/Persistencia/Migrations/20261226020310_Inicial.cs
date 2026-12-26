using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Emprestimos.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "livros",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    titulo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    autor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    isbn = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    ano_publicacao = table.Column<int>(type: "integer", nullable: false),
                    categoria = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    quantidade_total = table.Column<int>(type: "integer", nullable: false),
                    quantidade_disponivel = table.Column<int>(type: "integer", nullable: false),
                    excluido = table.Column<bool>(type: "boolean", nullable: false),
                    criado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    atualizado_em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_livros", x => x.id);
                    table.CheckConstraint("ck_livros_ano_publicacao", "ano_publicacao >= 1500");
                    table.CheckConstraint("ck_livros_quantidade_disponivel", "quantidade_disponivel >= 0 AND quantidade_disponivel <= quantidade_total");
                    table.CheckConstraint("ck_livros_quantidade_total", "quantidade_total >= 1");
                });

            migrationBuilder.CreateTable(
                name: "emprestimos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    livro_id = table.Column<Guid>(type: "uuid", nullable: false),
                    leitor_id = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    data_emprestimo = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    data_prevista_devolucao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    data_devolucao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    renovacoes_utilizadas = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emprestimos", x => x.id);
                    table.CheckConstraint("ck_emprestimos_datas", "data_prevista_devolucao > data_emprestimo AND (data_devolucao IS NULL OR data_devolucao >= data_emprestimo)");
                    table.CheckConstraint("ck_emprestimos_renovacoes", "renovacoes_utilizadas >= 0");
                    table.ForeignKey(
                        name: "FK_emprestimos_livros_livro_id",
                        column: x => x.livro_id,
                        principalTable: "livros",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_emprestimos_data_prevista_devolucao",
                table: "emprestimos",
                column: "data_prevista_devolucao");

            migrationBuilder.CreateIndex(
                name: "ix_emprestimos_leitor_status",
                table: "emprestimos",
                columns: new[] { "leitor_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_emprestimos_livro_status",
                table: "emprestimos",
                columns: new[] { "livro_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_livros_isbn_unico",
                table: "livros",
                column: "isbn",
                unique: true,
                filter: "excluido = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "emprestimos");

            migrationBuilder.DropTable(
                name: "livros");
        }
    }
}
