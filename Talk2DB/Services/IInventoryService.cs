using Talk2DB.Models;

namespace Talk2DB.Services
{
    public interface IInventoryService
    {
        Task<IReadOnlyList<Inventory>> ListInventoryAsync(
            string? search = null,
            CancellationToken cancellationToken = default);

        Task<Inventory?> GetInventoryAsync(int inventoryId, CancellationToken cancellationToken = default);

        Task<Inventory?> FindInventoryByNameAsync(string name, CancellationToken cancellationToken = default);

        // Inserts the item and returns it with the database generated InventoryId.
        Task<Inventory> CreateInventoryAsync(Inventory item, CancellationToken cancellationToken = default);

        // Returns false when no item with that id exists. Quantity on hand is not editable.
        Task<bool> UpdateInventoryAsync(Inventory item, CancellationToken cancellationToken = default);

        // Refused while any store still stocks the item.
        Task<OperationResult> DeleteInventoryAsync(int inventoryId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<InventoryTransaction>> ListTransactionsAsync(
            int? inventoryId = null,
            int? storeId = null,
            CancellationToken cancellationToken = default);

        // Sends stock to a store, resolving the store id from the name when the caller does
        // not know it. Refused when the master row does not hold enough.
        Task<StockTransferResult> SendToStoreAsync(
            SendToStoreInput request,
            CancellationToken cancellationToken = default);

        Task<StockTransferResult> ReceiveIntoWarehouseAsync(
            int inventoryId,
            int quantity,
            string note,
            CancellationToken cancellationToken = default);

        // Everything the inventory screen needs: stock rows, the recent log and store options.
        Task<InventoryListViewModel> BuildInventoryListAsync(
            string? search = null,
            CancellationToken cancellationToken = default);
    }
}
