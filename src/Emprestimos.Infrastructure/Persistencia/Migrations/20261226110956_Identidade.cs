using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Emprestimos.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class Identidade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "papeis",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    nome = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    nome_normalizado = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    selo_concorrencia = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_papeis", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sobrenome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    nome_usuario = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    nome_usuario_normalizado = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_normalizado = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmado = table.Column<bool>(type: "boolean", nullable: false),
                    senha_hash = table.Column<string>(type: "text", nullable: true),
                    selo_seguranca = table.Column<string>(type: "text", nullable: true),
                    selo_concorrencia = table.Column<string>(type: "text", nullable: true),
                    telefone = table.Column<string>(type: "text", nullable: true),
                    telefone_confirmado = table.Column<bool>(type: "boolean", nullable: false),
                    dois_fatores_habilitado = table.Column<bool>(type: "boolean", nullable: false),
                    bloqueio_ate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    bloqueio_habilitado = table.Column<bool>(type: "boolean", nullable: false),
                    tentativas_falhas = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "papel_reivindicacoes",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    papel_id = table.Column<string>(type: "text", nullable: false),
                    tipo = table.Column<string>(type: "text", nullable: true),
                    valor = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_papel_reivindicacoes", x => x.id);
                    table.ForeignKey(
                        name: "FK_papel_reivindicacoes_papeis_papel_id",
                        column: x => x.papel_id,
                        principalTable: "papeis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_logins",
                columns: table => new
                {
                    provedor = table.Column<string>(type: "text", nullable: false),
                    chave_provedor = table.Column<string>(type: "text", nullable: false),
                    nome_exibicao_provedor = table.Column<string>(type: "text", nullable: true),
                    usuario_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario_logins", x => new { x.provedor, x.chave_provedor });
                    table.ForeignKey(
                        name: "FK_usuario_logins_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_papeis",
                columns: table => new
                {
                    usuario_id = table.Column<string>(type: "text", nullable: false),
                    papel_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario_papeis", x => new { x.usuario_id, x.papel_id });
                    table.ForeignKey(
                        name: "FK_usuario_papeis_papeis_papel_id",
                        column: x => x.papel_id,
                        principalTable: "papeis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_usuario_papeis_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_reivindicacoes",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    usuario_id = table.Column<string>(type: "text", nullable: false),
                    tipo = table.Column<string>(type: "text", nullable: true),
                    valor = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario_reivindicacoes", x => x.id);
                    table.ForeignKey(
                        name: "FK_usuario_reivindicacoes_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_tokens",
                columns: table => new
                {
                    usuario_id = table.Column<string>(type: "text", nullable: false),
                    provedor = table.Column<string>(type: "text", nullable: false),
                    nome = table.Column<string>(type: "text", nullable: false),
                    valor = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario_tokens", x => new { x.usuario_id, x.provedor, x.nome });
                    table.ForeignKey(
                        name: "FK_usuario_tokens_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_papeis_nome_normalizado",
                table: "papeis",
                column: "nome_normalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_papel_reivindicacoes_papel_id",
                table: "papel_reivindicacoes",
                column: "papel_id");

            migrationBuilder.CreateIndex(
                name: "IX_usuario_logins_usuario_id",
                table: "usuario_logins",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_usuario_papeis_papel_id",
                table: "usuario_papeis",
                column: "papel_id");

            migrationBuilder.CreateIndex(
                name: "IX_usuario_reivindicacoes_usuario_id",
                table: "usuario_reivindicacoes",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_email_normalizado",
                table: "usuarios",
                column: "email_normalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_usuarios_nome_usuario_normalizado",
                table: "usuarios",
                column: "nome_usuario_normalizado",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_emprestimos_leitor",
                table: "emprestimos",
                column: "leitor_id",
                principalTable: "usuarios",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_emprestimos_leitor",
                table: "emprestimos");

            migrationBuilder.DropTable(
                name: "papel_reivindicacoes");

            migrationBuilder.DropTable(
                name: "usuario_logins");

            migrationBuilder.DropTable(
                name: "usuario_papeis");

            migrationBuilder.DropTable(
                name: "usuario_reivindicacoes");

            migrationBuilder.DropTable(
                name: "usuario_tokens");

            migrationBuilder.DropTable(
                name: "papeis");

            migrationBuilder.DropTable(
                name: "usuarios");
        }
    }
}
