using System.ComponentModel.DataAnnotations;
namespace SiwesPortal.Api.Models
{
    public class StudentScaf
    {
        [Key] 
        public int Id { get; set; }

        [Required]
        public string MatricNumber { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;

        // FK linking to the Employer Registry
        public int EmployerId { get; set; }

        [Required]
        public string IndustrySupervisorName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string SupervisorEmail { get; set; } = string.Empty;

        [Required]
        public DateTime CommencementDate { get; set; }

        public int DurationInMonths { get; set; }

        // Tracks the multi-party approval states
        public string Status { get; set; } = "Pending Employer Signature";

        public DateTime DateSubmitted {  get; set; } = DateTime.UtcNow;
    }
}
