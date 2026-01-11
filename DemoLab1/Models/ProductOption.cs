using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class ProductOption
    {
        [Key]
        public int ProductOptionId { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [Required]
        public string Name { get; set; }

        public ICollection<ProductOptionValue> ProductOptionValues { get; set; } = new List<ProductOptionValue>();
    }
}
