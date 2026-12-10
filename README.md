<h1 align="center">📦 StockManager API (Controle de Estoque)</h1>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 9.0" />
  <img src="https://img.shields.io/badge/C%23-13.0-239120?logo=csharp&logoColor=white" alt="C# 13.0" />
  <img src="https://img.shields.io/badge/Next.js-16-000000?logo=next.js&logoColor=white" alt="Next.js" />
  <img src="https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black" alt="React" />
  <img src="https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoft-sql-server&logoColor=white" alt="SQL Server" />
  <img src="https://img.shields.io/badge/Docker-2496ED?logo=docker&logoColor=white" alt="Docker" />
  <img src="https://img.shields.io/badge/Clean_Architecture-Success" alt="Clean Architecture" />
</p>

## 🚀 Sobre o Projeto

O **StockManager** é um sistema completo (Fullstack) de controle de estoque. O back-end (API) foi projetado focando em alta coesão, baixo acoplamento e adoção das melhores práticas de mercado (SOLID e Design Patterns), garantindo que as regras de negócios de inventário sejam rigorosamente mantidas. O front-end é uma aplicação web moderna e responsiva construída para oferecer a melhor experiência de usuário na gestão do inventário.

---

## 🏗️ Arquitetura

Este projeto segue os princípios da **Clean Architecture** (Arquitetura Limpa), dividindo as responsabilidades em camadas bem definidas. Isso facilita a manutenção, permite a testabilidade automatizada contínua e desacopla as regras de negócio de frameworks e bancos de dados.

* **Domain (Domínio):** O coração da aplicação. Contém as Entidades, Interfaces de Repositório e Regras de Negócios fundamentais. Não possui dependências de outras camadas.
* **Application (Aplicação):** Orquestra os fluxos da aplicação (Casos de Uso/Services), mapeia DTOs e define contratos. Implementa as lógicas que utilizam as entidades de domínio.
* **Infrastructure (Infraestrutura):** Lida com o mundo exterior. Implementa o acesso a dados (Entity Framework Core), configurações de banco de dados e integrações externas.
* **CrossCutting (Transversal):** Camada de suporte utilizada por toda a aplicação. Geralmente abriga configurações de Injeção de Dependência, utilitários globais, autenticação e provedores de criptografia.
* **API (Apresentação):** A porta de entrada do sistema. Expõe os endpoints REST (Controllers), gerencia rotas, middlewares, e validações iniciais.

---

## 📁 Estrutura de Pastas

A estrutura da solução é dividida entre o Back-end (Clean Architecture) e o Front-end:

```text
📦 ApiControleEstoque (Root)
 ┣ 📂 StockManager.API           # Controllers, Middlewares, Program.cs, appsettings.json
 ┣ 📂 StockManager.Application   # Services, Interfaces de Aplicação, DTOs, Mappers
 ┣ 📂 StockManager.CrossCutting  # Injeção de Dependência (IoC), Autenticação
 ┣ 📂 StockManager.Domain        # Entidades, Enums, Interfaces de Repositório
 ┣ 📂 frontend                   # Aplicação Web (Next.js, React, Tailwind CSS)
 ┣ 📂 StockManager.Infrastructure# Contexto (EF Core), Mapeamentos (Fluent API), Migrations
 ┣ 📂 StockManager.Tests         # Testes de Unidade e Integração (xUnit, Moq)
 ┣ 📜 docker-compose.yml         # SQL Server + API + Frontend
 ┣ 📜 StockManager.slnx          # Arquivo da Solução .NET
 ┗ 📜 Insomnia_StockManager.json # Collection de endpoints para testes via Insomnia
```

---

## 🛠️ Tecnologias e Frameworks

O projeto utiliza um stack moderno, focado em performance, segurança e confiabilidade:

### Back-end (API)
* **Linguagem:** C# (.NET 9.0)
* **Banco de Dados:** Microsoft SQL Server (via Docker)
* **ORM:** Entity Framework Core 9.0
* **Segurança e Autenticação:**
  * JWT (JSON Web Token) - Autenticação da API.
  * BCrypt.Net-Next - Hash e verificação segura de senhas.
* **Validação de Dados:** FluentValidation.AspNetCore
* **Mediator / CQRS:** MediatR
* **Testes Automatizados:** xUnit, Moq, FluentAssertions

### Front-end (Web)
* **Framework:** Next.js 16 (App Router)
* **Biblioteca UI:** React 19
* **Estilização e Componentes:** Tailwind CSS, shadcn/ui, Lucide React
* **Gerenciamento de Estado:** Zustand
* **Requisições HTTP:** Axios, TanStack React Query
* **Formulários e Validação:** React Hook Form, Zod
* **Gráficos:** Recharts

