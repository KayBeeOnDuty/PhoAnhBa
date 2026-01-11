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
    public class ComboController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly string _uploadsFolder = "uploads/combo";

        public ComboController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: Admin/Combo
        public async Task<IActionResult> Index()
        {
            var combos = await _context.Combos
                .Include(c => c.ComboItems)
                   .ThenInclude(ci => ci.ProductVariant)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(combos);
        }

        // GET: Admin/Combo/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var combo = await _context.Combos
                .Include(c => c.ComboItems)
                    .ThenInclude(ci => ci.ProductVariant)
                    .ThenInclude(pv => pv.Product)
                .FirstOrDefaultAsync(m => m.ComboId == id);
            if (combo == null)
            {
                return NotFound();
            }

            return View(combo);
        }

        // GET: Admin/Combo/Create
        public IActionResult Create()
        {
            var variants = _context.ProductVariants
                .Include(x => x.Product)
                .ToList()
                .Select(v => new {
                    id = v.ProductVariantId,
                    sku = v.SKU,
                    price = v.Price,
                    name = v.VariantName,
                    productName = v.Product?.ProductName ?? "Unknown"
                })
                .ToList();
            
            ViewBag.Variants = System.Text.Json.JsonSerializer.Serialize(variants);
            return View(new Combo());
        }

        // POST: Admin/Combo/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Combo combo, IFormFile ImageFile)
        {
            combo.CreatedAt = DateTime.Now;
            //UPLOAD ẢNH VÀO WWWROOT
            if (ImageFile != null && ImageFile.Length > 0)
            {
                //Tạo thư mục nếu chưa tồn tại
                var folderPath = Path.Combine(_webHostEnvironment.WebRootPath, _uploadsFolder);
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }
                //Tạo tên file độc nhất
                var fileName = Guid.NewGuid().ToString()
                    + Path.GetExtension(ImageFile.FileName);
                var filePath = Path.Combine(folderPath, fileName);
                //Copy file vào thư mục wwwroot
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                //Lưu đường dẫn ảnh vào combo
                combo.ImageUrl = "/" + _uploadsFolder + "/" + fileName;
            }
            //Tính tiền combo
            decimal total = 0;
            foreach (var item in combo.ComboItems)
            {
                var variant = await _context.ProductVariants
                    .Include(v => v.Product)
                    .FirstOrDefaultAsync(v => v.ProductVariantId == item.ProductVariantId);
                if (variant == null) continue;
                item.ProductId = variant.ProductId;
                item.Price = variant.Price * item.Quantity;

                total += item.Price;
            }

            if(combo.Price == 0)
                combo.Price = total;
            _context.Combos.Add(combo);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // GET: Admin/Combo/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var combo = await _context.Combos
                .Include(c => c.ComboItems)
                    .ThenInclude(ci => ci.ProductVariant)
                    .ThenInclude(pv => pv.Product)
                .FirstOrDefaultAsync(c => c.ComboId == id);
            if (combo == null)
            {
                return NotFound();
            }

            // Populate variants for dropdown
            var variants = _context.ProductVariants
                .Include(x => x.Product)
                .ToList()
                .Select(v => new {
                    id = v.ProductVariantId,
                    sku = v.SKU,
                    price = v.Price,
                    name = v.VariantName,
                    productName = v.Product?.ProductName ?? "Unknown"
                })
                .ToList();
            
            ViewBag.Variants = System.Text.Json.JsonSerializer.Serialize(variants);
            return View(combo);
        }

        // POST: Admin/Combo/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Combo combo, IFormFile imageFile)
        {
            if (id != combo.ComboId)
            {
                return NotFound();
            }

            // Remove ImageUrl and ComboItems from ModelState validation
            ModelState.Remove("ImageUrl");
            ModelState.Remove("ComboItems");

            if (ModelState.IsValid)
            {
                try
                {
                    // Get existing combo with items
                    var existingCombo = await _context.Combos
                        .Include(c => c.ComboItems)
                        .FirstOrDefaultAsync(c => c.ComboId == id);

                    if (existingCombo == null)
                    {
                        return NotFound();
                    }

                    // Update basic properties
                    existingCombo.Name = combo.Name;
                    existingCombo.Description = combo.Description;
                    existingCombo.Price = combo.Price;

                    // Handle image upload
                    if (imageFile != null && imageFile.Length > 0)
                    {
                        var folderPath = Path.Combine(_webHostEnvironment.WebRootPath, _uploadsFolder);
                        if (!Directory.Exists(folderPath))
                        {
                            Directory.CreateDirectory(folderPath);
                        }

                        var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                        var filePath = Path.Combine(folderPath, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await imageFile.CopyToAsync(fileStream);
                        }

                        existingCombo.ImageUrl = $"/{_uploadsFolder}/{uniqueFileName}";
                    }
                    // Keep existing image if no new file uploaded (existingCombo already has the old ImageUrl)

                    // Remove old combo items only if new items are provided
                    if (combo.ComboItems != null && combo.ComboItems.Count > 0)
                    {
                        _context.ComboItems.RemoveRange(existingCombo.ComboItems);
                        existingCombo.ComboItems.Clear();

                        // Add new combo items
                        decimal total = 0;
                        foreach (var item in combo.ComboItems)
                        {
                            var variant = await _context.ProductVariants
                                .Include(v => v.Product)
                                .FirstOrDefaultAsync(v => v.ProductVariantId == item.ProductVariantId);
                            
                            if (variant == null) continue;

                            item.ProductId = variant.ProductId;
                            item.Price = variant.Price * item.Quantity;
                            item.ComboId = id;
                            
                            existingCombo.ComboItems.Add(item);
                            total += item.Price;
                        }
                    }

                    _context.Update(existingCombo);
                    await _context.SaveChangesAsync();
                    
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ComboExists(combo.ComboId))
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

            // Populate variants for error case
            var variants = _context.ProductVariants
                .Include(x => x.Product)
                .ToList()
                .Select(v => new {
                    id = v.ProductVariantId,
                    sku = v.SKU,
                    price = v.Price,
                    name = v.VariantName,
                    productName = v.Product?.ProductName ?? "Unknown"
                })
                .ToList();
            
            ViewBag.Variants = System.Text.Json.JsonSerializer.Serialize(variants);
            return View(combo);
        }

        // GET: Admin/Combo/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var combo = await _context.Combos
                .FirstOrDefaultAsync(m => m.ComboId == id);
            if (combo == null)
            {
                return NotFound();
            }

            return View(combo);
        }

        // POST: Admin/Combo/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var combo = await _context.Combos.FindAsync(id);
            if (combo != null)
            {
                _context.Combos.Remove(combo);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ComboExists(int id)
        {
            return _context.Combos.Any(e => e.ComboId == id);
        }
    }
}
