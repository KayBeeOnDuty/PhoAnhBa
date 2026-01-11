using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class ComboItem
    {
        [Key]
        public int ComboItemId { get; set; }

        public int ComboId { get; set; }
        public Combo? Combo { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public int? ProductVariantId { get; set; }   // <-- chỉnh optional
        public ProductVariant? ProductVariant { get; set; }

        public int Quantity { get; set; }

        public decimal Price { get; set; }
    }
}
