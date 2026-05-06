using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiwesPortal.Api.Data;
using SiwesPortal.Api.Models;
using System.Security.Claims;

namespace SiwesPortal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Only students can write to their logbook
    public class LogbookController : ControllerBase
    {
        private readonly AppDbContext _context;

        public LogbookController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Fetch the student's entire logbook history
        [HttpGet("history")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetMyLogbook()
        {
            var userEmail = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null || string.IsNullOrEmpty(user.MatricNumber)) return Unauthorized();

            var records = await _context.LogbookRecords
                .Where(l => l.MatricNumber == user.MatricNumber)
                .OrderByDescending(l => l.WeekNumber)
                .ToListAsync();

            return Ok(records);
        }

        public class SubmitLogbookDto
        {
            public int WeekNumber { get; set; }
            public DateTime WeekStartDate { get; set; }
            public DateTime WeekEndDate { get; set; }
            public string PrimarySkillCategory { get; set; } = string.Empty;
            public string TasksPerformed { get; set; } = string.Empty;
            public string LearningOutcomes { get; set; } = string.Empty;
        }

        // 2. Submit a new weekly entry
        [HttpPost("submit")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> SubmitWeeklyRecord([FromBody] SubmitLogbookDto request)
        {
            var userEmail = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null || string.IsNullOrEmpty(user.MatricNumber)) return Unauthorized();

            // Security Check: Make sure they actually have an approved SCAF first!
            var activeScaf = await _context.Scafs.FirstOrDefaultAsync(s => s.MatricNumber == user.MatricNumber && s.Status == "Signed & Approved");
            if (activeScaf == null)
            {
                return BadRequest(new { message = "You cannot submit logbook entries until your SCAF is digitally signed by your employer." });
            }

            // Check if they already submitted this exact week
            var existingWeek = await _context.LogbookRecords
                .FirstOrDefaultAsync(l => l.MatricNumber == user.MatricNumber && l.WeekNumber == request.WeekNumber);

            if (existingWeek != null)
            {
                return BadRequest(new { message = $"You have already submitted a record for Week {request.WeekNumber}." });
            }

            var entry = new LogbookEntry
            {
                MatricNumber = user.MatricNumber,
                WeekNumber = request.WeekNumber,
                WeekStartDate = request.WeekStartDate,
                WeekEndDate = request.WeekEndDate,
                PrimarySkillCategory = request.PrimarySkillCategory,
                TasksPerformed = request.TasksPerformed,
                LearningOutcomes = request.LearningOutcomes,
                Status = "Pending Supervisor Signature"
            };

            _context.LogbookRecords.Add(entry);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Week {request.WeekNumber} successfully routed to your Industry Supervisor." });
        }

        // ==========================================
        // EMPLOYER ENDPOINTS
        // ==========================================

        // CHANGE THIS ROUTE TO USE A QUERY PARAMETER INSTEAD OF A PATH PARAMETER
        [HttpGet("employer/student")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> GetStudentLogbookForReview([FromQuery] string matricNumber)
        {
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.CompanyName == orgName);
            if (employer == null) return Unauthorized();

            // The rest of your method remains exactly the same!
            var activeScaf = await _context.Scafs
                .FirstOrDefaultAsync(s => s.EmployerId == employer.Id && s.MatricNumber == matricNumber && s.Status == "Signed & Approved");

            if (activeScaf == null) return Forbid();

            var records = await _context.LogbookRecords
                .Where(l => l.MatricNumber == matricNumber)
                .OrderByDescending(l => l.WeekNumber)
                .ToListAsync();

            return Ok(records);
        }

        public class LogbookReviewDto
        {
            public bool IsApproved { get; set; }
            public string? Comments { get; set; }
        }

        // 2. Sign or Reject a specific weekly entry
        [HttpPost("employer/sign/{logId}")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> ReviewLogbookEntry(int logId, [FromBody] LogbookReviewDto request)
        {
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.CompanyName == orgName);
            if (employer == null) return Unauthorized();

            var logEntry = await _context.LogbookRecords.FindAsync(logId);
            if (logEntry == null) return NotFound();

            // Security Check: Verify the student belongs to this employer
            var scaf = await _context.Scafs
                .FirstOrDefaultAsync(s => s.MatricNumber == logEntry.MatricNumber && s.EmployerId == employer.Id);
            if (scaf == null) return Forbid();

            // Apply the review
            logEntry.Status = request.IsApproved ? "Signed & Approved" : "Returned for Correction";
            logEntry.SupervisorComments = request.Comments;

            await _context.SaveChangesAsync();

            string action = request.IsApproved ? "approved" : "returned";
            return Ok(new { message = $"Week {logEntry.WeekNumber} has been successfully {action}." });
        }
    }
}