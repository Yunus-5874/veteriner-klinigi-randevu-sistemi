using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace VetClinicSystem.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedRolesAsync(
            IServiceProvider services,
            string? adminEmail,
            string? developmentAdminPassword = null)
        {
            using var scope = services.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            string[] roles =
            {
                "Admin",
                "Veterinarian",
                "Member"
            };

            foreach (var roleName in roles)
            {
                if (await roleManager.RoleExistsAsync(roleName))
                {
                    Console.WriteLine($"Rol zaten mevcut: {roleName}");
                    continue;
                }

                var result = await roleManager.CreateAsync(
                    new IdentityRole(roleName));

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        result.Errors.Select(error => error.Description));

                    throw new InvalidOperationException(
                        $"'{roleName}' rolü oluşturulamadı: {errors}");
                }

                Console.WriteLine($"Rol oluşturuldu: {roleName}");
            }

            if (string.IsNullOrWhiteSpace(adminEmail))
            {
                Console.WriteLine(
                    "SeedAdminEmail ayarlanmamış; yönetici hesabına rol atanmadı.");
                return;
            }

            var adminUser =
                await userManager.FindByEmailAsync(adminEmail.Trim());

            if (adminUser is null)
            {
                if (string.IsNullOrWhiteSpace(developmentAdminPassword))
                    throw new InvalidOperationException(
                        $"'{adminEmail}' e-posta adresiyle kayıtlı kullanıcı bulunamadı.");

                // Yalnızca geliştirme ortamında, kullanıcı sırlarıyla verilen ödev hesabı.
                adminUser = new IdentityUser
                {
                    UserName = adminEmail.Trim(),
                    Email = adminEmail.Trim(),
                    EmailConfirmed = true
                };
                adminUser.PasswordHash = userManager.PasswordHasher.HashPassword(adminUser, developmentAdminPassword);
                var created = await userManager.CreateAsync(adminUser);
                if (!created.Succeeded)
                    throw new InvalidOperationException("Geliştirme yönetici hesabı oluşturulamadı.");
            }

            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                var addToRoleResult =
                    await userManager.AddToRoleAsync(adminUser, "Admin");

                if (!addToRoleResult.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        addToRoleResult.Errors.Select(
                            error => error.Description));

                    throw new InvalidOperationException(
                        $"Kullanıcıya Admin rolü atanamadı: {errors}");
                }

                Console.WriteLine("Admin rolü kullanıcıya atandı.");
            }
            else
            {
                Console.WriteLine("Admin rolü kullanıcıda zaten mevcut.");
            }
        }

        public static async Task InvalidateAllUserSessionsAsync(
            IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            var users = userManager.Users.ToList();

            foreach (var user in users)
            {
                var result =
                    await userManager.UpdateSecurityStampAsync(user);

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        result.Errors.Select(
                            error => error.Description));

                    throw new InvalidOperationException(
                        $"'{user.Email}' kullanıcısının oturumu kapatılamadı: {errors}");
                }
            }

            Console.WriteLine(
                "Önceki kullanıcı oturumları geçersiz kılındı.");
        }
    }
}