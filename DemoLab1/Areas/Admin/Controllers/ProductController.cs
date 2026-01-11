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

namespace DemoLab1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;
        private readonly CloudinaryService _cloudinaryService;

        public ProductController(AppDbContext context, CloudinaryService cloudinaryService)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
        }

        // GET: Admin/Product - Danh sách sản phẩm với tìm kiếm
        public async Task<IActionResult> Index([FromQuery] ProductSearchModel search)
        {
            var query = _context.Products.AsQueryable();

            // Tìm kiếm theo tên
            if (!string.IsNullOrWhiteSpace(search.Name))
            {
                query = query.Where(p => p.ProductName.Contains(search.Name));
            }

            // Tìm kiếm theo giá tối thiểu
            if (search.MinPrice.HasValue)
            {
                query = query.Where(p => p.Price >= search.MinPrice.Value);
            }

            // Tìm kiếm theo giá tối đa
            if (search.MaxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= search.MaxPrice.Value);
            }

            var products = await query.ToListAsync();
            ViewBag.Search = search;
            return View(products);
        }

        // GET: Admin/Product/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: Admin/Product/Create
        public async Task<IActionResult> Create()
        {
            var categories = await _context.Categories.ToListAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "CategoryName");
            return View();
        }

        // POST: Admin/Product/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromForm] Product product, IFormFile imageFile, 
            [FromForm] List<ProductOptionDto> Options)
        {
            if (!ModelState.IsValid)
            {
                var categories = await _context.Categories.ToListAsync();
                ViewBag.Categories = new SelectList(categories, "Id", "CategoryName");
                return View(product);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                var imageUrl = await _cloudinaryService.UploadImageAsync(imageFile);
                product.ImageUrl = imageUrl;
            }

            _context.Add(product);
            await _context.SaveChangesAsync();

            // Add product options if provided
            if (Options != null && Options.Any())
            {
                foreach (var optionDto in Options)
                {
                    if (!string.IsNullOrWhiteSpace(optionDto.Name) && optionDto.Values != null && optionDto.Values.Any())
                    {
                        var productOption = new ProductOption
                        {
                            ProductId = product.ProductId,
                            Name = optionDto.Name
                        };
                        _context.ProductOptions.Add(productOption);
                        await _context.SaveChangesAsync();

                        foreach (var value in optionDto.Values)
                        {
                            if (!string.IsNullOrWhiteSpace(value))
                            {
                                var optionValue = new ProductOptionValue
                                {
                                    ProductOptionId = productOption.ProductOptionId,
                                    Value = value
                                };
                                _context.ProductOptionValues.Add(optionValue);
                            }
                        }
                        await _context.SaveChangesAsync();
                    }
                }
            }

            TempData["Success"] = "Tạo sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }

        // DTO for receiving product options from form
        public class ProductOptionDto
        {
            public string Name { get; set; }
            public List<string> Values { get; set; }
        }

        // GET: Admin/Product/Edit/5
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
            
            var categories = await _context.Categories.ToListAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "CategoryName", product.CategoryId);
            
            return View(product);
        }

        // POST: Admin/Product/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [FromForm] Product product)
        {
            if (id != product.ProductId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var categories = await _context.Categories.ToListAsync();
                ViewBag.Categories = new SelectList(categories, "Id", "CategoryName", product.CategoryId);
                return View(product);
            }

            try
            {
                var productInDb = await _context.Products.FindAsync(id);
                if (productInDb == null)
                    return NotFound();

                // Cập nhật các trường cơ bản
                productInDb.ProductName = product.ProductName;
                productInDb.Price = product.Price;
                productInDb.Stock = product.Stock;
                productInDb.Description = product.Description;
                productInDb.CategoryId = product.CategoryId;

                // Xử lý ảnh từ form request
                var imageFile = Request.Form.Files["imageFile"];
                if (imageFile != null && imageFile.Length > 0)
                {
                    productInDb.ImageUrl = await _cloudinaryService.UploadImageAsync(imageFile, productInDb.ImageUrl);
                }

                _context.Update(productInDb);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật sản phẩm thành công!";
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

        // GET: Admin/Product/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Admin/Product/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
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
    }
}
