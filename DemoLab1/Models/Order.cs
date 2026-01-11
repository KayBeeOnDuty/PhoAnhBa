using DemoLab1.Data;
using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class Order
    {
        public int OrderId { get; set; }

        [Required]
        public DateTime OrderDate { get; set; }

        [Required]
        public string CustomerName { get; set; } = default!;

        [Range(0, double.MaxValue)]
        public decimal TotalPrice { get; set; }

        [Required]
        public string Status { get; set; } = OrderStatus.Pending.ToString();

        [Required]
        public string UserId { get; set; } = default!;
        public ApplicationUser? User { get; set; }

        public string? CancelReason { get; set; }

        public bool CancellationRequested { get; set; } = false;

        public string? DeliveryAddress { get; set; }

        public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }

    public enum OrderStatus
    {
        Pending = 0,      // Chờ duyệt
        Confirmed = 1,    // Đã duyệt
        Shipping = 2,     // Đang giao
        Completed = 3,    // Hoàn thành
        Cancelled = 4,    // Đã hủy
        CancellationRequested = 5  // Yêu cầu hủy
    }
        
}
