using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class ProductVariant
    {
        [Key]
        public int ProductVariantId { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [Required]
        public string VariantName { get; set; }

        [Required]
        public string SKU { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        public int Stock { get; set; } = 0;

        public ICollection<ProductVariantOption> ProductVariantOptions { get; set; } = new List<ProductVariantOption>();
        public ICollection<ComboItem> ComboItems { get; set; } = new List<ComboItem>();
    }
}
