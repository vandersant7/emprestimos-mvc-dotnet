# syntax=docker/dockerfile:1

# ---- Build: SDK completo só nesta etapa ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia primeiro só os projetos e arquivos de build: o restore fica em
# cache enquanto nenhum .csproj mudar.
COPY Directory.Build.props ./
COPY src/Emprestimos.Domain/Emprestimos.Domain.csproj src/Emprestimos.Domain/
COPY src/Emprestimos.Application/Emprestimos.Application.csproj src/Emprestimos.Application/
COPY src/Emprestimos.Infrastructure/Emprestimos.Infrastructure.csproj src/Emprestimos.Infrastructure/
COPY src/Emprestimos.Web/Emprestimos.Web.csproj src/Emprestimos.Web/
RUN dotnet restore src/Emprestimos.Web/Emprestimos.Web.csproj

COPY src/ src/
RUN dotnet publish src/Emprestimos.Web/Emprestimos.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# ---- Runtime: só o ASP.NET Core, sem SDK ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Usuário não-root já existente na imagem (app, uid 1654). A pasta de
# chaves é criada com o dono certo para o volume do compose herdar.
RUN mkdir -p /app/keys && chown app:app /app/keys
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0 \
    DataProtection__KeysPath=/app/keys
EXPOSE 8080
USER app

# O próprio binário consulta o /health (sem curl/wget na imagem).
HEALTHCHECK --interval=15s --timeout=10s --start-period=30s --retries=3 \
    CMD ["dotnet", "Emprestimos.Web.dll", "--healthcheck"]

ENTRYPOINT ["dotnet", "Emprestimos.Web.dll"]
