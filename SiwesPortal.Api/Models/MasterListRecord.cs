using System.ComponentModel.DataAnnotations;

namespace SiwesPortal.Api.Models
{
    public class MasterListRecord
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string InstitutionName { get; set; } = string.Empty;

        [Required]
        public string MatricNumber { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string CourseOfStudy { get; set; } = string.Empty;

        public string Level { get; set; } = string.Empty;

        public int DurationInMonths { get; set; }

        public DateTime UploadDate { get; set; } = DateTime.UtcNow;

    }
}
