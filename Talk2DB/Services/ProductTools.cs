using System.Text.Json;
using Anthropic.Models.Messages;
using Talk2DB.Models;
using Talk2DB.Repositories;

namespace Talk2DB.Services
{
    // The bridge between Claude's tool calls and the data layer: it publishes the tool schemas
    // the model sees, and executes a call by name against the product and inventory services.
    public class ProductTools
    {
        // Chat answers are read back into the conversation, so a listing has to stay small
        // enough to be worth its tokens.
        private const int MaxRows = 40;

        private readonly IProductService _products;
        private readonly IProductRepository _repository;
        private readonly IInventoryService _inventory;

        public ProductTools(
            IProductService products,
            IProductRepository repository,
            IInventoryService inventory)
        {
            _products = products;
            _repository = repository;
            _inventory = inventory;
        }

        // Names of the tools that write to the database. The chat layer reports these back to
        // the browser so the UI can tell the user the data actually changed.
        public static readonly IReadOnlySet<string> WriteToolNames =
            new HashSet<string>
            {
                "create_product",
                "update_product",
                "delete_product",
                "send_to_store",
                "receive_inventory",
                "create_inventory",
                "update_inventory",
                "delete_inventory"
            };

        public static IReadOnlyList<ToolUnion> Definitions { get; } =
        [
            MakeTool(
                "list_products",
                "List the per-store product rows, optionally narrowed by store name or a "
                + "free-text search over the product name and description. Returns at most "
                + $"{MaxRows} rows plus the total number of matches. These rows are what each "
                + "store holds on its shelves; warehouse stock lives in the inventory tools.",
                new Dictionary<string, object>
                {
                    ["store"] = Str("Exact store name to filter on."),
                    ["inventoryId"] = Int("Only rows stocked from this inventory item."),
                    ["search"] = Str("Free text matched against the product name and description.")
                }),

            MakeTool(
                "get_product",
                "Fetch every field of a single store product row by its id.",
                new Dictionary<string, object> { ["productId"] = Int("The product id.") },
                required: ["productId"]),

            MakeTool(
                "list_stores",
                "List the distinct store names currently in the database. Use this to resolve "
                + "the exact spelling of a store before filtering on it or sending stock to it.",
                new Dictionary<string, object>()),

            MakeTool(
                "list_inventory",
                "List the inventory master rows — the warehouse stock each item has available "
                + "to send to stores. Optionally narrowed by a free-text search.",
                new Dictionary<string, object>
                {
                    ["search"] = Str("Free text matched against the item name and description.")
                }),

            MakeTool(
                "get_inventory",
                "Fetch one inventory master row, including the quantity on hand in the "
                + "warehouse. Identify it by id or by exact item name.",
                InventoryRef()),

            MakeTool(
                "list_inventory_transactions",
                "List recent stock movements from the transaction log, most recent first. A "
                + "negative quantity is stock sent out to a store; a positive one is stock "
                + "received into the warehouse.",
                InventoryRef(new Dictionary<string, object>
                {
                    ["store"] = Str("Only movements to this store name.")
                })),

            MakeTool(
                "create_inventory",
                "Create a new inventory master item — the catalogue record plus the stock held "
                + "in the warehouse. Give 'quantityOnHand' only when the item already has "
                + "opening stock; it is logged as a receipt. Item names must be unique.",
                InventoryFields(includeOpeningStock: true),
                required: ["name"]),

            MakeTool(
                "update_inventory",
                "Update an inventory master item, identified by id or exact name. Only the "
                + "fields you supply are changed. Quantity on hand cannot be set here — use "
                + "receive_inventory to add stock or send_to_store to move it out.",
                InventoryFields(includeOpeningStock: false, extra: InventoryRef()),
                required: []),

            MakeTool(
                "delete_inventory",
                "Permanently delete an inventory master item and its movement history. "
                + "Refused while any store still stocks the item — delete those product rows "
                + "first. Identify the item by id or exact name.",
                InventoryRef()),

            MakeTool(
                "send_to_store",
                "Send stock from the warehouse to a store. This is the only way stock reaches a "
                + "store: it decrements the inventory master, tops up (or opens) that store's "
                + "product row, and writes a transaction log entry. The send is refused when the "
                + "inventory master does not hold enough units — check with get_inventory first "
                + "if you are unsure.",
                InventoryRef(new Dictionary<string, object>
                {
                    ["store"] = Str("Destination store name."),
                    ["quantity"] = Int("Number of units to send. Must be positive."),
                    ["note"] = Str("Optional note recorded against the movement.")
                }),
                required: ["store", "quantity"]),

            MakeTool(
                "receive_inventory",
                "Book new stock into the warehouse for an inventory item and log it as a "
                + "positive movement. Use this when the user says stock has arrived.",
                InventoryRef(new Dictionary<string, object>
                {
                    ["quantity"] = Int("Number of units received. Must be positive."),
                    ["note"] = Str("Optional note recorded against the movement.")
                }),
                required: ["quantity"]),

            MakeTool(
                "create_product",
                "Open a product row for a store, linked to an existing inventory item. The row "
                + "starts with zero units on hand — call send_to_store afterwards to stock it. "
                + "The store is given by name; its id is resolved from existing rows, or "
                + "allocated when the name is new.",
                ProductFields(nameRequired: true),
                required: ["store"]),

            MakeTool(
                "update_product",
                "Update an existing store product row. Only the fields you supply are changed. "
                + "Units on hand cannot be set here — stock only moves through send_to_store.",
                ProductFields(nameRequired: false, extra: new Dictionary<string, object>
                {
                    ["productId"] = Int("The id of the product row to update.")
                }),
                required: ["productId"]),

            MakeTool(
                "delete_product",
                "Permanently delete a store product row by its id. The inventory master row and "
                + "its transaction history are left untouched.",
                new Dictionary<string, object> { ["productId"] = Int("The product id.") },
                required: ["productId"])
        ];

