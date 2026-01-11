using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;

namespace DemoLab1.Data
{
    public class ApplicationUser : IdentityUser
    {
        public int? DomainUserId { get; set; }
        public string? DeliveryAddress { get; set; }
    }
}
