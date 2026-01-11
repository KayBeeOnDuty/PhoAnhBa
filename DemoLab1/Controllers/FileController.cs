using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DemoLab1.Controllers
{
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

        // GET: /File
        public IActionResult Index()
        {
            var files = Directory.GetFiles(_uploadRoot)
                                 .Select(Path.GetFileName)
                                 .OrderBy(f => f)
                                 .ToList();
            return View(files);
        }

        // GET: /File/Upload
        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        // POST: /File/Upload
        [HttpPost]
        [RequestSizeLimit(50_000_000)] // 50 MB ví dụ
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ViewBag.Message = "Vui lòng chọn tệp để tải lên.";
                return View();
            }

            // Upload file lên Cloudinary
            var uploadParams = new ImageUploadParams()
            {
                File = new FileDescription(file.FileName, file.OpenReadStream()),
                Folder = "uploads_demo" // thư mục trên Cloudinary
            };

            var uploadResult = await _cloudinary.UploadAsync(uploadParams);

            if (uploadResult.StatusCode == System.Net.HttpStatusCode.OK)
            {
                ViewBag.Message = "Tải lên thành công!";
                ViewBag.ImageUrl = uploadResult.SecureUrl.ToString();
            }
            else
            {
                ViewBag.Message = "Tải lên thất bại!";
            }

            return View();
        }

        // GET: /File/Download?name=xxx
        [HttpGet]
        public IActionResult Download(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest("Thiếu tên tệp.");

            // Chỉ tên tệp, tránh traversal
            var safeName = Path.GetFileName(name);
            var fullPath = Path.Combine(_uploadRoot, safeName);

            if (!System.IO.File.Exists(fullPath))
                return NotFound();

            // Xác định content type đơn giản (có thể dùng FileExtensionContentTypeProvider)
            var contentType = extToContentType(Path.GetExtension(fullPath));
            return PhysicalFile(fullPath, contentType, safeName);
        }

        private string extToContentType(string ext)
        {
            return ext.ToLowerInvariant() switch
            {
                ".txt" => "text/plain",
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                _ => "application/octet-stream"
            };
        }
    }
}