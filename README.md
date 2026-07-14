<div align="center">

# 🎯 BetStrike

### An Event-Driven Sports-Betting Platform

*Matches stream in. Bets stream out. Everything in between is an event.*

A microservice ecosystem where a simulated football feed, a full betting operator,
real-time analytics, and a rule-based alerting engine all speak the same language: **events**.

<br>

![.NET](https://img.shields.io/badge/.NET-8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Kafka](https://img.shields.io/badge/Apache_Kafka-Event_Bus-231F20?style=for-the-badge&logo=apachekafka&logoColor=white)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Work_Queue-FF6600?style=for-the-badge&logo=rabbitmq&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Docker](https://img.shields.io/badge/Docker_Compose-2496ED?style=for-the-badge&logo=docker&logoColor=white)
![Grafana](https://img.shields.io/badge/Grafana-Observability-F46800?style=for-the-badge&logo=grafana&logoColor=white)
![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)

</div>

---

## 🧨 The premise

**BetStrike** is a self-contained betting universe you can spin up on a laptop with one command.

It's built as **two cooperating worlds** connected by an event backbone:

- **FPF** *(the results provider)* — a mock football federation that **generates matches** and **broadcasts live game events**.
- **BetStrike** *(the operator)* — takes those events, prices **odds**, accepts **bets**, **settles** them, and watches everything through **analytics** and **alerts**.

The two never call each other directly for game state. FPF simply **publishes** what happens on the pitch to **Kafka**, and everyone who cares **subscribes**. That's the whole philosophy: services stay decoupled, and the truth flows as a stream.

> Two message systems, two jobs:
> **Kafka** carries *facts* (a goal was scored, a bet was created) to many listeners.
> **RabbitMQ** carries *work* (go settle this bet) to a worker, with retries and a dead-letter safety net.

---

## 🛰️ Architecture

```
        ┌──────────────── FPF · RESULTS PROVIDER ────────────────┐
        │                                                        │
        │   gerador-dados-futebol ──HTTP──▶ plataforma-          │
        │   (match generator +              resultados-api       │
        │    Live Center web UI)            (results + feed)      │
        │                                        │               │
        └────────────────────────────────────────┼──────────────┘
                                                  │ publishes
                                    ┌─────────────▼───────────────┐
                                    │   Kafka  ·  event backbone   │
                                    │  betstrike.jogos.live        │
                                    │  betstrike.apostas.events    │
                                    └───┬───────────┬──────────┬───┘
                          subscribes    │           │          │
        ┌──────────────── BetStrike ·   │  OPERATOR │          │ ───────────────┐
        │                               ▼           ▼          ▼                │
        │  casino-ui  ──HTTP──▶  gestor-apostas ─▶ analytics   alertas-service   │
        │  apostadores-           (core API:       -service    (rule engine →    │
        │  simulator ──HTTP──▶     odds, bets,     (live KPIs)  alerts)          │
        │                          payments)                                    │
        │                              │  enqueues work                         │
        │                              ▼                                        │
        │                        RabbitMQ ──▶ worker-resolucao-apostas          │
        │                        (retry TTL + DLQ)   (settles bets → payouts)   │
        │                              │                     │                  │
        │                              ▼                     ▼                  │
        │                       SQL Server:  Apostas  ·  Pagamentos             │
        └───────────────────────────────────────────────────────────────────────┘

        📊 Observability spans everything:
           Prometheus ──scrapes──▶ service + cAdvisor metrics ──▶ Grafana (dashboards + alerting)
```

**The event journey, end to end:**

1. `gerador-dados-futebol` invents football matches and pushes them to `plataforma-resultados-api`.
2. The results platform **publishes live game events** to the Kafka topic `betstrike.jogos.live`.
3. `gestor-apostas` consumes those events to keep games and odds fresh; bettors (via `casino-ui` or the `apostadores-simulator`) place bets over HTTP.
4. Each bet becomes an event on `betstrike.apostas.events`, and a **resolution job** on RabbitMQ.
5. `worker-resolucao-apostas` settles bets against results — with **retry TTL and a dead-letter queue** for the ones that fail — writing to the **Apostas** and **Pagamentos** databases.
6. `analytics-service` and `alertas-service` sit on the Kafka stream, turning raw events into **live KPIs** and **real-time alerts**.

---

## 🧩 Service catalog

| Service | World | Role | Port |
|---------|:-----:|------|:----:|
| **gestor-apostas-api** | BetStrike | Core API — odds, bets, multiples, payments, users *(clean architecture: Domain · Application · Infrastructure)* | `8082` |
| **worker-resolucao-apostas** | BetStrike | Background worker that settles bets via RabbitMQ (retry + DLQ) | `8093` |
| **analytics-service** | BetStrike | Consumes game & bet events → live analytics metrics | `8091` |
| **alertas-service** | BetStrike | Rule-engine consumer that raises alerts from the event stream | `8092` |
| **apostadores-simulator** | BetStrike | Fake bettors placing bets with configurable strategies & rate limits | `8094` |
| **casino-ui** | BetStrike | Player-facing betting front-end (Razor Pages) | `8086` |
| **plataforma-resultados-api** | FPF | Stores results and broadcasts the live game feed to Kafka | `8081` |
| **gerador-dados-futebol** | FPF | Match/data generator — console *(tools profile)* + **Live Center** web UI | `8085` |

---

## 🚨 The alert engine

`alertas-service` isn't hard-coded — it runs a set of **pluggable rules** over the live event
stream, each producing alerts with a **severity** and **status**. Rules included:

| Rule | Watches for |
|------|-------------|
| **EventStorm** | A sudden flood of events from one game |
| **HighKafkaLatency** | Events arriving late — the pipeline is lagging |
| **DuplicateFinalizedEvent** | The same game reported "finished" more than once |
| **UpdateAfterFinalized** | Updates arriving *after* a game was marked final |
| **StateRegression** | A game moving backwards through its lifecycle |
| **HighScoringMatch** | Unusually high-scoring games |
| **LargeGoalDifference** | Blowout scorelines worth flagging |

New rule? Implement `IAlertRule`, drop it in — the engine picks it up.

---

## 🛠️ Tech stack

| Concern | Choice |
|---------|--------|
| Services | **.NET / C#** (ASP.NET Core APIs, workers, Razor Pages) |
| Event streaming | **Apache Kafka** (+ Zookeeper) — the fact backbone |
| Work queue | **RabbitMQ** — commands with retry TTL + dead-letter queues |
| Storage | **SQL Server 2022** — separate `Apostas` and `Pagamentos` databases |
| Metrics | **Prometheus** + **cAdvisor** |
| Dashboards & alerting | **Grafana** (provisioned datasources, dashboards, alert rules) |
| Orchestration | **Docker Compose** |
| CI/CD | **GitHub Actions** (`deploy-server.yml`) |

---

## 🚀 Getting started

### Prerequisites

- **Docker** + **Docker Compose**
- A `.env` file next to `docker-compose.yml` with the required secrets:

```dotenv
SA_PASSWORD=Your_Strong_Passw0rd!
RABBITMQ_USER=betstrike
RABBITMQ_PASS=change-me
GRAFANA_ADMIN_USER=admin
GRAFANA_ADMIN_PASSWORD=change-me
```

### Launch the whole platform

```bash
docker compose up -d --build
```

Kafka, RabbitMQ, both SQL Server databases, every service, and the observability stack come up
together. To include the one-shot data generator (behind the `tools` profile):

```bash
docker compose --profile tools up -d --build
```

Tear everything down (and wipe volumes):

```bash
docker compose down -v
```

---

## 🗺️ Where to look once it's up

| What | URL |
|------|-----|
| 🎰 **Casino** — place bets | http://localhost:8086 |
| 📺 **Live Center** — the match feed | http://localhost:8085 |
| 🧾 **Bet Manager API** | http://localhost:8082 |
| 🏆 **Results API** | http://localhost:8081 |
| 📈 **Analytics service** | http://localhost:8091 |
| 🚨 **Alerts service** | http://localhost:8092 |
| 📊 **Grafana** (dashboards + alerting) | http://localhost:3000 |
| 🔥 **Prometheus** | http://localhost:9090 |
| 🐇 **RabbitMQ management** | http://localhost:15672 |
| 🧵 **Kafka UI** | http://localhost:8089 |
| 📦 **cAdvisor** (container metrics) | http://localhost:8088 |

> Databases are exposed on `14332` (Apostas/Pagamentos) and `14333` (Results); Kafka's host
> listener is on `29092`.

---

## 📡 Event topics

| Topic | Produced by | Consumed by |
|-------|-------------|-------------|
| `betstrike.jogos.live` | plataforma-resultados-api | gestor-apostas · analytics-service · alertas-service |
| `betstrike.apostas.events` | gestor-apostas | analytics-service |

Work queues for bet settlement live on **RabbitMQ**, configured with a retry TTL
(`RetryTtlMs`) and a maximum retry count (`MaxRetries`) before messages are dead-lettered.

---

## 📂 Repository layout

```
.
├── betstrike/                     # The operator's world
│   ├── gestor-apostas/            # Core API + bet-resolution worker + DB
│   │   ├── Controllers/           # Apostas · Odds · Pagamentos · Jogos · Utilizadores · ...
│   │   ├── GestorApostas.Domain/          ┐
│   │   ├── GestorApostas.Application/      ├─ clean architecture
│   │   ├── GestorApostas.Infrastructure/  ┘
│   │   ├── Workers.ResolucaoApostas/  # RabbitMQ settlement worker
│   │   └── Database/                  # SQL Server image + seed
│   ├── analytics-service/         # Kafka → analytics metrics
│   ├── alertas-service/           # Kafka → rule engine → alerts
│   ├── apostadores-simulator/     # Synthetic bettors
│   └── casino-ui/                 # Player front-end
├── fpf/                           # The results-provider world
│   ├── plataforma-resultados/     # Results API + live feed publisher
│   └── gerador-dados-futebol/     # Match generator + Live Center UI
├── observability/                 # Prometheus + Grafana provisioning
├── .github/workflows/             # CI/CD
├── docker-compose.yml             # Full local stack
├── docker-compose.local.yml
└── docker-compose.server.yml
```

---

## 📜 License

Released under the **MIT License** — © 2026 Rui Requeijo.

<div align="center">

<br>

*BetStrike — where every goal is an event, and every event moves the odds.* 🎯

</div>
