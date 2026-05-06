using System.ComponentModel.DataAnnotations;

namespace SiwesPortal.Api.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        // FIX: Normalized to lowercase to match all [Authorize(Roles = "...")] checks throughout the app.
        // Valid values: "student" | "employer" | "institution" | "itf" | "itf_area"
        public string Role { get; set; } = "student";

        // Links a student user to the Master List record
        public string? MatricNumber { get; set; }

        public string? OrganizationName { get; set; }
        public string? FullName { get; set; }

        // ARCHITECTURAL ADDITION: Scopes ITF Area Office users to their geographic coverage zone.
        // Null for all non-ITF roles. Set by ITF HQ when provisioning an area officer account.
        // Example values: "Lagos Island", "Abuja Central", "Kano North"
        public string? AreaOffice { get; set; }

        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
    }
}