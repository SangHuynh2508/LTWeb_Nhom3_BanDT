using Microsoft.AspNetCore.Identity;
using ltweb_nhom3.DataAccess;
using ltweb_nhom3.Models;
using ltweb_nhom3.Data;
using Microsoft.EntityFrameworkCore;

namespace ltweb_nhom3.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(ApplicationDbContext context, RoleManager<IdentityRole> roleManager, UserManager<ApplicationUser> userManager)
        {
            // 1. Seed Roles
            string[] roleNames = { "Admin", "User", "Customer", "Support" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // 2. Seed Admin User
            string adminEmail = "admin@phoneshop.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    PhoneNumber = "0123456789"
                };
                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Seed Guest User
            string guestEmail = "guest@phoneshop.com";
            var guestUser = await userManager.FindByEmailAsync(guestEmail);
            if (guestUser == null)
            {
                guestUser = new ApplicationUser
                {
                    Id = "guest-user-id",
                    UserName = guestEmail,
                    Email = guestEmail,
                    EmailConfirmed = true,
                    PhoneNumber = "0000000000"
                };
                var result = await userManager.CreateAsync(guestUser, "Guest@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(guestUser, "User");
                }
            }

            // Seed Support User
            string supportEmail = "support@phoneshop.com";
            var supportUser = await userManager.FindByEmailAsync(supportEmail);
            if (supportUser == null)
            {
                supportUser = new ApplicationUser
                {
                    UserName = supportEmail,
                    Email = supportEmail,
                    EmailConfirmed = true,
                    PhoneNumber = "0987654321"
                };
                var result = await userManager.CreateAsync(supportUser, "Support@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(supportUser, "Support");
                }
            }

            // 3. Seed Categories (iPhone, Android, Điện thoại phổ thông, Phụ kiện, SIM)
            var targetCategoryNames = new List<string> { "iPhone", "Android", "Điện thoại phổ thông", "Phụ kiện", "SIM" };
            
            var existingCategories = await context.Categories.ToListAsync();
            var existingNames = existingCategories.Select(c => c.Name).ToList();

            // Thêm các danh mục còn thiếu
            foreach (var name in targetCategoryNames)
            {
                if (!existingNames.Contains(name))
                {
                    var newCat = new Category { Name = name };
                    await context.Categories.AddAsync(newCat);
                    existingCategories.Add(newCat);
                }
            }
            await context.SaveChangesAsync();

            // Xóa các danh mục cũ không liên quan (nếu không vướng khóa ngoại)
            var obsoleteCategories = existingCategories.Where(c => !targetCategoryNames.Contains(c.Name)).ToList();
            if (obsoleteCategories.Any())
            {
                try
                {
                    context.Categories.RemoveRange(obsoleteCategories);
                    await context.SaveChangesAsync();
                }
                catch
                {
                    // Bỏ qua lỗi khóa ngoại
                }
            }

            // Tải lại để đảm bảo đồng bộ danh sách cuối cùng
            existingCategories = await context.Categories.ToListAsync();

            // 4. Seed Products
            var iphoneCat = existingCategories.FirstOrDefault(c => c.Name == "iPhone");
            var androidCat = existingCategories.FirstOrDefault(c => c.Name == "Android");
            var featureCat = existingCategories.FirstOrDefault(c => c.Name == "Điện thoại phổ thông");
            var accessoryCat = existingCategories.FirstOrDefault(c => c.Name == "Phụ kiện");
            var simCat = existingCategories.FirstOrDefault(c => c.Name == "SIM");

            if (iphoneCat != null && androidCat != null && featureCat != null && accessoryCat != null && simCat != null)
            {
                var productsToSeed = new List<Product>
                {
                    new Product
                    {
                        Name = "iPhone 15 Pro Max 256GB",
                        Price = 29990000,
                        Description = "Màn hình Dynamic Island siêu nét, chip A17 Pro mạnh mẽ nhất từ trước đến nay, khung viền titan siêu nhẹ và camera zoom quang học 5x cực đỉnh.",
                        ImageUrl = "https://images.unsplash.com/photo-1695048133142-1a20484d2569?auto=format&fit=crop&q=80&w=600",
                        CategoryId = iphoneCat.Id,
                        Brand = "Apple",
                        OperatingSystem = "iOS",
                        RAM = "8GB",
                        Storage = "256GB"
                    },
                    new Product
                    {
                        Name = "iPhone 14 Pro 128GB",
                        Price = 22490000,
                        Description = "Màn hình Always-On Display thông minh, camera 48MP sắc nét và Dynamic Island mang lại trải nghiệm hoàn toàn mới lạ.",
                        ImageUrl = "https://images.unsplash.com/photo-1678685888221-cda773a3dcdb?auto=format&fit=crop&q=80&w=600",
                        CategoryId = iphoneCat.Id,
                        Brand = "Apple",
                        OperatingSystem = "iOS",
                        RAM = "6GB",
                        Storage = "128GB"
                    },
                    new Product
                    {
                        Name = "Samsung Galaxy S24 Ultra 256GB",
                        Price = 28990000,
                        Description = "Trải nghiệm quyền năng AI đỉnh cao với Galaxy AI. Thiết kế khung viền Titan sang trọng, camera mắt thần bóng đêm 200MP và bút S Pen tiện ích.",
                        ImageUrl = "https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?auto=format&fit=crop&q=80&w=600",
                        CategoryId = androidCat.Id,
                        Brand = "Samsung",
                        OperatingSystem = "Android",
                        RAM = "12GB",
                        Storage = "256GB"
                    },
                    new Product
                    {
                        Name = "Xiaomi Redmi Note 13 Pro 8GB/128GB",
                        Price = 5990000,
                        Description = "Camera siêu phân giải 200MP chống rung OIS, màn hình AMOLED 120Hz mượt mà cùng sạc nhanh Turbo 67W đột phá.",
                        ImageUrl = "https://images.unsplash.com/photo-1598327105666-5b89351aff97?auto=format&fit=crop&q=80&w=600",
                        CategoryId = androidCat.Id,
                        Brand = "Xiaomi",
                        OperatingSystem = "Android",
                        RAM = "8GB",
                        Storage = "128GB"
                    },
                    new Product
                    {
                        Name = "Nokia 105 4G Pro",
                        Price = 820000,
                        Description = "Thiết kế bền bỉ huyền thoại từ Nokia, hỗ trợ kết nối 4G tốc độ cao, đài FM không cần tai nghe và pin siêu trâu sử dụng nhiều ngày.",
                        ImageUrl = "https://images.unsplash.com/photo-1523206489230-c012c64b2b48?auto=format&fit=crop&q=80&w=600",
                        CategoryId = featureCat.Id,
                        Brand = "Nokia",
                        OperatingSystem = "Series 30+",
                        RAM = "48MB",
                        Storage = "128MB"
                    },
                    new Product
                    {
                        Name = "Sạc dự phòng Anker 10000mAh",
                        Price = 450000,
                        Description = "Sạc nhanh thông minh PowerIQ từ Anker, thiết kế nhỏ gọn tiện lợi mang theo bên mình, bảo vệ an toàn cho thiết bị của bạn.",
                        ImageUrl = "https://images.unsplash.com/photo-1625895197185-efcec01cffe0?auto=format&fit=crop&q=80&w=600",
                        CategoryId = accessoryCat.Id,
                        Brand = "Anker",
                        OperatingSystem = "N/A",
                        RAM = "N/A",
                        Storage = "N/A"
                    },
                    new Product
                    {
                        Name = "SIM 4G Mobifone Siêu Data",
                        Price = 150000,
                        Description = "SIM 4G Mobifone nhận 6GB/ngày tốc độ cao, miễn phí cước cuộc gọi nội mạng dưới 10 phút, chu kỳ sử dụng 30 ngày.",
                        ImageUrl = "https://images.unsplash.com/photo-1562408590-e32931084e23?auto=format&fit=crop&q=80&w=600",
                        CategoryId = simCat.Id,
                        Brand = "Mobifone",
                        OperatingSystem = "N/A",
                        RAM = "N/A",
                        Storage = "N/A"
                    }
                };

                foreach (var prod in productsToSeed)
                {
                    var existingProd = await context.Products.FirstOrDefaultAsync(p => p.Name == prod.Name);
                    if (existingProd == null)
                    {
                        await context.Products.AddAsync(prod);
                    }
                    else
                    {
                        // Cập nhật thông tin hình ảnh và cấu hình mới nhất
                        existingProd.ImageUrl = prod.ImageUrl;
                        existingProd.Price = prod.Price;
                        existingProd.Description = prod.Description;
                        existingProd.Brand = prod.Brand;
                        existingProd.OperatingSystem = prod.OperatingSystem;
                        existingProd.RAM = prod.RAM;
                        existingProd.Storage = prod.Storage;
                        existingProd.CategoryId = prod.CategoryId;
                    }
                }
                await context.SaveChangesAsync();
            }
        }
    }
}
