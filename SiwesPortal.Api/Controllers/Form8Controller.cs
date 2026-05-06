using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiwesPortal.Api.Data;
using SiwesPortal.Api.Models;
using System.Security.Claims;
using System.Linq;

namespace SiwesPortal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class Form8Controller : ControllerBase
    {
        private readonly AppDbContext _context;

        public Form8Controller(AppDbContext context)
        {
            _context = context;
        }

        // ── DTOs ──────────────────────────────────────────────────────────────

        public class SubmitForm8Dto
        {
            // The SCAF this assessment covers
            public int ScafId { get; set; }

            // Assessment scores (1–5 each)
            public int ScoreTechnicalKnowledge { get; set; }
            public int ScorePracticalSkills { get; set; }
            public int ScoreProfessionalism { get; set; }
            public int ScoreTeamwork { get; set; }
            public int ScoreInitiative { get; set; }
            public int ScoreCommunication { get; set; }

            public string EmployerRemarks { get; set; } = string.Empty;
            public string SupervisorName { get; set; } = string.Empty;
            public string SupervisorDesignation { get; set; } = string.Empty;
        }

        public class InstitutionCountersignDto
        {
            public string InstitutionSupervisorName { get; set; } = string.Empty;
            public string InstitutionRemarks { get; set; } = string.Empty;
        }

        // ── EMPLOYER: Submit Form 8 ───────────────────────────────────────────

        /// <summary>
        /// POST /api/form8/submit
        /// The industry supervisor completes and submits the end-of-attachment assessment.
        /// This transitions the form to "Pending Institution Countersignature".
        /// </summary>
        [HttpPost("submit")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> SubmitForm8([FromBody] SubmitForm8Dto request)
        {
            // Validate score range server-side (don't trust client validation alone)
            var scores = new[] {
                request.ScoreTechnicalKnowledge, request.ScorePracticalSkills,
                request.ScoreProfessionalism,    request.ScoreTeamwork,
                request.ScoreInitiative,         request.ScoreCommunication
            };
            if (scores.Any(s => s < 1 || s > 5))
                return BadRequest(new { message = "All assessment scores must be between 1 and 5." });

            if (string.IsNullOrWhiteSpace(request.SupervisorName))
                return BadRequest(new { message = "Supervisor name is required." });

            // Verify the calling employer owns this SCAF
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            var employer = await _context.Employers
                .FirstOrDefaultAsync(e => e.CompanyName == orgName);
            if (employer == null) return Unauthorized();

            var scaf = await _context.Scafs
                .FirstOrDefaultAsync(s => s.Id == request.ScafId
                                       && s.EmployerId == employer.Id
                                       && s.Status == "Signed & Approved");
            if (scaf == null)
                return NotFound(new { message = "SCAF not found, not approved, or not associated with your organisation." });

            // Prevent duplicate Form 8 submissions for the same SCAF
            bool alreadyExists = await _context.Form8Records
                .AnyAsync(f => f.ScafId == request.ScafId);
            if (alreadyExists)
                return BadRequest(new { message = "A Form 8 has already been submitted for this SCAF." });

            // Fetch institution name from Master List to denormalise onto the form
            var masterRecord = await _context.MasterList
                .FirstOrDefaultAsync(m => m.MatricNumber == scaf.MatricNumber);

            // Calculate overall score and grade band
            decimal overallScore = (decimal)scores.Average();
            string gradeBand = overallScore switch
            {
                >= 4.5m => "Distinction",
                >= 3.5m => "Credit",
                >= 2.5m => "Pass",
                _ => "Fail"
            };

            var form8 = new Form8
            {
                MatricNumber = scaf.MatricNumber,
                StudentFullName = scaf.FullName,
                ScafId = scaf.Id,
                EmployerId = employer.Id,
                EmployerName = employer.CompanyName,
                InstitutionName = masterRecord?.InstitutionName ?? "Unknown Institution",

                ScoreTechnicalKnowledge = request.ScoreTechnicalKnowledge,
                ScorePracticalSkills = request.ScorePracticalSkills,
                ScoreProfessionalism = request.ScoreProfessionalism,
                ScoreTeamwork = request.ScoreTeamwork,
                ScoreInitiative = request.ScoreInitiative,
                ScoreCommunication = request.ScoreCommunication,

                OverallScore = overallScore,
                GradeBand = gradeBand,
                EmployerRemarks = request.EmployerRemarks,
                SupervisorName = request.SupervisorName,
                SupervisorDesignation = request.SupervisorDesignation,
                EmployerSignatureDate = DateTime.UtcNow,

                Status = "Pending Institution Countersignature"
            };

            _context.Form8Records.Add(form8);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Form 8 for {scaf.FullName} submitted successfully. Overall Score: {overallScore:F1} ({gradeBand}). Routed to institution for countersignature.",
                form8Id = form8.Id,
                overallScore = form8.OverallScore,
                gradeBand = form8.GradeBand
            });
        }

        // ── EMPLOYER: View pending Form 8s for their active students ─────────

        /// <summary>
        /// GET /api/form8/employer/pending
        /// Returns the employer's active students who do not yet have a Form 8,
        /// so the supervisor knows who still needs to be assessed.
        /// </summary>
        [HttpGet("employer/pending")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> GetStudentsPendingForm8()
        {
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            var employer = await _context.Employers
                .FirstOrDefaultAsync(e => e.CompanyName == orgName);
            if (employer == null) return Unauthorized();

            // Find active students for this employer who have no Form 8 yet
            var submittedMatrics = await _context.Form8Records
                .Where(f => f.EmployerId == employer.Id)
                .Select(f => f.MatricNumber)
                .ToHashSetAsync();

            var pendingStudents = await _context.Scafs
                .Where(s => s.EmployerId == employer.Id
                         && s.Status == "Signed & Approved"
                         && !submittedMatrics.Contains(s.MatricNumber))
                .Select(s => new
                {
                    s.Id,
                    s.MatricNumber,
                    s.FullName,
                    s.CommencementDate,
                    s.DurationInMonths
                })
                .OrderBy(s => s.FullName)
                .ToListAsync();

            return Ok(pendingStudents);
        }

        // ── INSTITUTION: View forms awaiting countersignature ─────────────────

        /// <summary>
        /// GET /api/form8/institution/pending
        /// Returns Form 8s submitted by employers for students from this institution
        /// that are awaiting the institution's countersignature.
        /// </summary>
        [HttpGet("institution/pending")]
        [Authorize(Roles = "institution")]
        public async Task<IActionResult> GetPendingCountersignatures()
        {
            var institutionName = User.Claims
                .FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            if (string.IsNullOrEmpty(institutionName)) return Unauthorized();

            var pending = await _context.Form8Records
                .Where(f => f.InstitutionName == institutionName
                         && f.Status == "Pending Institution Countersignature")
                .OrderBy(f => f.DateCreated)
                .Select(f => new
                {
                    f.Id,
                    f.MatricNumber,
                    f.StudentFullName,
                    f.EmployerName,
                    f.OverallScore,
                    f.GradeBand,
                    f.SupervisorName,
                    f.EmployerSignatureDate,
                    f.Status
                })
                .ToListAsync();

            return Ok(pending);
        }

        // ── INSTITUTION: Countersign a Form 8 ────────────────────────────────

        /// <summary>
        /// POST /api/form8/institution/countersign/{form8Id}
        /// The institution academic supervisor countersigns the Form 8.
        /// This is the final step — it transitions the form to "Fully Signed"
        /// and clears the Form 8 payment gate for this student.
        /// </summary>
        [HttpPost("institution/countersign/{form8Id:int}")]
        [Authorize(Roles = "institution")]
        public async Task<IActionResult> Countersign(int form8Id, [FromBody] InstitutionCountersignDto request)
        {
            if (string.IsNullOrWhiteSpace(request.InstitutionSupervisorName))
                return BadRequest(new { message = "Institution supervisor name is required." });

            var institutionName = User.Claims
                .FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            if (string.IsNullOrEmpty(institutionName)) return Unauthorized();

            var form8 = await _context.Form8Records.FindAsync(form8Id);
            if (form8 == null) return NotFound(new { message = "Form 8 record not found." });

            // Security: institution can only countersign forms belonging to their own students
            if (form8.InstitutionName != institutionName)
                return Forbid();

            if (form8.Status != "Pending Institution Countersignature")
                return BadRequest(new { message = $"This Form 8 cannot be countersigned in its current state: '{form8.Status}'." });

            form8.InstitutionSupervisorName = request.InstitutionSupervisorName;
            form8.InstitutionRemarks = request.InstitutionRemarks;
            form8.InstitutionSignatureDate = DateTime.UtcNow;
            form8.Status = "Fully Signed";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Form 8 for {form8.StudentFullName} has been countersigned. " +
                          $"The Form 8 payment gate is now cleared for this student.",
                form8Id = form8.Id,
                gradeBand = form8.GradeBand,
                overallScore = form8.OverallScore
            });
        }

        // ── STUDENT: View own Form 8 ──────────────────────────────────────────

        /// <summary>
        /// GET /api/form8/my-form8
        /// Allows the student to see their own Form 8 assessment results.
        /// </summary>
        [HttpGet("my-form8")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetMyForm8()
        {
            var userEmail = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == userEmail);
            if (user == null || string.IsNullOrEmpty(user.MatricNumber)) return Unauthorized();

            var form8 = await _context.Form8Records
                .FirstOrDefaultAsync(f => f.MatricNumber == user.MatricNumber);

            if (form8 == null)
                return NotFound(new { message = "No Form 8 has been submitted for you yet. Please follow up with your industry supervisor." });

            return Ok(new
            {
                form8.Id,
                form8.Status,
                form8.EmployerName,
                form8.SupervisorName,
                form8.OverallScore,
                form8.GradeBand,
                form8.EmployerRemarks,
                form8.EmployerSignatureDate,
                InstitutionCountersigned = form8.Status == "Fully Signed",
                form8.InstitutionSupervisorName,
                form8.InstitutionSignatureDate,

                // Breakdown for the student to see individual scores
                Scores = new
                {
                    TechnicalKnowledge = form8.ScoreTechnicalKnowledge,
                    PracticalSkills = form8.ScorePracticalSkills,
                    Professionalism = form8.ScoreProfessionalism,
                    Teamwork = form8.ScoreTeamwork,
                    Initiative = form8.ScoreInitiative,
                    Communication = form8.ScoreCommunication,
                }
            });
        }

        // ── ITF / AREA OFFICER: Read any Form 8 ──────────────────────────────

        /// <summary>
        /// GET /api/form8/{matricNumber}
        /// Allows ITF officers to look up any student's Form 8 for audit purposes.
        /// </summary>
        [HttpGet("{matricNumber}")]
        [Authorize(Roles = "itf,itf_area")]
        public async Task<IActionResult> GetForm8ByMatric(string matricNumber)
        {
            var form8 = await _context.Form8Records
                .FirstOrDefaultAsync(f => f.MatricNumber == matricNumber);

            if (form8 == null)
                return NotFound(new { message = $"No Form 8 on record for matric number: {matricNumber}" });

            return Ok(form8);
        }
    }
}