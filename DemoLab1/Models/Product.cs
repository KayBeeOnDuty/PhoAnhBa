using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }
        
        [Required(ErrorMessage = "Tên sản phẩm không được để trống")]
        [StringLength(200, ErrorMessage = "Tên sản phẩm không vượt quá 200 ký tự")]
        public string ProductName { get; set; } = default!;
        
        [Range(0, double.MaxValue, ErrorMessage = "Giá phải lớn hơn hoặc bằng 0")]
        [DataType(DataType.Currency)]
        public decimal Price { get; set; }
        
        public string Stock { get; set; } = "0";
        public string? ImageUrl { get; set; }

        public string? Description { get; set; }
        
        // Foreign Key to Category
        public int? CategoryId { get; set; }
        public Category? Category { get; set; }
        
        // --- Quan hệ ---
        public ICollection<ProductOption> ProductOptions { get; set; } = new List<ProductOption>();
        public ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
        public ICollection<ComboItem> ComboItems { get; set; } = new List<ComboItem>();
    }
}
