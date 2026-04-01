# Order Management — CQRS + Event Sourcing com .NET 8 e MediatR

Projeto final do curso **CQRS + Event Sourcing com .NET + MediatR** da plataforma DestinoDev.

## Sobre o projeto

Sistema de gestão de pedidos implementado com os padrões CQRS e Event Sourcing usando:

- **.NET 8** — ASP.NET Core Web API
- **MediatR 12** — pipeline CQRS com Commands, Queries e Pipeline Behaviors
- **FluentValidation** — validação automática de commands
- **Entity Framework Core 8 + Npgsql** — persistência em PostgreSQL
- **PostgreSQL 16** — Event Store customizado + Read Models
- **Outbox Pattern** — publicação garantida de domain events
- **xUnit + FluentAssertions** — testes unitários e de integração
- **Testcontainers** — testes de integração com banco real

## Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/)
- [Docker Compose](https://docs.docker.com/compose/)

## Como executar

### 1. Clonar o repositório

```bash
git clone <url-do-repositorio>
cd order-management-cqrs-eventsourcing
```

### 2. Configurar variáveis de ambiente

```bash
cp .env.example .env
# Edite .env se necessário
```

### 3. Subir o banco de dados

```bash
docker-compose up -d postgres
```

### 4. Aplicar migrations

```bash
dotnet ef database update --project src/OrderManagement.Infrastructure --startup-project src/OrderManagement.Api
```

### 5. Iniciar a API

```bash
dotnet run --project src/OrderManagement.Api
```

A API estará disponível em `http://localhost:5000`. Swagger em `http://localhost:5000/swagger`.

### 6. Executar testes

```bash
dotnet test
```

## Arquitetura

```
src/
├── OrderManagement.Api/              # Controllers, Program.cs, configurações
├── OrderManagement.Application/      # Commands, Queries, Behaviors, Projections
├── OrderManagement.Domain/           # Aggregates, Events, Abstrações de domínio
└── OrderManagement.Infrastructure/   # EF Core, Event Store, Repositórios, Workers
tests/
├── OrderManagement.UnitTests/        # Testes unitários do domínio
└── OrderManagement.IntegrationTests/ # Testes de integração com Testcontainers
```

## Fluxo de uma operação

```
HTTP Request
  → Controller
  → ISender.Send(Command)
  → [LoggingBehavior] → [ValidationBehavior]
  → CommandHandler
    → OrderRepository.GetByIdAsync()
      → PostgresEventStore.GetEventsAsync()
      → Order.LoadFromHistory(events)
    → order.Ship(trackingCode)  ← novo evento gerado
    → OrderRepository.SaveAsync()
      → BEGIN TRANSACTION
      → PostgresEventStore.AppendEventsAsync()
      → OutboxMessages.Add(event)
      → COMMIT
  → OutboxWorker (background)
    → Lê OutboxMessages não processados
    → IPublisher.Publish(event)
    → OrderProjections.Handle(event)
      → Atualiza Read DB
    → Marca como processado
```

## Endpoints da API

| Método | Rota | Descrição |
|--------|------|-----------|
| POST | /api/orders | Criar pedido |
| GET | /api/orders | Listar pedidos (paginado) |
| GET | /api/orders/{id} | Buscar pedido por ID |
| POST | /api/orders/{id}/ship | Enviar pedido |
| DELETE | /api/orders/{id} | Cancelar pedido |

## Tecnologias e padrões abordados

- **CQRS** com separação completa de Write/Read sides
- **Event Sourcing** com PostgreSQL como Event Store
- **Outbox Pattern** para entrega garantida de eventos
- **Pipeline Behaviors** para cross-cutting concerns
- **Domain Events** publicados via MediatR
- **Optimistic Concurrency** no Event Store
- **Idempotência** nos projection handlers
- **Eventual Consistency** gerenciada
