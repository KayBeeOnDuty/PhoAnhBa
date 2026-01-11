using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DemoLab1.Data;

namespace DemoLab1.Models
{
    public class CartItem
    {
        public int CartItemId { get; set; }

        [Required]
        public string UserId { get; set; } = default!;
        public ApplicationUser? User { get; set; }

        [Required]
        public int ProductVariantId { get; set; }
        public ProductVariant? ProductVariant { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required]
        public double Price { get; set; }

        public string? DeliveryAddress { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
