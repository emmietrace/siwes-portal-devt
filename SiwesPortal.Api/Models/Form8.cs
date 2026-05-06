using System.ComponentModel.DataAnnotations;

namespace SiwesPortal.Api.Models
{
    /// <summary>
    /// ITF Form 8: End-of-Attachment Industry-Based Assessment.
    /// Completed by the employer (industry supervisor), then countersigned by
    /// the student's institution. Both signatures are required before the form
    /// is considered fully received and the payment gate can clear.
    ///
    /// Status lifecycle:
    ///   "Pending Employer Submission"
    ///   → "Pending Institution Countersignature"
    ///   → "Fully Signed"
    /// </summary>
    public class Form8
    {
        [Key]
        public int Id { get; set; }

        // ── Identity ──────────────────────────────────────────────────────────
        [Required]
        public string MatricNumber { get; set; } = string.Empty;

        [Required]
        public string StudentFullName { get; set; } = string.Empty;

        // FK to StudentScaf so we know exactly which placement this form covers
        public int ScafId { get; set; }

        // Denormalised for read performance — avoids joins on every status check
        public int EmployerId { get; set; }
        public string EmployerName { get; set; } = string.Empty;
        public string InstitutionName { get; set; } = string.Empty;

        // ── Employer Assessment (Part A) ──────────────────────────────────────
        // Each criterion is scored 1–5 by the industry supervisor.
        // 1 = Unsatisfactory, 2 = Below Average, 3 = Average, 4 = Good, 5 = Excellent

        /// <summary>Technical knowledge & application of course-related skills</summary>
        [Range(1, 5)]
        public int ScoreTechnicalKnowledge { get; set; }

        /// <summary>Practical skills and hands-on task execution</summary>
        [Range(1, 5)]
        public int ScorePracticalSkills { get; set; }

        /// <summary>Punctuality, attendance, and professional conduct</summary>
        [Range(1, 5)]
        public int ScoreProfessionalism { get; set; }

        /// <summary>Ability to work with colleagues and take direction</summary>
        [Range(1, 5)]
        public int ScoreTeamwork { get; set; }

        /// <summary>Problem-solving, creativity, and self-initiative</summary>
        [Range(1, 5)]
        public int ScoreInitiative { get; set; }

        /// <summary>Written and verbal communication with staff and supervisors</summary>
        [Range(1, 5)]
        public int ScoreCommunication { get; set; }

        // Computed by the API on submission — stored for fast reporting queries
        public decimal OverallScore { get; set; }

        /// <summary>
        /// Grade band derived from OverallScore:
        ///   4.5–5.0  → "Distinction"
        ///   3.5–4.4  → "Credit"
        ///   2.5–3.4  → "Pass"
        ///   1.0–2.4  → "Fail"
        /// </summary>
        public string GradeBand { get; set; } = string.Empty;

        /// <summary>Free-text employer remarks on the student's overall performance</summary>
        public string EmployerRemarks { get; set; } = string.Empty;

        /// <summary>Name of the industry supervisor completing this form</summary>
        [Required]
        public string SupervisorName { get; set; } = string.Empty;

        /// <summary>Job title of the signing supervisor</summary>
        public string SupervisorDesignation { get; set; } = string.Empty;

        public DateTime? EmployerSignatureDate { get; set; }

        // ── Institution Countersignature (Part B) ─────────────────────────────
        /// <summary>Name of the institution academic supervisor who countersigns</summary>
        public string? InstitutionSupervisorName { get; set; }

        public string? InstitutionRemarks { get; set; }

        public DateTime? InstitutionSignatureDate { get; set; }

        // ── Status & Audit ────────────────────────────────────────────────────
        /// <summary>
        /// "Pending Employer Submission" | "Pending Institution Countersignature" | "Fully Signed"
        /// </summary>
        public string Status { get; set; } = "Pending Employer Submission";

        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
    }
}