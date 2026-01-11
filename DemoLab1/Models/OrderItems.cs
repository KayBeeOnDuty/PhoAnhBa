using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class OrderItem
    {
        public int OrderItemId { get; set; }

        [Required]
        public int OrderId { get; set; }
        public virtual Order? Order { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, double.MaxValue)]
        public double Price { get; set; }

        public int ProductVariantId { get; set; }
        public virtual ProductVariant? ProductVariant { get; set; }
    }
}
