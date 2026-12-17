# Reliable Event Delivery Lab

**Software Engineering Lab — Ruben Sahakyan**

## Overview

This project is a practical research experiment focused on reliable event delivery and consistency between a database and a message broker.

It demonstrates the Dual-Write Problem, explores different failure scenarios, and implements the Transactional Outbox Pattern as a solution.

## Technology Stack

- C# / .NET 8
- ASP.NET Core Web API
- .NET Worker Service
- Entity Framework Core
- PostgreSQL 18
- RabbitMQ 4
- Docker and Docker Compose

## Repository Structure

### Version Tags

| Tag | Description |
|---|---|
| `v0.1-initial-architecture` | Initial architecture with direct event publishing |
| `v0.2-transactional-outbox` | Atomic persistence of business data and events |
| `v1.0-transactional-outbox` | Transactional Outbox with Message Relay, Publisher Confirms and retry mechanism |

### Experimental Branches

| Branch | Description |
|---|---|
| `experiment/dual-write-scenario-a` | Producer crash after database commit |
| `experiment/dual-write-scenario-b` | Producer crash after confirmed event publishing |
| `experiment/outbox-event-persistence` | Event persistence after Producer crash |
| `experiment/outbox-producer-recovery` | Automatic event delivery after Producer recovery |

The `main` branch contains the final implementation.

## Getting Started

Requirements:

- .NET 8 SDK
- Docker
- Docker Compose

Create the local environment configuration:

```bash
cp .env.example .env
```

Start PostgreSQL and RabbitMQ:

```bash
docker compose up -d postgres rabbitmq
```

Restore the local .NET tools:

```bash
dotnet tool restore
```

Generate the database migration script:

```bash
ConnectionStrings__DefaultConnection="Host=postgres;Port=5432;Database=outbox_lab;Username=outbox_user;Password=outbox_password" \
dotnet ef migrations script \
  --project src/TransactionalOutboxLab.Api \
  --idempotent \
  --output /tmp/outbox-lab-migrations.sql
```

After PostgreSQL becomes healthy, apply the migrations:

```bash
docker compose exec -T postgres \
  psql -U outbox_user -d outbox_lab -v ON_ERROR_STOP=1 \
  < /tmp/outbox-lab-migrations.sql
```

Build the applications and seed the database:

```bash
docker compose build api notification-worker

docker compose run --rm --no-deps api --seed
```

Start Producer and Consumer:

```bash
docker compose up -d api notification-worker
```

Swagger UI: http://localhost:8080/swagger/index.html

RabbitMQ Management UI: http://localhost:15672

## Research Scope

This project is designed for educational and research purposes. It is not a production-ready implementation.

The main focus is atomic event persistence, reliable event publishing, and recovery after temporary failures.

Duplicate event processing, consumer idempotency, concurrent Message Relay instances, and advanced retry strategies are outside the implementation scope of this project.

## Author

Ruben Sahakyan — Software Engineer


Software Engineering Lab
