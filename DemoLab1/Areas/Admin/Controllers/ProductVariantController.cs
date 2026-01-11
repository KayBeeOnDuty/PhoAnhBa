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
    public class ProductVariantController : Controller
    {
        private readonly AppDbContext _context;

        public ProductVariantController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Admin/ProductVariant - Danh sách biến thể sản phẩm
        public async Task<IActionResult> Index()
        {
            var variants = await _context.ProductVariants
                .Include(pv => pv.Product)
                .ToListAsync();
            return View(variants);
        }

        // GET: Admin/ProductVariant/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var productVariant = await _context.ProductVariants
                .Include(pv => pv.Product)
                .FirstOrDefaultAsync(m => m.ProductVariantId == id);
            if (productVariant == null)
            {
                return NotFound();
            }

            return View(productVariant);
        }

        // GET: Admin/ProductVariant/Create
        public async Task<IActionResult> Create()
        {
            var products = await _context.Products.ToListAsync();
            ViewBag.Products = new SelectList(products, "ProductId", "ProductName");
            return View();
        }

        // POST: Admin/ProductVariant/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromForm] ProductVariant productVariant)
        {
            // Kiểm tra SKU trùng lặp
            var existingSku = await _context.ProductVariants
                .FirstOrDefaultAsync(pv => pv.SKU == productVariant.SKU);
            
            if (existingSku != null)
            {
                ModelState.AddModelError("SKU", "Mã SKU này đã tồn tại. Vui lòng sử dụng mã khác.");
            }

            if (!ModelState.IsValid)
            {
                var products = await _context.Products.ToListAsync();
                ViewBag.Products = new SelectList(products, "ProductId", "ProductName");
                return View(productVariant);
            }

            _context.Add(productVariant);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Thêm biến thể thành công!";
            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/ProductVariant/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var productVariant = await _context.ProductVariants.FindAsync(id);
            if (productVariant == null)
            {
                return NotFound();
            }

            var products = await _context.Products.ToListAsync();
            ViewBag.Products = new SelectList(products, "ProductId", "ProductName", productVariant.ProductId);
            return View(productVariant);
        }

        // POST: Admin/ProductVariant/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [FromForm] ProductVariant productVariant)
        {
            if (id != productVariant.ProductVariantId)
            {
                return NotFound();
            }

            // Kiểm tra SKU trùng lặp (trừ chính biến thể đang sửa)
            var existingSku = await _context.ProductVariants
                .FirstOrDefaultAsync(pv => pv.SKU == productVariant.SKU && pv.ProductVariantId != id);
            
            if (existingSku != null)
            {
                ModelState.AddModelError("SKU", "Mã SKU này đã tồn tại. Vui lòng sử dụng mã khác.");
            }

            if (!ModelState.IsValid)
            {
                var products = await _context.Products.ToListAsync();
                ViewBag.Products = new SelectList(products, "ProductId", "ProductName", productVariant.ProductId);
                return View(productVariant);
            }

            try
            {
                _context.Update(productVariant);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật biến thể thành công!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductVariantExists(productVariant.ProductVariantId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/ProductVariant/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var productVariant = await _context.ProductVariants
                .Include(pv => pv.Product)
                .FirstOrDefaultAsync(m => m.ProductVariantId == id);
            if (productVariant == null)
            {
                return NotFound();
            }

            return View(productVariant);
        }

        // POST: Admin/ProductVariant/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var productVariant = await _context.ProductVariants.FindAsync(id);
            if (productVariant != null)
            {
                _context.ProductVariants.Remove(productVariant);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProductVariantExists(int id)
        {
            return _context.ProductVariants.Any(e => e.ProductVariantId == id);
        }
    }
}
