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
using DemoLab1.Services;

namespace DemoLab1.Controllers
{
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly CloudinaryService _cloudinaryService;

        public ProductsController(AppDbContext context, CloudinaryService cloudinaryService)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
        }

        // ================== Scaffolded (Views) ==================

        // GET: Products - Cho phép Guest xem danh sách
        // Hỗ trợ tìm kiếm theo ProductName, MinPrice, MaxPrice
        [AllowAnonymous]
        public async Task<IActionResult> Index([FromQuery] ProductSearchModel search)
        {
            var query = _context.Products.AsQueryable();

            //name
            if (!string.IsNullOrWhiteSpace(search.Name))
            {
                query = query.Where(p => p.ProductName.Contains(search.Name));
            }
            //min price
            if (search.MinPrice.HasValue)
            {
                query = query.Where(p => p.Price >= search.MinPrice.Value);
            }
            //max price
            if (search.MaxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= search.MaxPrice.Value);
            }
            
            var products = await query.ToListAsync();  // ✅ Execute query

            ViewBag.Search=search;  // ✅ Truyền dữ liệu tìm kiếm lại lên View
            return View(products);  // ✅ Truyền dữ liệu lên View
        }

        // GET: Products/Details/5 - Yêu cầu đăng nhập
        [Authorize]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.ProductVariants)
                .Include(p => p.ProductOptions)
                    .ThenInclude(po => po.ProductOptionValues)
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: Products/Create - Chỉ Admin
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Products/Create - Chỉ Admin
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromForm] Product product, IFormFile imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(product);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                var imageUrl = await _cloudinaryService.UploadImageAsync(imageFile);
                product.ImageUrl = imageUrl;
            }

            _context.Add(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Products/Edit/5 - Chỉ Admin
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // POST: Products/Edit/5 - Chỉ Admin
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, [FromForm] Product product, IFormFile imageFile)
        {
            if (id != product.ProductId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid) return View(product);

            try
            {
                var productInDb = await _context.Products.FindAsync(id);
                if (productInDb == null) return NotFound();
                // Cập nhật các trường cơ bản
                productInDb.ProductName = product.ProductName;
                productInDb.Price = product.Price;
                productInDb.Stock = product.Stock;
                if (imageFile != null && imageFile.Length > 0)
                {
                    productInDb.ImageUrl = await _cloudinaryService.UploadImageAsync(imageFile, productInDb.ImageUrl);
                }

                _context.Update(productInDb);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(product.ProductId))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
        }

        // GET: Products/Delete/5 - Chỉ Admin
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Products/Delete/5 (scaffolded for views) - Chỉ Admin
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.ProductId == id);
        }

        // ================== API Requirements (Exercise) ==================
        // 1) GetProducts: HttpGet returns all products (JSON)
        [HttpGet("api/products")]
        public async Task<IActionResult> GetProducts()
        {
            var list = await _context.Products.ToListAsync();
            return Ok(list);
        }

        // 2) ProductOperation: AcceptVerbs POST + PUT
        //    - If ProductId == 0 => create new
        //    - Else update existing
        [AcceptVerbs("POST", "PUT")]
        [Route("api/products")] // same endpoint supports POST & PUT
        public async Task<IActionResult> ProductOperation([FromBody] Product product)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (product.ProductId == 0)
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                return CreatedAtAction(nameof(GetSingleProductById), new { id = product.ProductId }, product);
            }
            else
            {
                var existing = await _context.Products.FindAsync(product.ProductId);
                if (existing == null)
                    return NotFound($"Product with id {product.ProductId} not found.");

                existing.ProductName = product.ProductName;
                existing.Price = product.Price;
                existing.Stock = product.Stock;
                await _context.SaveChangesAsync();
                return Ok(existing);
            }
        }

        // 3) RemoveProduct: HttpDelete by ProductId
        [HttpDelete("api/products/{id:int}")]
        public async Task<IActionResult> RemoveProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // 4) Multiple HttpGet routes to fetch by id or by name
        //    Two route templates mapped to one action.
        [HttpGet("api/products/{id:int}")]
        [HttpGet("api/products/by-name/{name}")]
        public async Task<IActionResult> GetSingleProduct(int? id, string? name)
        {
            Product? product = null;
            if (id.HasValue)
            {
                product = await _context.Products.FindAsync(id.Value);
            }
            else if (!string.IsNullOrWhiteSpace(name))
            {
                product = await _context.Products
                    .FirstOrDefaultAsync(p => p.ProductName.ToLower() == name.ToLower());
            }

            if (product == null)
                return NotFound();
            return Ok(product);
        }

        // Helper (used by CreatedAtAction above) - single route strictly by id
        [NonAction]
        public async Task<IActionResult> GetSingleProductById(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return Ok(product);
        }
    }
}
