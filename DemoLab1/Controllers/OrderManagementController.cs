using DemoLab1.Data;
using DemoLab1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoLab1.Controllers
{
    [Authorize]
    [Route("order-management")]
    public class OrderManagementController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderManagementController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: My Orders
        [HttpGet("my-orders")]
        public async Task<IActionResult> MyOrders()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var orders = await _context.Orders
                .Where(o => o.UserId == user.Id)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.ProductVariant)
                .ThenInclude(pv => pv.Product)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: Cart
        [HttpGet("cart")]
        public async Task<IActionResult> Cart()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get cart items for current user
            var cartItems = await _context.CartItems
                .Where(ci => ci.UserId == user.Id)
                .Include(ci => ci.ProductVariant)
                .ThenInclude(pv => pv.Product)
                .ToListAsync();

            // Create a temporary order object to display in cart view
            var tempOrder = new Order
            {
                OrderId = 0,
                UserId = user.Id,
                CustomerName = user.UserName ?? "Unknown",
                OrderDate = DateTime.Now,
                Status = OrderStatus.Pending.ToString(),
                DeliveryAddress = user.DeliveryAddress,
                TotalPrice = (decimal)cartItems.Sum(ci => ci.Price * ci.Quantity),
                OrderItems = cartItems.Select(ci => new OrderItem
                {
                    OrderItemId = ci.CartItemId,
                    ProductVariantId = ci.ProductVariantId,
                    ProductVariant = ci.ProductVariant,
                    Quantity = ci.Quantity,
                    Price = ci.Price
                }).ToList()
            };

            return View(tempOrder);
        }

        // GET: Checkout
        [HttpGet("checkout")]
        public async Task<IActionResult> Checkout()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            // Get pending order
            var order = await _context.Orders
                .Where(o => o.UserId == user.Id && o.Status == OrderStatus.Pending.ToString())
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.ProductVariant)
                .ThenInclude(pv => pv.Product)
                .FirstOrDefaultAsync();

            if (order == null || !order.OrderItems.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn trống.";
                return RedirectToAction("Index", "Home");
            }

            TempData["Success"] = "Đơn hàng đã được gửi. Vui lòng chờ Admin duyệt!";
            return RedirectToAction("OrderDetails", new { id = order.OrderId });
        }

        // GET: Order Details
        [HttpGet("order/{id}")]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var order = await _context.Orders
                .Where(o => o.OrderId == id && o.UserId == user.Id)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.ProductVariant)
                .ThenInclude(pv => pv.Product)
                .FirstOrDefaultAsync();

            if (order == null) return NotFound();

            return View(order);
        }

        // POST: Add to Order / Add to Cart
        [HttpPost("add-to-order")]
        public async Task<IActionResult> AddToOrder(int productVariantId, int quantity)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            // Kiểm tra địa chỉ giao hàng
            if (string.IsNullOrEmpty(user.DeliveryAddress))
            {
                return Json(new { 
                    success = false, 
                    message = "Vui lòng cập nhật địa chỉ giao hàng", 
                    redirectUrl = "/account/profile?returnUrl=/order-management/cart" 
                });
            }

            var variant = await _context.ProductVariants.FindAsync(productVariantId);
            if (variant == null) return Json(new { success = false, message = "Sản phẩm không tồn tại" });

            // Kiểm tra CartItem đã tồn tại?
            var existingCartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == user.Id && ci.ProductVariantId == productVariantId);

            if (existingCartItem != null)
            {
                existingCartItem.Quantity += quantity;
                _context.CartItems.Update(existingCartItem);
            }
            else
            {
                var cartItem = new CartItem
                {
                    UserId = user.Id,
                    ProductVariantId = productVariantId,
                    Quantity = quantity,
                    Price = (double)variant.Price,
                    DeliveryAddress = user.DeliveryAddress,
                    CreatedAt = DateTime.Now
                };
                _context.CartItems.Add(cartItem);
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Thêm vào giỏ hàng thành công" });
        }

        // POST: Add Combo to Order / Add Combo to Cart
        [HttpPost("add-combo-to-order")]
        public async Task<IActionResult> AddComboToOrder(int comboId, int quantity)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            // Kiểm tra địa chỉ giao hàng
            if (string.IsNullOrEmpty(user.DeliveryAddress))
            {
                return Json(new { 
                    success = false, 
                    message = "Vui lòng cập nhật địa chỉ giao hàng", 
                    redirectUrl = "/account/profile?returnUrl=/order-management/cart" 
                });
            }

            var combo = await _context.Combos
                .Include(c => c.ComboItems)
                .FirstOrDefaultAsync(c => c.ComboId == comboId);
            
            if (combo == null) return Json(new { success = false, message = "Combo không tồn tại" });

            // Thêm từng sản phẩm trong combo vào cart
            foreach (var comboItem in combo.ComboItems)
            {
                if (comboItem.ProductVariantId == null) continue;

                var existingCartItem = await _context.CartItems
                    .FirstOrDefaultAsync(ci => ci.UserId == user.Id && ci.ProductVariantId == comboItem.ProductVariantId);

                if (existingCartItem != null)
                {
                    existingCartItem.Quantity += (comboItem.Quantity * quantity);
                    _context.CartItems.Update(existingCartItem);
                }
                else
                {
                    var cartItem = new CartItem
                    {
                        UserId = user.Id,
                        ProductVariantId = comboItem.ProductVariantId.Value,
                        Quantity = comboItem.Quantity * quantity,
                        Price = (double)comboItem.Price,
                        DeliveryAddress = user.DeliveryAddress,
                        CreatedAt = DateTime.Now
                    };
                    _context.CartItems.Add(cartItem);
                }
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Thêm Combo vào giỏ hàng thành công" });
        }
        // POST: Confirm Received (Customer confirms they received the order)
        [HttpPost("confirm-received/{id}")]
        public async Task<IActionResult> ConfirmReceived(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Json(new { success = false, message = "Bạn cần đăng nhập" });

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == user.Id);

            if (order == null)
                return Json(new { success = false, message = "Không tìm thấy đơn hàng" });

            if (order.Status != "Shipping")
                return Json(new { success = false, message = "Chỉ có thể xác nhận đơn hàng đang giao" });

            order.Status = "Completed";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đơn hàng đã hoàn thành" });
        }

        [HttpPost("request-cancel/{id}")]
        public async Task<IActionResult> RequestCancel(int id, string reason)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == user.Id);

            if (order == null) return Json(new { success = false, message = "Đơn hàng không tồn tại" });

            if (order.Status != OrderStatus.Pending.ToString() && order.Status != OrderStatus.Confirmed.ToString())
            {
                return Json(new { success = false, message = "Không thể hủy đơn hàng ở trạng thái này" });
            }

            order.CancelReason = reason;
            order.Status = OrderStatus.CancellationRequested.ToString();
            order.CancellationRequested = true;
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Yêu cầu hủy đơn hàng đã được gửi. Vui lòng chờ admin duyệt." });
        }

        // POST: Mark as Received (Shipping -> Completed)
        [HttpPost("mark-received/{id}")]
        public async Task<IActionResult> MarkReceived(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == user.Id);

            if (order == null) return Json(new { success = false, message = "Đơn hàng không tồn tại" });

            if (order.Status != OrderStatus.Shipping.ToString())
            {
                return Json(new { success = false, message = "Đơn hàng không đang trong trạng thái giao hàng" });
            }

            order.Status = OrderStatus.Completed.ToString();
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Xác nhận nhận hàng thành công" });
        }

        // Helper: Tính lại tổng giá đơn hàng
        private async Task RecalculateOrderTotal(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order != null)
            {
                order.TotalPrice = (decimal)order.OrderItems.Sum(oi => (double)oi.Price * oi.Quantity);
            }
        }

        // POST: Update Quantity of Item in Cart
        [HttpPost("update-quantity/{itemId}/{quantity}")]
        public async Task<IActionResult> UpdateQuantity(int itemId, int quantity)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.CartItemId == itemId && ci.UserId == user.Id);

            if (cartItem == null) return Json(new { success = false, message = "Mục hàng không tồn tại" });

            if (quantity <= 0)
                return Json(new { success = false, message = "Số lượng không hợp lệ" });

            cartItem.Quantity = quantity;
            _context.CartItems.Update(cartItem);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Cập nhật thành công" });
        }

        // POST: Remove Item from Cart
        [HttpPost("remove-item/{itemId}")]
        public async Task<IActionResult> RemoveItem(int itemId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.CartItemId == itemId && ci.UserId == user.Id);

            if (cartItem == null) return Json(new { success = false, message = "Mục hàng không tồn tại" });

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Xóa thành công" });
        }

        // POST: Update Delivery Address for all cart items
        [HttpPost("update-delivery-address")]
        public async Task<IActionResult> UpdateDeliveryAddress([FromBody] DeliveryAddressUpdateModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            if (string.IsNullOrWhiteSpace(model?.DeliveryAddress))
                return Json(new { success = false, message = "Địa chỉ không được để trống" });

            // Update all cart items for this user (NOT the user's default address)
            var cartItems = await _context.CartItems
                .Where(ci => ci.UserId == user.Id)
                .ToListAsync();

            if (!cartItems.Any())
                return Json(new { success = false, message = "Giỏ hàng trống" });

            foreach (var item in cartItems)
            {
                item.DeliveryAddress = model.DeliveryAddress;
            }

            _context.CartItems.UpdateRange(cartItems);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Cập nhật địa chỉ thành công" });
        }

        // POST: Finalize Checkout (Confirm and Create Order)
        [HttpPost("finalize-checkout")]
        public async Task<IActionResult> FinalizeCheckout([FromBody] CheckoutModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });

            if (model == null)
                return Json(new { success = false, message = "Dữ liệu không hợp lệ" });

            // Get all cart items for user
            var cartItems = await _context.CartItems
                .Where(ci => ci.UserId == user.Id)
                .ToListAsync();

            if (!cartItems.Any())
                return Json(new { success = false, message = "Giỏ hàng trống" });

            // Use delivery address from model, or fallback to cart items
            string deliveryAddress = !string.IsNullOrWhiteSpace(model.DeliveryAddress) 
                ? model.DeliveryAddress 
                : cartItems.FirstOrDefault()?.DeliveryAddress;

            if (string.IsNullOrWhiteSpace(deliveryAddress))
                return Json(new { success = false, message = "Địa chỉ giao hàng không được để trống" });

            // Create new Order
            var order = new Order
            {
                UserId = user.Id,
                CustomerName = user.UserName ?? "Unknown",
                OrderDate = DateTime.Now,
                Status = OrderStatus.Pending.ToString(),
                DeliveryAddress = deliveryAddress,
                TotalPrice = 0
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // Convert CartItems to OrderItems
            var orderItems = new List<OrderItem>();
            foreach (var cartItem in cartItems)
            {
                orderItems.Add(new OrderItem
                {
                    OrderId = order.OrderId,
                    ProductVariantId = cartItem.ProductVariantId,
                    Quantity = cartItem.Quantity,
                    Price = cartItem.Price
                });
            }

            _context.OrderItems.AddRange(orderItems);
            
            // Calculate total price
            order.TotalPrice = (decimal)cartItems.Sum(ci => ci.Price * ci.Quantity);
            _context.Orders.Update(order);

            // Delete cart items after converting to order
            _context.CartItems.RemoveRange(cartItems);
            
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đơn hàng đã được tạo thành công", orderId = order.OrderId });
        }
    }
}