### Outros
* Docker & Docker Compose para conteinerização rápida de serviços de infra.

---

## ⚙️ Instalação e Execução (Docker — recomendado)

Tudo roda em containers: **SQL Server**, **API (.NET 9)** e **Frontend (Next.js)**. Não é preciso instalar .NET nem Node na máquina.

### Pré-requisitos
* [Docker Desktop](https://www.docker.com/products/docker-desktop) instalado e **em execução**.
* Portas livres: **1433** (SQL Server), **8080** (API) e **3000** (Frontend).
* ~4 GB livres em disco (imagens do SQL Server, .NET SDK e Node).

### Passo a passo

1. **Crie o arquivo `.env`** na raiz (se ainda não existir):
   ```powershell
   Copy-Item .env.example .env
   ```
   Edite os valores:
   | Variável | Regra |
   |---|---|
   | `DB_PASSWORD` | Política do SQL Server: 8+ caracteres com maiúscula, minúscula, número e símbolo. Senha fraca = container do banco não sobe. |
   | `DB_NAME` | Nome do banco (padrão `StockManagerDb`). |
   | `JWT_SECRET` | **Mínimo de 32 caracteres.** Sem ela a API se recusa a iniciar. |
   | `ADMIN_PASSWORD` | Opcional. Senha do admin criado no 1º start. Vazio = `Admin@123`. |

2. **Suba tudo:**
   ```powershell
   docker compose up -d --build
   ```
   O primeiro build demora alguns minutos. A ordem é automática: o banco sobe, passa no *healthcheck*, a API aplica as **migrations** e cria o usuário admin, e o frontend sobe por último.

3. **Acompanhe até a API ficar pronta:**
   ```powershell
   docker compose ps                 # db deve aparecer como "healthy"
   docker compose logs -f api        # espere "Now listening on: http://[::]:8080"
   ```

4. **Acesse:**
   | O quê | Endereço |
   |---|---|
   | Sistema (frontend) | http://localhost:3000 |
   | Swagger da API | http://localhost:8080/swagger |
   | Health check | http://localhost:8080/health |

   Login inicial: **admin@stockmanager.com** / **Admin@123** (ou o `ADMIN_PASSWORD` do `.env`).

### Comandos úteis
```powershell
docker compose logs -f api            # logs da API
docker compose restart api            # reinicia só a API
docker compose up -d --build api      # recompila a API após alterar código
docker compose up -d --build frontend # recompila o frontend após alterar código
docker compose down                   # para tudo (mantém os dados)
docker compose down -v                # para tudo e APAGA o banco (recomeça do zero)
```

> **Banco criado por versões antigas:** versões anteriores criavam o schema com `EnsureCreated`, sem histórico de migrations. Se a API falhar ao aplicar migrations ("There is already an object named..."), rode `docker compose down -v` e suba de novo.

---

## 🧪 Roteiro de testes manuais

Com o sistema no ar, este roteiro cobre os fluxos principais:

1. **Login**: entre com o admin. Teste também uma senha errada (deve aparecer "E-mail ou senha inválidos").
2. **Produtos > Novo**: cadastre 2 produtos (ex.: SKU `ARZ-001` e `FJ-001`). Deixe o código de barras vazio em ambos (antes isso quebrava por índice único).
3. **Produto duplicado**: tente cadastrar outro com SKU `ARZ-001`. Deve dar erro de conflito.
4. **Estoque > Entrada**: dê entrada no `ARZ-001` com lote `L1` (10 un, validade daqui a 1 mês) e lote `L2` (10 un, validade daqui a 6 meses).
5. **Lote com validade divergente**: nova entrada no lote `L1` com outra validade deve ser rejeitada.
6. **Estoque > Saída**: saída de 12 un do `ARZ-001`. No histórico devem aparecer **duas** saídas: 10 do `L1` (vence primeiro, regra FEFO) e 2 do `L2`.
7. **Saída maior que o saldo**: deve ser rejeitada com "Estoque insuficiente".
8. **Editar/Excluir produto**: edite o preço do `FJ-001` e depois exclua-o (sem saldo, então pode). Tentar excluir o `ARZ-001` (com saldo) deve ser bloqueado.
9. **Usuários**: crie um usuário *Employee*. Faça logout e entre com ele: o menu de usuários some e a edição de produto vira somente leitura.
10. **Desativar usuário**: como admin, desative o *Employee*. Ele não consegue mais logar.
11. **Relatórios**: confira estoque baixo, lotes vencidos e a exportação Excel.

### Testando pela API (Swagger)
1. Abra http://localhost:8080/swagger e execute `POST /api/auth/login` com `{"email":"admin@stockmanager.com","password":"Admin@123"}`.
2. Copie o `accessToken`, clique em **Authorize** e cole o token.
3. Teste os endpoints. A collection `Insomnia_StockManager.json` também pode ser importada no Insomnia.

### Principais endpoints
| Método | Rota | Acesso |
|---|---|---|
| POST | `/api/auth/login`, `/api/auth/refresh-token` | Público |
| GET | `/api/products`, `/api/products/{id}` | Autenticado |
| POST / PUT / DELETE | `/api/products`, `/api/products/{id}` | Admin |
| GET | `/api/categories` | Autenticado |
| POST | `/api/stock/entry`, `/api/stock/output` | Autenticado |
| GET | `/api/stock/movements?pageNumber=1&pageSize=50&productId=` | Autenticado |
| GET | `/api/reports/low-stock`, `/api/reports/expired`, `/api/reports/export/excel` | Autenticado |
| GET / POST / PUT | `/api/users`, `/api/users/{id}` | Admin |

---

## ✅ Testes automatizados

São dois projetos de teste:

| Projeto | O que cobre | Precisa de Docker? |
|---|---|---|
| `StockManager.Tests` (unitários) | Regras de estoque (FEFO, saldo insuficiente, lotes), autenticação, usuários e validações, com repositórios simulados (Moq) | Não |
| `StockManager.IntegrationTests` | A API completa (HTTP, JWT, EF Core) contra um **SQL Server real** criado pelo Testcontainers: migrations, índices únicos, soft delete, refresh token, permissões, FEFO e **concorrência** (RowVersion + retry automático nas saídas) | Sim (Docker Desktop aberto) |

```powershell
dotnet test                                   # todos
dotnet test StockManager.Tests                # só unitários (rápido, sem Docker)
dotnet test StockManager.IntegrationTests     # só integração (~1 min na 1ª vez, baixa a imagem do SQL Server)
```
> O projeto é **.NET 9**. Se sua máquina só tiver o runtime .NET 10, rode com roll-forward:
> `$env:DOTNET_ROLL_FORWARD="Major"; dotnet test`, ou instale o runtime 9 (`winget install Microsoft.DotNet.AspNetCore.9`).

Os testes de integração sobem um container de SQL Server temporário e o removem ao final; eles **não** usam nem alteram o banco do `docker compose`. O mesmo conjunto roda no CI (GitHub Actions) a cada PR.

---

## 🗃️ Migrations (desenvolvedores)

O `dotnet-ef` está registrado como ferramenta local do repositório (`dotnet-tools.json`):
```powershell
dotnet tool restore
$env:DOTNET_ROLL_FORWARD="Major"   # apenas se não houver o runtime .NET 9
dotnet ef migrations add NomeDaMigration -p StockManager.Infrastructure -s StockManager.Infrastructure
```
As migrations são aplicadas automaticamente quando a API inicia.

---

## 💻 Rodando sem Docker (opcional)

Requer o **.NET 9 SDK/Runtime** e **Node 20+**. Suba só o banco com `docker compose up -d db` e, em seguida:

```powershell
cd StockManager.API
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=StockManagerDb;User Id=sa;Password=SUA_SENHA;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Secret" "uma-chave-com-pelo-menos-32-caracteres!!"
dotnet run   # http://localhost:5071
```
No frontend, crie `frontend/.env.local` com `NEXT_PUBLIC_API_URL=http://localhost:5071/api` e rode `npm install && npm run dev`.

---

## 📈 Escalabilidade Futura

Graças à sua fundação em Clean Architecture, o projeto está altamente preparado para crescer e incorporar novas tecnologias e abordagens sem o risco de refatorações destrutivas severas:

1. **Microsserviços:** A lógica de domínio bem delimitada facilita a extração de contextos isolados (como separar o Gerenciamento de Usuários do Controle de Inventário) caso o tráfego escale agressivamente.
2. **Mensageria e Eventos (Event-Driven Architecture):** Implementação de brokers (RabbitMQ/Kafka) para disparar eventos assíncronos (ex: notificação quando o estoque de um produto atingir o nível mínimo ou auditoria de movimentações).
3. **CQRS (Command Query Responsibility Segregation):** Separação clara entre operações de leitura (Queries - otimizadas com Dapper ou bancos NoSQL/Redis) e gravação (Commands - processados pelo EF Core), aumentando brutalmente a performance em cenários de alta concorrência.
4. **Caching Distribuído:** Incorporação de Redis na camada de Aplicação/Infraestrutura para armazenar temporariamente listagens de produtos muito acessadas e reduzir o uso do banco de dados relacional.
5. **CI/CD:** Pipelines automatizados no GitHub Actions/Azure DevOps já podem ser facilmente encaixados graças à cobertura com xUnit e conteinerização baseada em Docker.
