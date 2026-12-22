using Microsoft.AspNetCore.Identity;
using MovieRental.Models;

namespace MovieRental.Data
{
    // II.3 : données initiales d'Identity, créées au démarrage si elles n'existent pas encore
    public static class IdentitySeeder
    {
        public const string AdminRole = "Admin";
        public const string CustomerRole = "Customer";

        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // 1. Les deux rôles
            foreach (string role in new[] { AdminRole, CustomerRole })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // 2. Le compte administrateur.
            // L'e-mail n'est pas secret : il est dans appsettings.json.
            // Le mot de passe est secret : il vient des User Secrets (en développement)
            // ou d'une variable d'environnement AdminAccount__Password (en production),
            // jamais du code ni d'un fichier versionné.
            string email = configuration["AdminAccount:Email"]
                ?? throw new InvalidOperationException("AdminAccount:Email manquant dans la configuration.");
            string password = configuration["AdminAccount:Password"]
                ?? throw new InvalidOperationException(
                    "AdminAccount:Password manquant : dotnet user-secrets set \"AdminAccount:Password\" \"...\"");

            ApplicationUser? admin = await userManager.FindByEmailAsync(email);
            if (admin == null)
            {
                admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
                IdentityResult result = await userManager.CreateAsync(admin, password);
                if (!result.Succeeded)
                    throw new InvalidOperationException("Création de l'admin impossible : "
                        + string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            if (!await userManager.IsInRoleAsync(admin, AdminRole))
                await userManager.AddToRoleAsync(admin, AdminRole);
        }
    }
}
