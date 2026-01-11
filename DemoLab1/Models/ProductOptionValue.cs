using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class ProductOptionValue
    {
        [Key]
        public int ProductOptionValueId { get; set; }

        public int ProductOptionId { get; set; }
        public ProductOption? ProductOption { get; set; }

        [Required]
        public string Value { get; set; }

        public decimal Price { get; set; } = 0;

        public ICollection<ProductVariantOption> ProductVariantOptions { get; set; } = new List<ProductVariantOption>();
    }
}
