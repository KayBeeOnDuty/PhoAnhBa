using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DemoLab1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class FileController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly string _uploadRoot;
        private readonly Cloudinary _cloudinary = new Cloudinary(new Account(
            "Bẻo",    // Thay bằng Cloud name của bạn
            "384932993292286",       // Thay bằng API Key của bạn
            "KAPoADpVCc6cYwdrUnneDZTEy0Y"     // Thay bằng API Secret của bạn
        ));

        // Có thể giới hạn phần mở rộng hợp lệ
        private static readonly string[] AllowedExtensions = [".txt", ".pdf", ".png", ".jpg", ".jpeg"];

        public FileController(IWebHostEnvironment env)
        {
            _env = env;
            _uploadRoot = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(_uploadRoot))
            {
                Directory.CreateDirectory(_uploadRoot);
            }
        }

        // GET: /Admin/File
        public IActionResult Index()
        {
            var files = Directory.GetFiles(_uploadRoot)
                                 .Select(Path.GetFileName)
                                 .OrderBy(f => f)
                                 .ToList();
            return View(files);
        }

        // GET: /Admin/File/Upload
        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        // POST: /Admin/File/Upload
        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("Chưa chọn tệp tin.");
            }

            // Kiểm tra phần mở rộng tệp
            var fileExtension = Path.GetExtension(file.FileName).ToLower();
            if (!AllowedExtensions.Contains(fileExtension))
            {
                return BadRequest($"Phần mở rộng tệp '{fileExtension}' không được phép. Các phần mở rộng được phép: {string.Join(", ", AllowedExtensions)}");
            }

            try
            {
                // Lưu tệp vào thư mục
                var fileName = file.FileName;
                var filePath = Path.Combine(_uploadRoot, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                return RedirectToAction("Index", new { message = $"Tệp '{fileName}' đã tải lên thành công." });
            }
            catch (Exception ex)
            {
                return BadRequest($"Lỗi tải lên: {ex.Message}");
            }
        }

        // GET: /Admin/File/Download/filename
        public IActionResult Download(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return NotFound();
            }

            var filePath = Path.Combine(_uploadRoot, name);

            // Kiểm tra tệp có tồn tại không
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var memory = new MemoryStream();
            using (var stream = new FileStream(filePath, FileMode.Open))
            {
                stream.CopyTo(memory);
            }
            memory.Position = 0;
            return File(memory, GetContentType(filePath), Path.GetFileName(filePath));
        }

        // POST: /Admin/File/Delete/filename
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return NotFound();
            }

            var filePath = Path.Combine(_uploadRoot, name);

            // Kiểm tra tệp có tồn tại không
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            try
            {
                System.IO.File.Delete(filePath);
                return RedirectToAction("Index", new { message = $"Tệp '{name}' đã xóa thành công." });
            }
            catch (Exception ex)
            {
                return BadRequest($"Lỗi xóa tệp: {ex.Message}");
            }
        }

        private string GetContentType(string path)
        {
            var types = new Dictionary<string, string>
            {
                {".txt", "text/plain"},
                {".pdf", "application/pdf"},
                {".png", "image/png"},
                {".jpg", "image/jpeg"},
                {".jpeg", "image/jpeg"}
            };
            var ext = Path.GetExtension(path).ToLowerInvariant();
            return types.ContainsKey(ext) ? types[ext] : "application/octet-stream";
        }
    }
}
