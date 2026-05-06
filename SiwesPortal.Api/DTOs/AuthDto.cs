namespace SiwesPortal.Api.DTOs
{
    public class RegisterDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string MatricNumber { get; set; } = string.Empty;
    }

    public class LoginDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class CreateStaffDto
    {
        public string Email { get; set; } = string.Empty;
        public string TemporaryPassword { get; set; } = string.Empty;

        // Valid values: "employer" | "institution" | "itf" | "itf_area"
        public string Role { get; set; } = string.Empty;

        public string OrganizationName { get; set; } = string.Empty;

        // Required when Role == "itf_area". Scopes the officer to their geographic zone.
        // Example: "Lagos Island", "Abuja Central", "Kano North", "Port Harcourt"
        public string? AreaOffice { get; set; }
    }
}