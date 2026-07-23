using Microsoft.AspNetCore.Mvc;
using Talk2DB.Models;
using Talk2DB.Services;

namespace Talk2DB.Controllers
{
    public class InventoryController : Controller
    {
        private readonly IInventoryService _inventory;

        public InventoryController(IInventoryService inventory)
        {
            _inventory = inventory;
        }

        // GET /Inventory?search=milk
        public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
        {
            var model = await _inventory.BuildInventoryListAsync(search, cancellationToken);
            return View(model);
        }

        // GET /Inventory/Details/4 — the master row and everywhere its stock has gone.
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var item = await _inventory.GetInventoryAsync(id, cancellationToken);
            if (item is null)
            {
                return NotFound();
            }

            item.Transactions = [.. await _inventory.ListTransactionsAsync(id, cancellationToken: cancellationToken)];
            return View(item);
        }

        // GET /Inventory/Create
        public IActionResult Create()
        {
            return View(new Inventory());
        }

        // POST /Inventory/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Inventory item, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(item);
            }

            Inventory created;
            try
            {
                created = await _inventory.CreateInventoryAsync(item, cancellationToken);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(nameof(Inventory.Name), ex.Message);
                return View(item);
            }

            TempData["StatusMessage"] = $"Added \"{created.Name}\" with {created.QuantityOnHand} on hand.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Inventory/Edit/4
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var item = await _inventory.GetInventoryAsync(id, cancellationToken);
            if (item is null)
            {
                return NotFound();
            }

            return View(item);
        }

        // POST /Inventory/Edit/4
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Inventory item, CancellationToken cancellationToken)
        {
            if (id != item.InventoryId)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(item);
            }

            bool updated;
            try
            {
                updated = await _inventory.UpdateInventoryAsync(item, cancellationToken);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(nameof(Inventory.Name), ex.Message);
                return View(item);
            }

            if (!updated)
            {
                return NotFound();
            }

            TempData["StatusMessage"] = $"Updated \"{item.Name}\".";
            return RedirectToAction(nameof(Index));
        }

        // GET /Inventory/Delete/4 — confirmation page, the delete itself is POST only.
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var item = await _inventory.GetInventoryAsync(id, cancellationToken);
            if (item is null)
            {
                return NotFound();
            }

            return View(item);
        }

        // POST /Inventory/Delete/4
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
        {
            var result = await _inventory.DeleteInventoryAsync(id, cancellationToken);

            if (!result.Success)
            {
                // A refusal is a normal answer here (the item is still stocked somewhere), so
                // it belongs back on the confirmation page rather than as an error status.
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }

            TempData["StatusMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        // POST /Inventory/Send — refused when the warehouse does not hold enough.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(SendToStoreInput input, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Pick a store and a quantity of at least one.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _inventory.SendToStoreAsync(input, cancellationToken);

            if (result.Success)
            {
                TempData["StatusMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST /Inventory/Receive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Receive(
            int inventoryId,
            int quantity,
            string? note,
            CancellationToken cancellationToken)
        {
            var result = await _inventory.ReceiveIntoWarehouseAsync(
                inventoryId, quantity, note ?? string.Empty, cancellationToken);

            if (result.Success)
            {
                TempData["StatusMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
