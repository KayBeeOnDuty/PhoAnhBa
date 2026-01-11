using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class Combo
    {
        [Key]
        public int ComboId { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; } = default!;

        public string? Description { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        public string? ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; }

        public ICollection<ComboItem> ComboItems { get; set; }
            = new List<ComboItem>();
    }
}
