using DemoLab1.Data;
using DemoLab1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoLab1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Orders
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: Admin/Orders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.ProductVariant)
                .ThenInclude(pv => pv.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return NotFound();

            return View(order);
        }

        // POST: Confirm Order (Pending -> Confirmed)
        [HttpPost("admin/order/confirm/{id}")]
        public async Task<IActionResult> ConfirmOrder(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return Json(new { success = false, message = "Đơn hàng không tồn tại" });

            if (order.Status != OrderStatus.Pending.ToString())
            {
                return Json(new { success = false, message = "Chỉ có thể duyệt đơn hàng ở trạng thái Pending" });
            }

            order.Status = OrderStatus.Confirmed.ToString();
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đơn hàng đã được duyệt" });
        }

        // POST: Reject Order (Pending -> Cancelled)
        [HttpPost("admin/order/reject/{id}")]
        public async Task<IActionResult> RejectOrder(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return Json(new { success = false, message = "Đơn hàng không tồn tại" });

            if (order.Status != OrderStatus.Pending.ToString())
            {
                return Json(new { success = false, message = "Chỉ có thể hủy đơn hàng ở trạng thái Pending" });
            }

            order.Status = OrderStatus.Cancelled.ToString();
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đơn hàng đã bị hủy" });
        }

        // POST: Mark as Shipping (Confirmed -> Shipping)
        [HttpPost("admin/order/shipping/{id}")]
        public async Task<IActionResult> MarkShipping(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return Json(new { success = false, message = "Đơn hàng không tồn tại" });

            if (order.Status != OrderStatus.Confirmed.ToString())
            {
                return Json(new { success = false, message = "Chỉ có thể gửi hàng với đơn ở trạng thái Confirmed" });
            }

            order.Status = OrderStatus.Shipping.ToString();
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đơn hàng đã được gửi" });
        }

        // POST: Approve Cancellation (any status with CancellationRequested -> Cancelled)
        [HttpPost("admin/order/approve-cancellation/{id}")]
        public async Task<IActionResult> ApproveCancellation(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return Json(new { success = false, message = "Đơn hàng không tồn tại" });

            if (!order.CancellationRequested)
            {
                return Json(new { success = false, message = "Đơn hàng này chưa có yêu cầu hủy" });
            }

            order.Status = OrderStatus.Cancelled.ToString();
            _context.Orders.Update(order);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Yêu cầu hủy đã được duyệt" });
        }
    }
}
