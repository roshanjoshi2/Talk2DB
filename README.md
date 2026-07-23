# Talk2DB

**A product-catalogue & warehouse-inventory web app you can operate by chatting — in plain English or by voice.**

Talk2DB is an ASP.NET Core MVC application for managing a small retail chain's product catalogue and warehouse inventory. Beyond the usual web forms, it ships with a conversational assistant ("Talk2DB") that turns natural-language requests — typed or spoken — into safe, audited database operations, powered by Anthropic's Claude with tool calling.

---

## What it does

- **Two-tier stock model** — a central **warehouse** holds master stock; individual **stores** hold their own on-shelf stock; every unit that moves between them is recorded in an append-only ledger.
- **Classic web CRUD** — Razor-based Product and Inventory screens with validation, confirmation pages and status messages.
- **Chat assistant** — ask questions ("how many gallons of milk are left downtown?") or make changes ("send 50 gallons of milk to Riverside") in plain language.
- **Voice input** — hands-free operation via the browser's Web Speech API (speech-to-text).
- **Audited, honest stock** — quantities can only change through controlled `send`/`receive` operations that write a ledger row, so the warehouse total always reconciles with its history.

### One core, two doors

Both the MVC controllers and the chat agent converge on the **same service layer**, so business rules live in exactly one place. The assistant physically cannot bypass a rule that a form enforces — for example, it has no way to set a stock quantity directly, because no service method exposes that.

---

## Tech stack

| Layer | Technology |
|---|---|
| **Framework** | ASP.NET Core 10 (MVC) — `net10.0` |
| **Language** | C# (nullable reference types + implicit usings enabled) |
| **AI / assistant** | Anthropic Claude (Opus 4.8) via the `Anthropic` SDK (v12.36.1), using tool calling |
| **ORM** | Entity Framework Core 10 (`Microsoft.EntityFrameworkCore.SqlServer`) |
| **Database** | SQL Server (code-first, with migrations & seed data) |
| **Views** | Razor (`.cshtml`) server-rendered pages |
| **Front-end** | Bootstrap 5, vanilla JavaScript |
| **Voice** | Web Speech API (browser-native speech recognition) |
| **DI / config** | Built-in ASP.NET Core dependency injection; user-secrets for local API keys |

---

## Architecture

A classic layered architecture — each layer depends only on the one beneath it, all wired through DI in `Program.cs`:

```
Presentation      Views / Controllers / wwwroot/js/chat.js
        │
AI Agent layer    ChatAgentService  ·  ProductTools  (14 tool schemas)
        │
Service layer     ProductService  ·  InventoryService     (business rules)
        │
Repository layer  ProductRepository  ·  InventoryRepository (EF Core queries)
        │
Data & external   Talk2DbContext → SQL Server   ·   AnthropicClient → Claude API
```