        // Runs one tool call and returns the JSON the model will read as the tool result.
        // Failures come back as a JSON error rather than an exception so the model can
        // correct itself (ask for the right id, fix a name) instead of the turn dying.
        public async Task<string> ExecuteAsync(
            string name,
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken = default)
        {
            try
            {
                return name switch
                {
                    "list_products" => await ListProductsAsync(input, cancellationToken),
                    "get_product" => await GetProductAsync(input, cancellationToken),
                    "list_stores" => await ListStoresAsync(cancellationToken),
                    "list_inventory" => await ListInventoryAsync(input, cancellationToken),
                    "get_inventory" => await GetInventoryAsync(input, cancellationToken),
                    "list_inventory_transactions" => await ListTransactionsAsync(input, cancellationToken),
                    "create_inventory" => await CreateInventoryAsync(input, cancellationToken),
                    "update_inventory" => await UpdateInventoryAsync(input, cancellationToken),
                    "delete_inventory" => await DeleteInventoryAsync(input, cancellationToken),
                    "send_to_store" => await SendToStoreAsync(input, cancellationToken),
                    "receive_inventory" => await ReceiveInventoryAsync(input, cancellationToken),
                    "create_product" => await CreateProductAsync(input, cancellationToken),
                    "update_product" => await UpdateProductAsync(input, cancellationToken),
                    "delete_product" => await DeleteProductAsync(input, cancellationToken),
                    _ => Error($"Unknown tool '{name}'.")
                };
            }
            catch (Exception ex)
            {
                return Error(ex.Message);
            }
        }

        // ---------- product tools ----------

        private async Task<string> ListProductsAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var filter = new ProductFilter
            {
                Store = OptionalString(input, "store"),
                InventoryId = OptionalInt(input, "inventoryId"),
                Search = OptionalString(input, "search")
            };

            // Sequential: a DbContext instance cannot serve overlapping queries.
            var rows = await _repository.ListAllProductsAsync(
                filter, take: MaxRows, cancellationToken: cancellationToken);
            var total = await _repository.CountProductsAsync(filter, cancellationToken);

