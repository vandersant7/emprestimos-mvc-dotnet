# Empréstimos de Livros

Sistema de gestão de empréstimos de livros em ASP.NET Core MVC (.NET 10),
com Clean Architecture enxuta (Domain, Application, Infrastructure, Web),
ASP.NET Core Identity com papéis **Admin** e **Leitor**, EF Core e
PostgreSQL.

Regras de empréstimo: prazo de 14 dias, 1 renovação, bloqueio de novo
empréstimo para quem está atrasado e limite de 3 empréstimos ativos por
leitor.

## Rodar com Docker (recomendado)

Pré-requisito: Docker com o plugin Compose.

```bash
docker compose up --build
```

Abra <http://localhost:8080>. O compose sobe a aplicação e o PostgreSQL,
aplica as migrations e cria dados de demonstração (livros clássicos,
contas e empréstimos de exemplo):

| Conta | Senha | Papel |
| --- | --- | --- |
| `admin@emprestimos.local` | `AdminDemo1` | Admin |
| `leitor@emprestimos.local` | `LeitorDemo1` | Leitor |

> As senhas acima e os demais valores padrão do `docker-compose.yml` são
> **apenas para demonstração local**. Para qualquer uso além da sua
> máquina, defina as variáveis num arquivo `.env` (veja `.env.example`)
> com senhas próprias e sirva atrás de HTTPS.

Para parar e apagar os dados da demonstração:

```bash
docker compose down --volumes
```

A saúde da aplicação pode ser consultada em
<http://localhost:8080/health> (responde só `ok` ou erro, sem detalhes).

## Rodar em desenvolvimento (sem Docker da aplicação)

Pré-requisitos: SDK do .NET 10 e um PostgreSQL acessível. Com Docker, dá
para subir só o banco:

```bash
docker compose up postgres
dotnet run --project src/Emprestimos.Web
```

Em desenvolvimento, as migrations são aplicadas na subida e o seed de
demonstração cria os livros; as contas demo só são criadas se as senhas
forem definidas por variável de ambiente ou user-secrets:

```bash
export SeedDemo__AdminSenha='UmaSenhaForte1'
export SeedDemo__LeitorSenha='OutraSenhaForte1'
```

## Testes

```bash
dotnet test
```

Sem nenhuma configuração, a suíte roda com banco em memória e os testes
específicos de PostgreSQL são pulados. Para rodar tudo contra um
PostgreSQL real (como o CI faz), defina a connection string de um
servidor onde seu usuário pode criar bancos descartáveis:

```bash
export EMPRESTIMOS_TESTES_POSTGRES='Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=...'
dotnet test
```

## Estrutura

```text
src/
  Emprestimos.Domain/          regras de negócio, sem dependências
  Emprestimos.Application/     casos de uso e contratos
  Emprestimos.Infrastructure/  EF Core, PostgreSQL, Identity, seed
  Emprestimos.Web/             ASP.NET Core MVC (pt-BR)
tests/
  Emprestimos.Tests/           domínio, aplicação e integração
```
