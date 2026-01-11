using System.ComponentModel.DataAnnotations;

namespace DemoLab1.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }
        public string UserName { get; set; }
        [Required]
        [MaxLength(256)]
        public string Email { get; set; }
        [MaxLength(256)]
        public string Name { get; set; }
        public string? GoogleId { get; set; }
        public bool Status { get; set; }

    }
}
