using DemoLab1.Data;
using DemoLab1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace DemoLab1.Data
{
    public static class IdentitySeeder
    {
        private static readonly string[] Roles = new[] { "Admin", "Staff", "User" };

        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var db = services.GetRequiredService<AppDbContext>();

            // Ensure roles
            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Seed default admin: username=admin, password=abc@123
            var adminUser = await userManager.FindByNameAsync("admin");
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = "admin",
                    Email = "admin@example.com",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(adminUser, "abc@123");
                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create default admin: {errors}");
                }
            }

            // Ensure admin is in Admin role only
            var roles = await userManager.GetRolesAsync(adminUser);
            if (!roles.Contains("Admin"))
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
            // Optional: remove other roles to keep a single role assignment for admin
            foreach (var r in roles.Where(r => r != "Admin"))
            {
                await userManager.RemoveFromRoleAsync(adminUser, r);
            }

            // Seed sample products and variants
            if (!db.Products.Any())
            {
                var product1 = new Product
                {
                    ProductName = "Cà Phê Đen Đá",
                    Description = "Cà phê đen đá thơm ngon",
                    Price = 25000m,
                    Stock = "100",
                    ImageUrl = "/images/coffee.jpg"
                };

                var product2 = new Product
                {
                    ProductName = "Trà Sữa Trân Châu",
                    Description = "Trà sữa trân châu ngon tuyệt",
                    Price = 35000m,
                    Stock = "100",
                    ImageUrl = "/images/tea.jpg"
                };

                db.Products.AddRange(product1, product2);
                await db.SaveChangesAsync();

                // Add variants for product1
                var variant1 = new ProductVariant
                {
                    ProductId = product1.ProductId,
                    VariantName = "Vừa",
                    SKU = "CAFF-DEN-DA-M",
                    Price = 25000m,
                    Stock = 50
                };

                var variant2 = new ProductVariant
                {
                    ProductId = product1.ProductId,
                    VariantName = "Lớn",
                    SKU = "CAFF-DEN-DA-L",
                    Price = 30000m,
                    Stock = 50
                };

                // Add variants for product2
                var variant3 = new ProductVariant
                {
                    ProductId = product2.ProductId,
                    VariantName = "Vừa",
                    SKU = "TRA-SUA-TC-M",
                    Price = 35000m,
                    Stock = 50
                };

                var variant4 = new ProductVariant
                {
                    ProductId = product2.ProductId,
                    VariantName = "Lớn",
                    SKU = "TRA-SUA-TC-L",
                    Price = 40000m,
                    Stock = 50
                };

                db.ProductVariants.AddRange(variant1, variant2, variant3, variant4);
                await db.SaveChangesAsync();
            }
        }
    }
}

