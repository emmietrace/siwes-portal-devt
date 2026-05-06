using SiwesPortal.Api.Models;

namespace SiwesPortal.Api.Services
{
    /// <summary>
    /// Encapsulates the five-gate payment eligibility check mandated by ITF under Decree No. 47.
    /// Keeping this logic in a service (rather than a controller) means it can be called from
    /// both the student-facing status endpoint and the area officer batch generation endpoint
    /// without duplication.
    /// </summary>
    public interface IPaymentEligibilityService
    {
        /// <summary>
        /// Evaluates all five eligibility gates for a single student and returns
        /// a structured result describing which gates have cleared and which have not.
        /// </summary>
        /// <param name="matricNumber">The student's matric number</param>
        Task<EligibilityResult> CheckEligibilityAsync(string matricNumber);

        /// <summary>
        /// Returns all students who have cleared all five gates for a given area office.
        /// Used by the batch generation endpoint to populate the eligible beneficiaries table.
        /// </summary>
        /// <param name="areaOffice">
        /// The ITF Area Office name. Students are matched to an area office via their
        /// institution's registration with that area office (currently derived from
        /// the MasterList institution name — will be formally linked in a future migration).
        /// Pass null to return all eligible students nationally (HQ use only).
        /// </param>
        Task<IReadOnlyList<EligibleStudent>> GetAllEligibleAsync(string? areaOffice);
    }

    // ── Result types ──────────────────────────────────────────────────────────

    public class EligibilityResult
    {
        public string MatricNumber { get; init; } = string.Empty;

        // Gate 1: SCAF has been digitally signed by the employer
        public bool ScafApproved { get; init; }

        // Gate 2: All logbook weeks for the attachment duration have been
        //         approved by the industry supervisor
        public bool LogbookComplete { get; init; }

        // Gate 3: Form 8 has been fully signed by both employer and institution
        public bool Form8Received { get; init; }

        // Gate 4: Student has a valid NUBAN account number on record (10 digits)
        public bool NubanVerified { get; init; }

        // Gate 5: Student's institution has confirmed attachment completion
        //         (currently: institution uploaded a placement list that includes
        //          this student — will expand to a formal confirmation flag later)
        public bool InstitutionConfirmed { get; init; }

        /// <summary>True only when all five gates are cleared.</summary>
        public bool IsFullyEligible =>
            ScafApproved && LogbookComplete && Form8Received && NubanVerified && InstitutionConfirmed;

        /// <summary>
        /// Human-readable descriptions of each gate, keyed by the gate name.
        /// Used to drive the checklist UI on the student payment status page.
        /// </summary>
        public Dictionary<string, GateDetail> Gates => new()
        {
            ["scaf"] = new GateDetail("SCAF Filed & Received by ITF", ScafApproved, ScafApproved ? null : "Your SCAF has not been signed by your employer yet."),
            ["logbook"] = new GateDetail("Logbook Sign-offs — Full Period", LogbookComplete, LogbookComplete ? null : "One or more logbook weeks are still pending supervisor approval."),
            ["form8"] = new GateDetail("ITF Form 8 Submission", Form8Received, Form8Received ? null : "Your employer has not yet submitted your end-of-attachment Form 8."),
            ["bank"] = new GateDetail("NUBAN / NIBSS Verification", NubanVerified, NubanVerified ? null : "No valid 10-digit bank account number is on record for you."),
            ["institution"] = new GateDetail("Institution Completion Confirm", InstitutionConfirmed, InstitutionConfirmed ? null : "Your institution has not yet confirmed your placement on the placement list."),
        };
    }

    public record GateDetail(string Label, bool Cleared, string? BlockingReason);

    public class EligibleStudent
    {
        public string MatricNumber { get; init; } = string.Empty;
        public string FullName { get; init; } = string.Empty;
        public string InstitutionName { get; init; } = string.Empty;
        public string BankName { get; init; } = string.Empty;
        public string AccountNumber { get; init; } = string.Empty;

        // The standard per-student stipend amount in naira.
        // Currently fixed at ₦15,000 as per ITF 2026 cycle guidelines.
        // This will be driven by a configurable rate table in a future iteration.
        public decimal StipendAmount { get; init; } = 15_000m;
    }
}