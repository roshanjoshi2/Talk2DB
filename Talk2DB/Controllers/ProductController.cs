using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Talk2DB.Models;
using Talk2DB.Services;

namespace Talk2DB.Controllers
{
    public class ProductController : Controller
    {
        private readonly IProductService _products;
        private readonly IInventoryService _inventory;

        public ProductController(IProductService products, IInventoryService inventory)
        {
            _products = products;
            _inventory = inventory;
        }

        // GET /Product?categoryId=3&storeId=1&search=milk
        public async Task<IActionResult> Index(ProductFilter filter, CancellationToken cancellationToken)
        {
            var model = await _products.BuildProductListAsync(filter, cancellationToken);
            return View(model);
        }

        // GET /Product/Details/42
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var product = await _products.GetProductAsync(id, cancellationToken);
            if (product is null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET /Product/Create
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            await LoadInventoryOptionsAsync(cancellationToken);
            return View(new Product());
        }

        // POST /Product/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                await LoadInventoryOptionsAsync(cancellationToken);
                return View(product);
            }

            Product created;
            try
            {
                created = await _products.CreateProductAsync(product, cancellationToken);
            }
            catch (ArgumentException ex)
            {
                // The row has to hang off a real inventory item; say so on the field itself.
                ModelState.AddModelError(nameof(Product.InventoryId), ex.Message);
                await LoadInventoryOptionsAsync(cancellationToken);
                return View(product);
            }

            TempData["StatusMessage"] =
                $"Added \"{created.Name}\" at {created.Store}. Send stock from Inventory to fill it.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Product/Edit/42
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var product = await _products.GetProductAsync(id, cancellationToken);
            if (product is null)
            {
                return NotFound();
            }

            var master = await _inventory.GetInventoryAsync(product.InventoryId, cancellationToken);
            ViewBag.InventoryName = master?.Name;

            return View(product);
        }

        // POST /Product/Edit/42
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, CancellationToken cancellationToken)
        {
            if (id != product.ProductId)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                var master = await _inventory.GetInventoryAsync(product.InventoryId, cancellationToken);
                ViewBag.InventoryName = master?.Name;
                return View(product);
            }

            var updated = await _products.UpdateProductAsync(product, cancellationToken);
            if (!updated)
            {
                return NotFound();
            }

            TempData["StatusMessage"] = $"Updated \"{product.Name}\".";
            return RedirectToAction(nameof(Index));
        }

        // GET /Product/Delete/42 — confirmation page, the delete itself is POST only.
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var product = await _products.GetProductAsync(id, cancellationToken);
            if (product is null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST /Product/Delete/42
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
        {
            var deleted = await _products.DeleteProductAsync(id, cancellationToken);
            if (!deleted)
            {
                return NotFound();
            }

            TempData["StatusMessage"] = "Product deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Fills the "stocked from" drop-down on the create form.
        private async Task LoadInventoryOptionsAsync(CancellationToken cancellationToken)
        {
            var items = await _inventory.ListInventoryAsync(cancellationToken: cancellationToken);

            ViewBag.InventoryOptions = items
                .Select(i => new SelectListItem($"{i.Name} ({i.QuantityOnHand} in warehouse)", i.InventoryId.ToString()))
                .ToList();
        }
    }
}
