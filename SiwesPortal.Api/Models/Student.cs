using System.ComponentModel.DataAnnotations;

namespace SiwesPortal.Api.Models
{
    public class Student
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string MatricNumber { get; set; } = string.Empty;

        [Required]
        public string NIN { get; set; } = string.Empty;

        public string BankName { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public string CourseOfStudy { get; set; } = string.Empty;

        public DateTime DateRegistered { get; set; } = DateTime.UtcNow;
       
    }
}
