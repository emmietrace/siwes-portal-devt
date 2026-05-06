using System.ComponentModel.DataAnnotations;

namespace SiwesPortal.Api.Models
{
    /// <summary>
    /// A PaymentBatch represents a single NIBSS disbursement run created by an ITF Area Officer.
    /// It groups eligible students into one signed batch file that is submitted to NIBSS for
    /// direct bank transfer. Batches must be approved by ITF HQ before they are considered
    /// disbursed.
    ///
    /// Status lifecycle:
    ///   "Draft"  →  "Submitted for HQ Approval"  →  "Approved & Disbursed"  |  "Rejected"
    /// </summary>
    public class PaymentBatch
    {
        [Key]
        public int Id { get; set; }

        // ── Batch Identity ─────────────────────────────────────────────────────
        /// <summary>Human-readable reference, e.g. "BATCH-2026-LGI-001"</summary>
        [Required]
        public string BatchReference { get; set; } = string.Empty;

        /// <summary>The ITF Area Office that generated this batch</summary>
        [Required]
        public string AreaOffice { get; set; } = string.Empty;

        public string AcademicYear { get; set; } = DateTime.UtcNow.Year.ToString();

        // ── Financials ─────────────────────────────────────────────────────────
        public int TotalBeneficiaries { get; set; }

        /// <summary>Total naira value of all line items in this batch</summary>
        public decimal TotalAmount { get; set; }

        // ── Audit & Approval ──────────────────────────────────────────────────
        /// <summary>Email of the Area Officer who created the batch</summary>
        public string CreatedByEmail { get; set; } = string.Empty;

        public DateTime DateCreated { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// "Draft" | "Submitted for HQ Approval" | "Approved & Disbursed" | "Rejected"
        /// </summary>
        public string Status { get; set; } = "Draft";

        /// <summary>Email of the ITF HQ officer who approved or rejected</summary>
        public string? ApprovedByEmail { get; set; }

        public DateTime? DateApproved { get; set; }

        public string? RejectionReason { get; set; }

        // ── Line Items ─────────────────────────────────────────────────────────
        public ICollection<PaymentBatchItem> Items { get; set; } = new List<PaymentBatchItem>();
    }

    /// <summary>
    /// One student beneficiary within a PaymentBatch.
    /// Snapshotting bank details here is intentional — it preserves the state of the
    /// payment at the time the batch was generated, independent of future data changes.
    /// </summary>
    public class PaymentBatchItem
    {
        [Key]
        public int Id { get; set; }

        public int PaymentBatchId { get; set; }
        public PaymentBatch Batch { get; set; } = null!;

        [Required]
        public string MatricNumber { get; set; } = string.Empty;

        [Required]
        public string StudentFullName { get; set; } = string.Empty;

        public string InstitutionName { get; set; } = string.Empty;

        // Snapshotted from Student record at batch creation time
        public string BankName { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        /// <summary>True if the officer manually excluded this student from the batch</summary>
        public bool IsExcluded { get; set; } = false;

        /// <summary>Optional reason recorded when a student is manually excluded</summary>
        public string? ExclusionReason { get; set; }
    }
}