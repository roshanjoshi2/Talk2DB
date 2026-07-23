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

- **`ChatAgentService`** drives Claude's tool-use loop (max 8 rounds), executing whichever tools the model requests and feeding the results back until it answers in plain text.
- **`ProductTools`** publishes 14 tools to the model — 6 read (`list_products`, `get_product`, `list_stores`, `list_inventory`, `get_inventory`, `list_inventory_transactions`) and 8 write (`create/update/delete_product`, `create/update/delete_inventory`, `send_to_store`, `receive_inventory`).

---

## Database design

Three tables model a real two-tier stock system:

| Table | Represents | Key behaviour |
|---|---|---|
| **Inventory** | One row per item in the warehouse, with master `QuantityOnHand` | Item names are unique; stock changes only via receive/send |
| **Products** | One row per *(item × store)* placement — what a store holds on its shelves | Unique on `(InventoryId, StoreId)` so a send has exactly one row to top up |
| **InventoryTransactions** | Append-only ledger of every stock movement | `Quantity` is negative for a send to a store, positive for a warehouse receipt |

**Relationships & delete rules**

- `Inventory → Products` (1-to-many, `Restrict`) — a master row still stocking stores can't be deleted.
- `Inventory → Transactions` (1-to-many, `Cascade`) — deleting an item takes its history with it.
- `Product → Transactions` (`SetNull`) — a removed store row leaves the historical movement in the log.

**Seed data:** 20 inventory items across Fresh / Grocery / Packaged departments, 20 initial placements across three stores (Downtown, Riverside, Northgate).

> **Note:** `UPC` is stored as `int`, so seed data uses shortened stand-in barcodes. Widen the column to `long` before loading real 12-digit UPC-A codes.

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express, or a full instance)
- An Anthropic API key ([console.anthropic.com](https://console.anthropic.com))

### 1. Configure the database connection

Edit the `DefaultConnection` string in `Talk2DB/appsettings.json` to point at your SQL Server instance.

### 2. Supply the Anthropic API key

Do **not** hard-code the key in `appsettings.json`. Use user-secrets locally:

```bash
cd Talk2DB
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..."
```

…or set the `ANTHROPIC_API_KEY` environment variable, which the SDK picks up automatically when the config value is empty.

### 3. Apply migrations & seed data

```bash
cd Talk2DB
dotnet ef database update
```

### 4. Run

```bash
dotnet run
```

The app launches at `https://localhost:7166` (or `http://localhost:5044`). Open the chat screen and try:

- *"What products are low on stock at Northgate?"*
- *"Send 40 sourdough boules to Riverside."*
- *"Receive 200 gallons of milk into the warehouse."*

---

## Project structure

```
Talk2DB/
├── Controllers/        Home, Product, Inventory, Chat
├── Services/           ChatAgentService, ProductTools, Product/InventoryService
├── Repositories/       Product/InventoryRepository (+ interfaces)
├── Models/             Product, Inventory, InventoryTransaction, view models, ChatModels
├── Data/               Talk2DbContext, ProductSeedData
├── Migrations/         EF Core migrations
├── Views/              Razor views (Home, Product, Inventory, Shared)
├── wwwroot/            css, js (chat.js, site.js), Bootstrap
└── Program.cs          DI registration & request pipeline
```

---

## Security note

⚠️ **A live Anthropic API key is currently committed in `Talk2DB/appsettings.json`.** You should:

1. **Rotate/revoke that key immediately** in the Anthropic console — a committed key should be treated as compromised.
2. Remove it from `appsettings.json` and use **user-secrets** or an **environment variable** instead (see step 2 above).
3. Avoid committing secrets to source control going forward.
