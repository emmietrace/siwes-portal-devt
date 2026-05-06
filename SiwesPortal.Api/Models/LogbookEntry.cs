using System.ComponentModel.DataAnnotations;

namespace SiwesPortal.Api.Models
{
    public class LogbookEntry
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string MatricNumber { get; set; } = string.Empty;

        [Required]
        public int WeekNumber { get; set; }

        [Required]
        public DateTime WeekStartDate { get; set; }

        [Required]
        public DateTime WeekEndDate { get; set; }

        [Required]
        public string PrimarySkillCategory { get; set; } = string.Empty;

        [Required]
        public string TasksPerformed { get; set; } = string.Empty;

        [Required]
        public string LearningOutcomes { get; set; } = string.Empty;

        // Status tracking: "Draft", "Pending Supervisor Signature", "Approved", "Returned"
        public string Status { get; set; } = "Pending Supervisor Signature";

        // Space for the Industry Supervisor to leave feedback if they return it
        public string? SupervisorComments { get; set; }

        public DateTime DateSubmitted { get; set; } = DateTime.UtcNow;
    }
}