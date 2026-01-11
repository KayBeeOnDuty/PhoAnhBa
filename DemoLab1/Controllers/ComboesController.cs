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

namespace DemoLab1.Controllers
{
    public class ComboesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly string _uploadsFolder = "uploads/combo";

        public ComboesController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: Comboes - Public view for users
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var combos = await _context.Combos
                .Include(c => c.ComboItems)
                   .ThenInclude(ci => ci.ProductVariant)
                   .ThenInclude(pv => pv.Product)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(combos);
        }

        // GET: Comboes/Details/5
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

        // GET: Comboes/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewBag.Variants = _context.ProductVariants
                .Include(x=> x.Product)
                .ToList();
            return View(new Combo());
        }

        // POST: Comboes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [Authorize(Roles = "Admin")]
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

        // GET: Comboes/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var combo = await _context.Combos.FindAsync(id);
            if (combo == null)
            {
                return NotFound();
            }
            return View(combo);
        }

        // POST: Comboes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ComboId,Name,Description,Price,ImageUrl,CreatedAt")] Combo combo)
        {
            if (id != combo.ComboId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(combo);
                    await _context.SaveChangesAsync();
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
            return View(combo);
        }

        // GET: Comboes/Delete/5
        [Authorize(Roles = "Admin")]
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

        // POST: Comboes/Delete/5
        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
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