            return Json(new
            {
                totalMatches = total,
                returned = rows.Count,
                truncated = total > rows.Count,
                products = rows.Select(Summarize)
            });
        }

        private async Task<string> GetProductAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var id = RequiredInt(input, "productId");
            var product = await _products.GetProductAsync(id, cancellationToken);

            return product is null
                ? Error($"No product exists with id {id}.")
                : Json(product);
        }

        private async Task<string> ListStoresAsync(CancellationToken cancellationToken)
        {
            var stores = await _repository.ListStoresAsync(cancellationToken);
            return Json(new { stores });
        }

        private async Task<string> CreateProductAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var master = await ResolveInventoryAsync(input, cancellationToken);
            if (master is null)
            {
                return Error(
                    "A product row must be linked to an existing inventory item. Supply "
                    + "'inventoryId' or an exact 'item' name — call list_inventory to find it.");
            }

            var product = new Product
            {
                InventoryId = master.InventoryId,
                Name = master.Name,
                Description = master.Description,
                Department = master.Department,
                DepartmentId = master.DepartmentId,
                UPC = master.UPC,
                Size = master.Size,
                Sell1For = master.Sell1For,
                Promotion = master.Promotion,
                PromotionDescription = master.PromotionDescription
            };

            await ApplyFieldsAsync(product, input, cancellationToken);

            var created = await _products.CreateProductAsync(product, cancellationToken);
            return Json(new
            {
                created = true,
                product = created,
                note = "The row starts at zero units. Use send_to_store to stock it."
            });
        }

        private async Task<string> UpdateProductAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var id = RequiredInt(input, "productId");
            var existing = await _products.GetProductAsync(id, cancellationToken);
            if (existing is null)
            {
                return Error($"No product exists with id {id}.");
            }

            await ApplyFieldsAsync(existing, input, cancellationToken);

            var updated = await _products.UpdateProductAsync(existing, cancellationToken);
            return updated
                ? Json(new { updated = true, product = existing })
                : Error($"No product exists with id {id}.");
        }

        private async Task<string> DeleteProductAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var id = RequiredInt(input, "productId");
            var deleted = await _products.DeleteProductAsync(id, cancellationToken);

            return deleted
                ? Json(new { deleted = true, productId = id })
                : Error($"No product exists with id {id}.");
        }

        // ---------- inventory tools ----------

        private async Task<string> ListInventoryAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var rows = await _inventory.ListInventoryAsync(
                OptionalString(input, "search"), cancellationToken);

            return Json(new
            {
                returned = rows.Count,
                inventory = rows.Select(SummarizeInventory)
            });
        }

        private async Task<string> GetInventoryAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var master = await ResolveInventoryAsync(input, cancellationToken);
            if (master is null)
            {
                return UnresolvedInventoryError(input);
            }

            // Sequential: a DbContext instance cannot serve overlapping queries.
            var placements = await _products.ListProductsByInventoryAsync(
                master.InventoryId, cancellationToken);

            return Json(new
            {
                inventory = SummarizeInventory(master),
                stores = placements.Select(p => new { p.ProductId, p.Store, p.StoreId, onHand = p.Inventory })
            });
        }

        private async Task<string> ListTransactionsAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            int? inventoryId = null;
            if (HasInventoryRef(input))
            {
                var master = await ResolveInventoryAsync(input, cancellationToken);
                if (master is null) { return UnresolvedInventoryError(input); }
                inventoryId = master.InventoryId;
            }

            int? storeId = null;
            if (OptionalString(input, "store") is { } storeName)
            {
                var stores = await _repository.ListStoresAsync(cancellationToken);
                var match = stores.FirstOrDefault(
                    s => string.Equals(s.Name, storeName, StringComparison.OrdinalIgnoreCase));

                if (match is null)
                {
                    return Error($"No store named '{storeName}'. Call list_stores for the exact names.");
                }

                storeId = match.Id;
            }

            var rows = await _inventory.ListTransactionsAsync(inventoryId, storeId, cancellationToken);

            return Json(new
            {
                returned = rows.Count,
                transactions = rows.Select(t => new
                {
                    t.TransactionId,
                    item = t.Inventory?.Name,
                    t.InventoryId,
                    t.Store,
                    t.Quantity,
                    direction = t.Quantity < 0 ? "sent to store" : "received into warehouse",
                    occurredUtc = t.OccurredUtc,
                    t.Note
                })
            });
        }

        private async Task<string> CreateInventoryAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var item = new Inventory();
            ApplyInventoryFields(item, input);

            if (OptionalInt(input, "quantityOnHand") is { } opening) { item.QuantityOnHand = opening; }

            var created = await _inventory.CreateInventoryAsync(item, cancellationToken);
            return Json(new { created = true, inventory = SummarizeInventory(created) });
        }

        private async Task<string> UpdateInventoryAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var existing = await ResolveInventoryAsync(input, cancellationToken);
            if (existing is null)
            {
                return UnresolvedInventoryError(input);
            }

            ApplyInventoryFields(existing, input);

            var updated = await _inventory.UpdateInventoryAsync(existing, cancellationToken);
            return updated
                ? Json(new { updated = true, inventory = SummarizeInventory(existing) })
                : Error($"No inventory item exists with id {existing.InventoryId}.");
        }

        private async Task<string> DeleteInventoryAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var existing = await ResolveInventoryAsync(input, cancellationToken);
            if (existing is null)
            {
                return UnresolvedInventoryError(input);
            }

            var result = await _inventory.DeleteInventoryAsync(existing.InventoryId, cancellationToken);

            // A refusal is a normal answer: the item is still stocked somewhere, and the model
            // should relay that rather than look for another way to remove it.
            return result.Success
                ? Json(new { deleted = true, result.Message, inventoryId = existing.InventoryId })
                : Json(new { deleted = false, reason = result.Message });
        }

        private async Task<string> SendToStoreAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var master = await ResolveInventoryAsync(input, cancellationToken);
            if (master is null)
            {
                return UnresolvedInventoryError(input);
            }

            var request = new SendToStoreInput
            {
                InventoryId = master.InventoryId,
                Store = OptionalString(input, "store")
                        ?? throw new ArgumentException("The 'store' argument is required."),
                Quantity = RequiredInt(input, "quantity"),
                Note = OptionalString(input, "note") ?? string.Empty
            };

            var result = await _inventory.SendToStoreAsync(request, cancellationToken);

            // A refusal is a normal answer, not a failure: the model should relay why the
            // stock could not be sent rather than retry.
            return result.Success
                ? Json(new
                {
                    sent = true,
                    result.Message,
                    item = master.Name,
                    warehouseOnHand = result.RemainingOnHand,
                    storeOnHand = result.StoreOnHand,
                    result.ProductId,
                    result.TransactionId
                })
                : Json(new { sent = false, reason = result.Message });
        }

        private async Task<string> ReceiveInventoryAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            var master = await ResolveInventoryAsync(input, cancellationToken);
            if (master is null)
            {
                return UnresolvedInventoryError(input);
            }

            var result = await _inventory.ReceiveIntoWarehouseAsync(
                master.InventoryId,
                RequiredInt(input, "quantity"),
                OptionalString(input, "note") ?? string.Empty,
                cancellationToken);

            return result.Success
                ? Json(new
                {
                    received = true,
                    result.Message,
                    item = master.Name,
                    warehouseOnHand = result.RemainingOnHand
                })
                : Json(new { received = false, reason = result.Message });
        }

        // ---------- input binding ----------

        // Copies whichever fields the model supplied onto the product, leaving the rest alone
        // so the same helper serves both create and partial update. Units on hand are absent
        // by design: stock only changes through a send.
        private async Task ApplyFieldsAsync(
            Product product,
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            if (OptionalString(input, "name") is { } name) { product.Name = name; }
            if (OptionalString(input, "description") is { } description) { product.Description = description; }
            if (OptionalString(input, "promotion") is { } promotion) { product.Promotion = promotion; }
            if (OptionalString(input, "promotionDescription") is { } promoDetail) { product.PromotionDescription = promoDetail; }
            if (OptionalString(input, "department") is { } department) { product.Department = department; }

            if (OptionalInt(input, "upc") is { } upc) { product.UPC = upc; }
            if (OptionalDecimal(input, "size") is { } size) { product.Size = size; }
            if (OptionalDecimal(input, "price") is { } price) { product.Sell1For = price; }

            // The store arrives as a name. Reuse the id an existing row already carries for
            // that name so the lookups stay consistent, and only mint a new id when the name
            // is genuinely new.
            if (OptionalString(input, "store") is { } store)
            {
                var stores = await _repository.ListStoresAsync(cancellationToken);
                var match = stores.FirstOrDefault(
                    s => string.Equals(s.Name, store, StringComparison.OrdinalIgnoreCase));

                product.Store = match?.Name ?? store;
                product.StoreId = match?.Id ?? (stores.Count == 0 ? 1 : stores.Max(s => s.Id) + 1);
            }
        }

        // Copies whichever catalogue fields the model supplied onto the item, leaving the rest
        // alone so the same helper serves both create and partial update. Quantity on hand is
        // absent by design: outside an opening balance, stock only changes through a movement.
        private static void ApplyInventoryFields(
            Inventory item,
            IReadOnlyDictionary<string, JsonElement> input)
        {
            if (OptionalString(input, "name") is { } name) { item.Name = name; }
            if (OptionalString(input, "description") is { } description) { item.Description = description; }
            if (OptionalString(input, "department") is { } department) { item.Department = department; }
            if (OptionalString(input, "promotion") is { } promotion) { item.Promotion = promotion; }
            if (OptionalString(input, "promotionDescription") is { } promoDetail) { item.PromotionDescription = promoDetail; }

            if (OptionalInt(input, "departmentId") is { } departmentId) { item.DepartmentId = departmentId; }
            if (OptionalInt(input, "upc") is { } upc) { item.UPC = upc; }
            if (OptionalDecimal(input, "size") is { } size) { item.Size = size; }
            if (OptionalDecimal(input, "price") is { } price) { item.Sell1For = price; }
        }

        // Inventory items are addressed either by id or by exact name, whichever the model has.
        private async Task<Inventory?> ResolveInventoryAsync(
            IReadOnlyDictionary<string, JsonElement> input,
            CancellationToken cancellationToken)
        {
            if (OptionalInt(input, "inventoryId") is { } id)
            {
                return await _inventory.GetInventoryAsync(id, cancellationToken);
            }

            if (OptionalString(input, "item") is { } name)
            {
                return await _inventory.FindInventoryByNameAsync(name, cancellationToken);
            }

            return null;
        }

        private static bool HasInventoryRef(IReadOnlyDictionary<string, JsonElement> input)
            => input.ContainsKey("inventoryId") || input.ContainsKey("item");

        private static string UnresolvedInventoryError(IReadOnlyDictionary<string, JsonElement> input)
        {
            var reference = OptionalString(input, "item")
                            ?? OptionalInt(input, "inventoryId")?.ToString();

            return Error(reference is null
                ? "Identify the inventory item with 'inventoryId' or an exact 'item' name — "
                  + "call list_inventory to find it."
                : $"No inventory item matches '{reference}'. Call list_inventory for the exact names.");
        }

        private static string? OptionalString(IReadOnlyDictionary<string, JsonElement> input, string key)
            => input.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()?.Trim()
                : null;

        private static int? OptionalInt(IReadOnlyDictionary<string, JsonElement> input, string key)
            => input.TryGetValue(key, out var value)
               && value.ValueKind == JsonValueKind.Number
               && value.TryGetInt32(out var parsed)
                ? parsed
                : null;

        private static decimal? OptionalDecimal(IReadOnlyDictionary<string, JsonElement> input, string key)
            => input.TryGetValue(key, out var value)
               && value.ValueKind == JsonValueKind.Number
               && value.TryGetDecimal(out var parsed)
                ? parsed
                : null;

        private static int RequiredInt(IReadOnlyDictionary<string, JsonElement> input, string key)
            => OptionalInt(input, key)
               ?? throw new ArgumentException($"The '{key}' argument is required and must be a number.");

        // ---------- schema helpers ----------

        private static Tool MakeTool(
            string name,
            string description,
            Dictionary<string, object> properties,
            string[]? required = null)
        {
            return new Tool
            {
                Name = name,
                Description = description,
                InputSchema = new()
                {
                    Properties = properties.ToDictionary(
                        pair => pair.Key,
                        pair => JsonSerializer.SerializeToElement(pair.Value)),
                    Required = required ?? []
                }
            };
        }

        // The id/name pair every inventory-addressed tool accepts.
        private static Dictionary<string, object> InventoryRef(Dictionary<string, object>? extra = null)
        {
            var fields = new Dictionary<string, object>
            {
                ["inventoryId"] = Int("The inventory item id."),
                ["item"] = Str("Exact inventory item name, used when the id is unknown.")
            };

            foreach (var pair in extra ?? []) { fields[pair.Key] = pair.Value; }
            return fields;
        }

        private static Dictionary<string, object> InventoryFields(
            bool includeOpeningStock,
            Dictionary<string, object>? extra = null)
        {
            var fields = new Dictionary<string, object>();
            foreach (var pair in extra ?? []) { fields[pair.Key] = pair.Value; }

            fields["name"] = Str("Item name. Must be unique across inventory.");
            fields["description"] = Str("Long description.");
            fields["department"] = Str("Department name, e.g. 'Fresh'.");
            fields["departmentId"] = Int("Department id.");
            fields["upc"] = Int("UPC barcode number.");
            fields["size"] = Num("Pack size.");
            fields["price"] = Num("Shelf price for a single unit.");
            fields["promotion"] = Str("Short promotion label, e.g. '2 for 1'.");
            fields["promotionDescription"] = Str("Longer promotion detail.");

            if (includeOpeningStock)
            {
                fields["quantityOnHand"] = Int("Opening stock in the warehouse. Logged as a receipt.");
            }

            return fields;
        }

        private static Dictionary<string, object> ProductFields(
            bool nameRequired,
            Dictionary<string, object>? extra = null)
        {
            var fields = new Dictionary<string, object>();
            foreach (var pair in extra ?? []) { fields[pair.Key] = pair.Value; }

            fields["inventoryId"] = Int("Id of the inventory item this row is stocked from.");
            fields["item"] = Str("Exact inventory item name, used when the id is unknown.");
            fields["name"] = Str(nameRequired ? "Product name." : "New product name.");
            fields["description"] = Str("Long description.");
            fields["department"] = Str("Department name.");
            fields["store"] = Str("Store name.");
            fields["promotion"] = Str("Short promotion label, e.g. '2 for 1'.");
            fields["promotionDescription"] = Str("Longer promotion detail.");
            fields["upc"] = Int("UPC barcode number.");
            fields["size"] = Num("Pack size.");
            fields["price"] = Num("Shelf price for a single unit.");

            return fields;
        }

        private static object Str(string description) => new { type = "string", description };
        private static object Int(string description) => new { type = "integer", description };
        private static object Num(string description) => new { type = "number", description };

        // ---------- result shaping ----------

        // Listings drop the long text columns; the model can call get_product when it needs them.
        private static object Summarize(Product p) => new
        {
            p.ProductId,
            p.InventoryId,
            p.Name,
            p.Store,
            onHandAtStore = p.Inventory,
            price = p.Sell1For,
            p.Promotion
        };

        private static object SummarizeInventory(Inventory i) => new
        {
            i.InventoryId,
            i.Name,
            i.Department,
            warehouseOnHand = i.QuantityOnHand,
            price = i.Sell1For,
            i.Promotion
        };

        private static string Json(object value) => JsonSerializer.Serialize(value);

        private static string Error(string message) => Json(new { error = message });
    }
}
