using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DemoLab1.Data;
using DemoLab1.Models;

namespace DemoLab1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductOptionController : Controller
    {
        private readonly AppDbContext _context;

        public ProductOptionController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Admin/ProductOption
        public async Task<IActionResult> Index(int? productId)
        {
            // Get all products for the dropdown
            var allProducts = await _context.Products.ToListAsync();
            ViewBag.AllProducts = allProducts;

            IQueryable<ProductOption> query = _context.ProductOptions
                .Include(p => p.Product)
                .Include(p => p.ProductOptionValues);

            if (productId.HasValue)
            {
                query = query.Where(p => p.ProductId == productId);
                ViewBag.ProductId = productId;
                var product = await _context.Products.FindAsync(productId);
                ViewBag.ProductName = product?.ProductName;
            }
            else
            {
                // If no product selected, return empty list
                return View(new List<ProductOption>());
            }

            var options = await query.OrderBy(p => p.Name).ToListAsync();
            return View(options);
        }

        // GET: Admin/ProductOption/Create
        public async Task<IActionResult> Create(int? productId)
        {
            if (!productId.HasValue)
            {
                return RedirectToAction("Index", "Product");
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            ViewBag.ProductId = productId;
            ViewBag.ProductName = product.ProductName;
            return View();
        }

        // POST: Admin/ProductOption/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int productId, [Bind("Name")] ProductOption option)
        {
            if (string.IsNullOrWhiteSpace(option.Name))
            {
                ModelState.AddModelError("Name", "Tên tùy chọn không được để trống");
                ViewBag.ProductId = productId;
                return View(option);
            }

            option.ProductId = productId;
            _context.Add(option);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index", new { productId });
        }

        // GET: Admin/ProductOption/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var option = await _context.ProductOptions
                .Include(p => p.ProductOptionValues)
                .FirstOrDefaultAsync(m => m.ProductOptionId == id);

            if (option == null)
            {
                return NotFound();
            }

            return View(option);
        }

        // POST: Admin/ProductOption/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProductOptionId,ProductId,Name")] ProductOption option)
        {
            if (id != option.ProductOptionId)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(option.Name))
            {
                ModelState.AddModelError("Name", "Tên tùy chọn không được để trống");
                return View(option);
            }

            try
            {
                _context.Update(option);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductOptionExists(option.ProductOptionId))
                {
                    return NotFound();
                }
                throw;
            }

            return RedirectToAction("Index", new { productId = option.ProductId });
        }

        // GET: Admin/ProductOption/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var option = await _context.ProductOptions
                .Include(p => p.Product)
                .FirstOrDefaultAsync(m => m.ProductOptionId == id);

            if (option == null)
            {
                return NotFound();
            }

            return View(option);
        }

        // POST: Admin/ProductOption/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var option = await _context.ProductOptions.FindAsync(id);
            if (option != null)
            {
                var productId = option.ProductId;
                _context.ProductOptions.Remove(option);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", new { productId });
            }

            return RedirectToAction("Index");
        }

        // AJAX: Add option value
        [HttpPost]
        public async Task<IActionResult> AddValue([FromBody] AddValueRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Value))
            {
                return BadRequest("Giá trị không được để trống");
            }

            var optionValue = new ProductOptionValue
            {
                ProductOptionId = request.ProductOptionId,
                Value = request.Value.Trim(),
                Price = request.Price
            };

            _context.Add(optionValue);
            await _context.SaveChangesAsync();

            return Ok(new { id = optionValue.ProductOptionValueId, value = optionValue.Value, price = optionValue.Price });
        }

        // AJAX: Update option value price
        [HttpPost]
        public async Task<IActionResult> UpdateValuePrice([FromBody] UpdatePriceRequest request)
        {
            var value = await _context.ProductOptionValues.FindAsync(request.ValueId);
            if (value == null)
            {
                return NotFound();
            }

            value.Price = request.Price;
            await _context.SaveChangesAsync();

            return Ok();
        }

        // AJAX: Delete option value
        [HttpPost]
        public async Task<IActionResult> DeleteValue(int valueId)
        {
            var value = await _context.ProductOptionValues.FindAsync(valueId);
            if (value == null)
            {
                return NotFound();
            }

            _context.ProductOptionValues.Remove(value);
            await _context.SaveChangesAsync();

            return Ok();
        }

        private bool ProductOptionExists(int id)
        {
            return _context.ProductOptions.Any(e => e.ProductOptionId == id);
        }

        public class AddValueRequest
        {
            public int ProductOptionId { get; set; }
            public string Value { get; set; }
            public decimal Price { get; set; }
        }

        public class UpdatePriceRequest
        {
            public int ValueId { get; set; }
            public decimal Price { get; set; }
        }
    }
}
