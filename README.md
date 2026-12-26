# Empréstimos de Livros

[![CI](https://github.com/vandersant7/emprestimos-mvc-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/vandersant7/emprestimos-mvc-dotnet/actions/workflows/ci.yml)

Sistema de gestão de empréstimos de livros em **ASP.NET Core MVC (.NET 10)**,
com Clean Architecture enxuta, ASP.NET Core Identity com papéis **Admin** e
**Leitor**, EF Core e PostgreSQL. Interface em português, regras de
empréstimo aplicadas no domínio e suíte de testes rodando contra PostgreSQL
real no CI.

> O badge acima passa a exibir o status quando o repositório estiver público.

![Painel do administrador](docs/screenshots/dashboard.png)

| Catálogo de livros | Meus empréstimos |
| --- | --- |
| ![Catálogo](docs/screenshots/catalogo.png) | ![Meus empréstimos](docs/screenshots/meus-emprestimos.png) |

<p align="center">
  <img src="docs/screenshots/dashboard-mobile.png" alt="Painel do administrador no celular" width="320">
</p>

## Funcionalidades

### Leitor

- Cadastro e login próprios (quem se registra entra como Leitor).
- Catálogo com busca por título, autor ou ISBN **sem diferenciar acento nem
  caixa**, filtros por categoria e disponibilidade, ordenação e paginação.
- Emprestar exemplares disponíveis para si, dentro das regras abaixo.
- Área própria com resumo, alerta de atraso, próximo vencimento e renovação.
- Meus empréstimos: ativos com prazo restante/atraso e histórico completo.
  Um leitor nunca acessa o empréstimo de outro — nem pelo endereço direto.

### Admin

- Painel com indicadores reais do acervo: livros, exemplares disponíveis,
  empréstimos ativos, atrasados, vencendo em até 3 dias e leitores.
- Listas acionáveis de atrasados, próximos vencimentos, devoluções recentes
  e livros mais emprestados, com links para as telas filtradas.
- CRUD completo do catálogo (criar, editar, detalhes com histórico e
  exclusão lógica com confirmação).
- Emprestar para qualquer leitor, renovar e registrar devoluções.
- Lista gerencial de empréstimos com filtro por situação
  (ativos, atrasados, devolvidos).

## Regras de empréstimo

- Prazo de **14 dias** por empréstimo.
- **1 renovação** de mais 14 dias, contada a partir da data prevista
  vigente; não é possível renovar empréstimo atrasado ou já renovado.
- Quem tem empréstimo **atrasado fica bloqueado** para novos empréstimos
  até devolver.
- Limite de **3 empréstimos ativos** por leitor.
- A disponibilidade é baixada e reposta na mesma transação do empréstimo e
  da devolução; dois pedidos simultâneos pelo último exemplar não passam —
  o segundo recebe uma mensagem amigável de conflito.
- "Atrasado" é calculado a partir do prazo, nunca gravado como status.
- Livro com empréstimo ativo não pode ser excluído; a exclusão é lógica
  (o livro sai do catálogo e das buscas, o histórico é preservado).
- ISBN é validado pelo dígito verificador (ISBN-10 e ISBN-13) e único
  entre os livros não excluídos; a quantidade total nunca fica abaixo dos
  exemplares emprestados, e editar o total não reseta a disponibilidade.

## Arquitetura

```mermaid
flowchart TD
    Web["Emprestimos.Web<br/>ASP.NET Core MVC · pt-BR<br/>controllers finos e ViewModels"]
    App["Emprestimos.Application<br/>casos de uso e contratos<br/>resultado tipado, sem MediatR"]
    Domain["Emprestimos.Domain<br/>Livro, Emprestimo, ISBN<br/>regras puras, zero dependências"]
    Infra["Emprestimos.Infrastructure<br/>EF Core, Identity, seed<br/>repositórios específicos"]
    DB[("PostgreSQL 17")]
    Tests["Emprestimos.Tests<br/>domínio, aplicação e integração"]

    Web --> App
    Web --> Infra
    Infra --> App
    App --> Domain
    Infra --> DB
    Tests --> Web
    Tests --> App
    Tests --> Domain
```

As dependências apontam para dentro: o domínio não conhece EF Core, web nem
Identity. A aplicação orquestra os casos de uso por contratos próprios —
sem CQRS/MediatR e sem repositório genérico sobre o EF Core, que já é uma
unidade de trabalho.

### Decisões técnicas

- **Domínio rico**: `Livro` e `Emprestimo` protegem as próprias invariantes
  (disponibilidade entre 0 e o total, prazo, renovação única, atraso
  calculado, datas sempre em UTC vindas de `TimeProvider` injetado).
- **Erros de regra como resultado tipado** (`Resultado`/`Resultado<T>` com
  código estável); exceção só para o inesperado. A interface traduz cada
  código para uma mensagem clara em português, no campo certo do formulário.
- **Busca sem acento sem extensão do banco**: colunas normalizadas
  (`titulo_busca`, `autor_busca`, `categoria_busca`, `isbn_busca`) mantidas
  pelo próprio domínio, com índice. A consulta é um `Contains` simples que
  traduz para SQL no PostgreSQL e se comporta igual nos testes — sem
  depender da extensão `unaccent`.
- **Concorrência otimista com `xmin`**: a coluna de sistema do PostgreSQL é
  o token de concorrência do livro; o conflito vira mensagem amigável em
  vez de erro 500.
- **Identity de verdade**: papéis Admin/Leitor, políticas de autorização no
  servidor, lockout após 5 tentativas, mensagens genéricas que não revelam
  se uma conta existe, cookie HttpOnly/SameSite e anti-forgery em todos os
  POSTs.
- **Testes contra PostgreSQL real**: a mesma suíte roda com banco em memória
  no dia a dia e, com uma variável de ambiente, contra PostgreSQL de verdade
  (migrations em banco vazio, busca no SQL real, índice único de ISBN e a
  concorrência do último exemplar com dois contextos simultâneos). Foi assim
  que um bug real de tradução SQL na busca por ISBN apareceu e foi corrigido
  antes de chegar ao CI.
- **Build sem warnings** (`TreatWarningsAsErrors`), formatação verificada e
  pacotes vulneráveis barrando o CI.

## Rodar com Docker (recomendado)

Pré-requisito: Docker com o plugin Compose.

```bash
docker compose up --build
```

Abra <http://localhost:8080>. O compose sobe a aplicação e o PostgreSQL,
aplica as migrations e cria dados de demonstração (8 livros clássicos,
contas e empréstimos de exemplo nos três estados: dentro do prazo, perto do
vencimento e atrasado):

| Conta | Senha | Papel |
| --- | --- | --- |
| `admin@emprestimos.local` | `AdminDemo1` | Admin |
| `leitor@emprestimos.local` | `LeitorDemo1` | Leitor |

> As senhas acima e os demais valores padrão do `docker-compose.yml` são
> **apenas para demonstração local**. Para qualquer uso além da sua máquina,
> defina as variáveis num arquivo `.env` (veja `.env.example`) com senhas
> próprias e sirva atrás de HTTPS. As portas são publicadas só em
> `127.0.0.1` por padrão.

Para parar e apagar os dados da demonstração:

```bash
docker compose down --volumes
```

A saúde da aplicação pode ser consultada em
<http://localhost:8080/health> (responde só `ok` ou erro, sem detalhes). A
imagem roda com usuário não-root e healthcheck próprio, sem `curl`/`wget`.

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

Fora de desenvolvimento, migrations e seed demo só rodam com flags
explícitas (`Inicializacao__AplicarMigrations`,
`Inicializacao__SeedDemo`) — produção não é enfraquecida silenciosamente.

## Testes

São **93 testes**: domínio, aplicação com relógio falso e integração HTTP
(fluxo completo emprestar → renovar → devolver, barreiras por papel,
dashboard, catálogo).

```bash
dotnet test
```

Sem nenhuma configuração, a suíte roda com banco em memória e os 5 testes
específicos de PostgreSQL são pulados. Para rodar tudo contra um PostgreSQL
real (como o CI faz), defina a connection string de um servidor onde seu
usuário pode criar bancos descartáveis:

```bash
export EMPRESTIMOS_TESTES_POSTGRES='Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=sua-senha'
dotnet test
```

O CI (`.github/workflows/ci.yml`) roda em push e pull request com dois
jobs: build Release com formatação e pacotes vulneráveis verificados +
testes contra PostgreSQL 17, e `docker compose up` do zero com login real
da conta demo e conferência do painel.

## Estrutura

```text
src/
  Emprestimos.Domain/          regras de negócio, sem dependências
  Emprestimos.Application/     casos de uso e contratos
  Emprestimos.Infrastructure/  EF Core, PostgreSQL, Identity, seed
  Emprestimos.Web/             ASP.NET Core MVC (pt-BR)
tests/
  Emprestimos.Tests/           domínio, aplicação e integração
docs/screenshots/              prints usados neste README
Dockerfile                     imagem multi-stage, usuário não-root
docker-compose.yml             aplicação + PostgreSQL com seed demo
```

## Segurança

- Senhas só pelo ASP.NET Core Identity (PBKDF2), nunca em texto puro nem
  fixas no código; contas de demonstração existem apenas com senhas
  configuradas por ambiente e rotuladas como demonstração local.
- Autorização por políticas no servidor em todas as telas e ações; a posse
  do empréstimo é conferida no serviço, não só escondendo botões.
- Anti-forgery global nos POSTs, `returnUrl` apenas local (sem open
  redirect), mensagens genéricas de login/cadastro e lockout.
- Cookie HttpOnly, SameSite=Lax e Secure fora de desenvolvimento;
  cabeçalhos `Content-Security-Policy`, `X-Content-Type-Options`,
  `X-Frame-Options` e `Referrer-Policy`.
- Segredos fora do código: connection string e senhas por ambiente ou
  user-secrets; `.env`, `*.db`, `bin/` e `obj/` fora do versionamento.
- Logs sem dado pessoal nem senha; página de erro sem detalhe interno.

## Limitações conhecidas

- Sem multas em dinheiro, reservas/fila de espera, envio de e-mail,
  código de barras/QR, API REST pública ou aplicativo móvel — fora do
  escopo deste ciclo, por decisão.
- Não há tela de gestão de leitores (criar Admin é via seed/configuração) nem
  confirmação de e-mail ou recuperação de senha.
- A demonstração do compose usa HTTP em `localhost`; uma hospedagem real
  precisa de HTTPS, senhas próprias no `.env` e backup do volume do banco.
- Os prints e os dados de exemplo são de demonstração; nenhum dado real de
  leitor ou acervo acompanha o projeto.

## Próximos passos

- Recuperação de senha e confirmação de e-mail.
- Reservas com fila quando todos os exemplares estiverem emprestados.
- Notificação de vencimento próximo e de atraso.
- Gestão de leitores pelo Admin e relatórios de circulação.
- Demo hospedada com HTTPS e dados de demonstração reiniciáveis.
