using SiwesPortal.Api.Models;

namespace SiwesPortal.Api.Data
{
    public static class DbSeeder
    {
        public static void SeedAdmin(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            try
            {
                // ── ITF HQ Super Admin ─────────────────────────────────────────
                // Role "itf" — full national visibility, no area restriction
                if (!context.Users.Any(u => u.Role == "itf"))
                {
                    context.Users.Add(new User
                    {
                        Email = "hq@itf.gov.ng",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Commiserate1!!!"),
                        Role = "itf",      // FIX: lowercase, consistent with all Authorize checks
                        FullName = "ITF Headquarters",
                        OrganizationName = "Industrial Training Fund HQ",
                        AreaOffice = null  // HQ has no area restriction
                    });

                    context.SaveChanges();
                    Console.WriteLine("--------------------------------------------");
                    Console.WriteLine("SUCCESS: ITF HQ Super Admin Account Provisioned");
                    Console.WriteLine("EMAIL: hq@itf.gov.ng");
                    Console.WriteLine("--------------------------------------------");
                }

                // ── ITF Area Office Seed Account ────────────────────────────────
                // ARCHITECTURAL: Seeds one example area officer to validate the
                // itf_area role + AreaOffice scoping end-to-end during development.
                // Remove or change this before going to production.
                if (!context.Users.Any(u => u.Role == "itf_area"))
                {
                    context.Users.Add(new User
                    {
                        Email = "lagos.island@itf.gov.ng",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("AreaOfficer1!!!"),
                        Role = "itf_area",
                        FullName = "Lagos Island Area Officer",
                        OrganizationName = "Industrial Training Fund",
                        AreaOffice = "Lagos Island"
                    });

                    context.SaveChanges();
                    Console.WriteLine("-----------------------------------------------");
                    Console.WriteLine("SUCCESS: ITF Area Officer Account Provisioned");
                    Console.WriteLine("EMAIL: lagos.island@itf.gov.ng");
                    Console.WriteLine("AREA:  Lagos Island");
                    Console.WriteLine("-----------------------------------------------");
                }

                // ── Employer Registry ──────────────────────────────────────────
                if (!context.Employers.Any())
                {
                    context.Employers.AddRange(
                        new EmployerRegistry
                        {
                            CompanyName = "Chevron Nigeria Plc",
                            CACRegistrationNumber = "RC123456",
                            Sector = "Oil & Gas",
                            Address = "2 Chevron Drive, Lekki Peninsula",
                            State = "Lagos",
                            MaxStudentCapacity = 50,
                            IsVerified = true
                        },
                        new EmployerRegistry
                        {
                            CompanyName = "Dangote Refinery",
                            CACRegistrationNumber = "RC789012",
                            Sector = "Manufacturing and Engineering",
                            Address = "Ibeju-Lekki Free Trade Zone",
                            State = "Lagos",
                            MaxStudentCapacity = 150,
                            IsVerified = true
                        },
                        new EmployerRegistry
                        {
                            CompanyName = "Paystack",
                            CACRegistrationNumber = "RC345678",
                            Sector = "Information Technology",
                            Address = "3A Ladoke Akintola, Ikeja GRA",
                            State = "Lagos",
                            MaxStudentCapacity = 20,
                            IsVerified = true
                        }
                    );

                    context.SaveChanges();
                    Console.WriteLine("-------------------------------------------");
                    Console.WriteLine("Success: National Employer Registry Seeded.");
                    Console.WriteLine("-------------------------------------------");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DbSeeder] Error: {ex.Message}");
            }
        }
    }
}