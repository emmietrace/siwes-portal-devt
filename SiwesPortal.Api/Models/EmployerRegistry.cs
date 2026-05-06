using System.ComponentModel.DataAnnotations;
namespace SiwesPortal.Api.Models
{
    public class EmployerRegistry
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string CompanyName { get; set; } = string.Empty;

        [Required]
        public string CACRegistrationNumber { get; set; } = string.Empty;

        [Required]
        public string Sector {  get; set; } = string.Empty;

        [Required]
        public string Address {  get; set; } = string.Empty;

        [Required]
        public string State {  get; set; } = string.Empty;

        public int MaxStudentCapacity { get; set; } = 10;

        public bool IsVerified { get; set; } = true;

        public DateTime DateRegistered { get; set; } = DateTime.UtcNow;
    }
}
