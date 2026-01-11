using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class ProductVariantOption
    {
        [Key]
        public int ProductVariantOptionId { get; set; }

        public int ProductVariantId { get; set; }
        public ProductVariant? ProductVariant { get; set; }

        public int ProductOptionValueId { get; set; }
        public ProductOptionValue? ProductOptionValue { get; set; }

    }
}
