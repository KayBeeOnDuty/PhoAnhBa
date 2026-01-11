using DemoLab1.Data;
using DemoLab1.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace DemoLab1.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _db;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            AppDbContext db)

        {
            _signInManager = signInManager;
            _userManager = userManager;
            _db = db;
        }

        // GET: Account/Login
        [HttpGet, AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (string.IsNullOrWhiteSpace(username))
                ModelState.AddModelError(nameof(username), "Vui lòng nhập tên đăng nhập, email hoặc số điện thoại.");
            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError(nameof(password), "Vui lòng nhập mật khẩu.");
            if (!ModelState.IsValid)
                return View();

            try
            {
                // ✅ Bước 1: Tìm user theo username, email hoặc phone
                ApplicationUser appUser = null;
                User domainUser = null;

                // Thử tìm theo username trong ApplicationUser trước
                appUser = await _userManager.FindByNameAsync(username);

                // Nếu không tìm thấy, tìm trong bảng Users theo email hoặc phone
                if (appUser == null)
                {
                    domainUser = await _db.AppUsers
                        .FirstOrDefaultAsync(u => u.Email == username);

                    if (domainUser != null)
                    {
                        // Tìm ApplicationUser tương ứng với DomainUser
                        appUser = await _userManager.Users
                            .FirstOrDefaultAsync(u => u.DomainUserId == domainUser.UserId);
                    }
                }

                // ✅ Bước 2: Kiểm tra trạng thái tài khoản
                if (appUser != null && appUser.DomainUserId.HasValue)
                {
                    domainUser = await _db.AppUsers.FindAsync(appUser.DomainUserId.Value);
                    if (domainUser != null && !domainUser.Status)
                    {
                        ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");
                        return View();
                    }
                }

                // ✅ Bước 3: Thử đăng nhập
                if (appUser != null)
                {
                    // Đăng nhập bằng UserName của ApplicationUser
                    var result = await _signInManager.PasswordSignInAsync(
                        appUser.UserName,
                        password,
                        false,
                        lockoutOnFailure: true
                    );

                    if (result.Succeeded)
                    {
                        // Kiểm tra lại trạng thái sau khi đăng nhập
                        if (appUser.DomainUserId.HasValue)
                        {
                            domainUser = await _db.AppUsers.FindAsync(appUser.DomainUserId.Value);
                            if (domainUser != null && !domainUser.Status)
                            {
                                await _signInManager.SignOutAsync();
                                ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");
                                return View();
                            }
                        }

                        // Chuyển hướng theo role
                        var roles = await _userManager.GetRolesAsync(appUser);
                        if (roles.Contains("Admin"))
                        {
                            TempData["success"] = $"Đăng nhập thành công! Xin chào.";
                            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                        }

                        TempData["success"] = $"Đăng nhập thành công! Xin chào.";
                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                            return Redirect(returnUrl);
                        return RedirectToAction("Index", "Home");
                    }

                    if (result.IsLockedOut)
                        ModelState.AddModelError("", "Tài khoản bị khóa do đăng nhập sai quá nhiều lần.");
                    else if (result.IsNotAllowed)
                        ModelState.AddModelError("", "Tài khoản chưa được kích hoạt.");
                    else
                        ModelState.AddModelError("", "Mật khẩu không đúng.");
                }
                else
                {
                    ModelState.AddModelError("", "Không tìm thấy tài khoản với thông tin đã nhập.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for {Username}", username);
                ModelState.AddModelError("", "Có lỗi xảy ra khi đăng nhập.");
            }

            return View();
        }

        // GET: Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        //// POST: Account/Login
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        //{
        //    ViewData["ReturnUrl"] = returnUrl;

        //    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        //    {
        //        ModelState.AddModelError("", "Tên đăng nhập và mật khẩu không được để trống.");
        //        return View();
        //    }

        //    var result = await _signInManager.PasswordSignInAsync(username, password, isPersistent: false, lockoutOnFailure: false);

        //    if (result.Succeeded)
        //    {
        //        // Kiểm tra role và redirect phù hợp
        //        var user = await _userManager.FindByNameAsync(username);
        //        if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
        //        {
        //            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        //        }
        //        return RedirectToLocal(returnUrl);
        //    }

        //    if (result.IsLockedOut)
        //    {
        //        ModelState.AddModelError("", "Tài khoản đã bị khóa. Vui lòng thử lại sau.");
        //    }
        //    else
        //    {
        //        ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không chính xác.");
        //    }

        //    return View();
        //}

        // GET: Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string username, string password, string confirmPassword)
        {
            if (password != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu và xác nhận mật khẩu không khớp.");
                return View();
            }

            var user = new ApplicationUser 
            { 
                UserName = username, 
                Email = username 
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                // Tự động gán role "User" cho người đăng ký mới
                await _userManager.AddToRoleAsync(user, "User");
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View();
        }

        // POST: Account/Logout
        [HttpPost("account/logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await _signInManager.SignOutAsync();

            return RedirectToAction("Login");
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }
        [Route("account/google-login")]
        public IActionResult GoogleLogin()
        {
            var redirectUrl = Url.Action("GoogleResponse", "Account");
            var properties = new AuthenticationProperties { RedirectUri = redirectUrl };

            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }
        [HttpGet("signin-google")]
        public async Task<IActionResult> GoogleResponse()
        {
            //LẤY ĐÚNG CLAIM TỪ GOOGLE
            var result = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);

            if (!result.Succeeded)
                return RedirectToAction("Login");

            var claims = result.Principal.Claims;

            var googleId = claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            var email = claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var name = claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
            var avatar = claims.FirstOrDefault(c => c.Type == "picture")?.Value;

            // Debug xem Google trả gì
            foreach (var c in claims)
            {
                Console.WriteLine($"{c.Type} = {c.Value}");
            }

            // Tìm user theo Google ID
            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                // Tạo user mới nếu chưa tồn tại
                user = new ApplicationUser
                {
                    Email = email,
                    UserName = email,
                    EmailConfirmed = true,
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    return RedirectToAction("Login");
                }

                // Thêm Google login
                await _userManager.AddLoginAsync(user, new Microsoft.AspNetCore.Identity.UserLoginInfo(
                    GoogleDefaults.AuthenticationScheme, googleId, "Google"));

                // Gán role User
                await _userManager.AddToRoleAsync(user, "User");
            }
            else
            {
                //// Update GoogleId nếu chưa có
                //if (string.IsNullOrEmpty(user.GoogleId))
                //{
                //    user.GoogleId = googleId;
                //    await _userManager.UpdateAsync(user);
                //}

                // Thêm Google login nếu chưa có
                var logins = await _userManager.GetLoginsAsync(user);
                if (!logins.Any(l => l.LoginProvider == GoogleDefaults.AuthenticationScheme))
                {
                    await _userManager.AddLoginAsync(user, new Microsoft.AspNetCore.Identity.UserLoginInfo(
                        GoogleDefaults.AuthenticationScheme, googleId, "Google"));
                }
            }

            // Đăng nhập user
            await _signInManager.SignInAsync(user, isPersistent: true);

            return RedirectToAction("Index", "Home");
        }
        public async Task<IActionResult> Profile(string? returnUrl = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            ViewBag.Email = user.Email;
            ViewBag.Name = user.UserName;
            ViewBag.ReturnUrl = returnUrl;

            // Kiểm tra nếu có returnUrl và địa chỉ trống -> hiển thị thông báo
            if (!string.IsNullOrEmpty(returnUrl) && string.IsNullOrEmpty(user.DeliveryAddress))
            {
                TempData["Warning"] = "Vui lòng nhập đầy đủ địa chỉ giao hàng để tiếp tục mua hàng!";
            }

            // Tạo model với dữ liệu hiện tại
            var model = new ViewModels.UserAddressViewModel
            {
                FullName = user.UserName ?? "",
                Email = user.Email ?? "",
                Phone = user.PhoneNumber ?? "",
                DeliveryAddress = user.DeliveryAddress ?? ""
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile([FromForm] ViewModels.UserAddressViewModel model, string? returnUrl = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Email = user.Email;
                ViewBag.Name = user.UserName;
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            try
            {
                // Cập nhật email nếu khác
                if (!string.IsNullOrEmpty(model.Email) && model.Email != user.Email)
                {
                    var setEmailResult = await _userManager.SetEmailAsync(user, model.Email);
                    if (!setEmailResult.Succeeded)
                    {
                        ModelState.AddModelError("", "Không thể cập nhật email");
                        ViewBag.Email = user.Email;
                        ViewBag.Name = user.UserName;
                        ViewBag.ReturnUrl = returnUrl;
                        return View(model);
                    }
                }

                // Cập nhật phone nếu có
                if (!string.IsNullOrEmpty(model.Phone))
                {
                    await _userManager.SetPhoneNumberAsync(user, model.Phone);
                }

                // Cập nhật delivery address nếu có
                if (!string.IsNullOrEmpty(model.DeliveryAddress))
                {
                    user.DeliveryAddress = model.DeliveryAddress;
                }

                await _userManager.UpdateAsync(user);

                TempData["Success"] = "Cập nhật thông tin thành công!";
                
                // Nếu có returnUrl, redirect về đó, nếu không thì ở lại Profile
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction(nameof(Profile));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Lỗi: {ex.Message}");
                ViewBag.Email = user.Email;
                ViewBag.Name = user.UserName;
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }
        }
    }
}