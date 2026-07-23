using Talk2DB.Models;

namespace Talk2DB.Repositories
{
    public interface IInventoryRepository
    {
        // Master stock rows, optionally narrowed by a free-text match on name or description.
        Task<IReadOnlyList<Inventory>> ListInventoryAsync(
            string? search = null,
            int? take = null,
            CancellationToken cancellationToken = default);

        Task<Inventory?> GetInventoryByIdAsync(int inventoryId, CancellationToken cancellationToken = default);

        // Case-insensitive exact match on the item name; null when nothing matches.
        Task<Inventory?> FindInventoryByNameAsync(string name, CancellationToken cancellationToken = default);

        // Inserts the item and returns it with the database generated InventoryId. An opening
        // quantity is logged as a receipt so the ledger accounts for every unit.
        Task<Inventory> AddInventoryAsync(Inventory item, CancellationToken cancellationToken = default);

        // Updates the catalogue columns. Quantity on hand is left alone — it only moves
        // through a send or a receipt. Returns false when no item with that id exists.
        Task<bool> UpdateInventoryAsync(Inventory item, CancellationToken cancellationToken = default);

        // Refused while any store still stocks the item, since those rows would be stranded.
        Task<OperationResult> DeleteInventoryAsync(int inventoryId, CancellationToken cancellationToken = default);

        // Most recent movements first.
        Task<IReadOnlyList<InventoryTransaction>> ListTransactionsAsync(
            int? inventoryId = null,
            int? storeId = null,
            int? take = null,
            CancellationToken cancellationToken = default);

        // Moves stock from the warehouse to a store, refusing the move when the master row
        // does not hold enough. Tops up the store's existing product row, or creates one
        // from the master when that store does not stock the item yet.
        Task<StockTransferResult> SendToStoreAsync(
            int inventoryId,
            string store,
            int storeId,
            int quantity,
            string note,
            CancellationToken cancellationToken = default);

        // Books stock into the warehouse and logs it as a positive movement.
        Task<StockTransferResult> ReceiveIntoWarehouseAsync(
            int inventoryId,
            int quantity,
            string note,
            CancellationToken cancellationToken = default);
    }
}
