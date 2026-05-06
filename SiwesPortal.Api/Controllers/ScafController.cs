using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiwesPortal.Api.Data;
using SiwesPortal.Api.Models;
using System.Security.Claims;

namespace SiwesPortal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ScafController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ScafController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Fetch Approved Employers for the Dropdown
        [HttpGet("employers")]
        [Authorize(Roles = "student,itf")]
        public async Task<IActionResult> GetVerifiedEmployers() 
        {
            var employers = await _context.Employers
                .Where(e => e.IsVerified)
                .Select(e => new { e.Id, e.CompanyName, e.State, e.Sector })
                .OrderBy(e => e.CompanyName)
                .ToListAsync();

            return Ok(employers);
        } 

        // 2. Submit te SCAF
        public class SubmitScafDto
        {
            public int EmployerId { get; set; }
            public string IndustrySupervisor {  get; set; } = string.Empty;
            public string SupervisorEmail {  get; set; } = string.Empty;
            public DateTime CommencementDate { get; set; }
        }

        [HttpPost("submit")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> SubmitScaf([FromBody] SubmitScafDto request)
        {
            var userEmail = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null || string.IsNullOrEmpty(user.MatricNumber)) 
            {
                return Unauthorized(new { message = "Invalid student record." });
            }

            // check if they've already submitted a SCAF
            var existingScaf = await _context.Scafs.FirstOrDefaultAsync(s => s.MatricNumber == user.MatricNumber);

            if (existingScaf != null) 
            {
                return BadRequest(new { message = "You have already submitted a SCAF. It is currently " + existingScaf.Status });
            }

            // Ensure the employer exists
            var employer = await _context.Employers.FindAsync(request.EmployerId);

            if (employer == null) 
            {
                return BadRequest(new { message = "Selected Employer does not exist in the National Registry" });
            }

            // Fetch duration from Master List
            var masterRecord = await _context.MasterList.FirstOrDefaultAsync(m => m.MatricNumber == user.MatricNumber);
            int duration = masterRecord?.DurationInMonths ?? 6;

            var scaf = new StudentScaf
            {
                MatricNumber = user.MatricNumber,
                FullName = user.FullName ?? "Unknown",
                EmployerId = request.EmployerId,
                IndustrySupervisorName = request.IndustrySupervisor,
                SupervisorEmail = request.SupervisorEmail,
                CommencementDate = request.CommencementDate,
                DurationInMonths = duration,
                Status = "Pending Employer Signature"
            };

            _context.Scafs.Add(scaf);
            await _context.SaveChangesAsync();

            return Ok(new { message = "SCAF successfully routed to the employer for digital signature." });
        }

        // Fetch the prefilled data from the Master List
        [HttpGet("prefill")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetPrefillData() 
        {
            var userEmail = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null || string.IsNullOrEmpty(user.MatricNumber)) return Unauthorized();

            var masterData = await _context.MasterList.FirstOrDefaultAsync(m => m.MatricNumber == user.MatricNumber);

            if(masterData == null) return NotFound();

            var existingScaf = await _context.Scafs.FirstOrDefaultAsync(s => s.MatricNumber == user.MatricNumber);

            return Ok(new
            {
                studentName = masterData.FullName,
                institution = masterData.InstitutionName,
                courseOfStudy = masterData.CourseOfStudy,
                duration = $"{masterData.DurationInMonths} Months",
                itfAreaOffice = "Lagos Island",
                currentStatus = existingScaf?.Status
            });
        }

        [HttpGet("employer/stats")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> GetEmployerStats()
        {
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.CompanyName == orgName);
            if (employer == null) return Unauthorized();

            // Calculate the live metrics
            var pendingCount = await _context.Scafs.CountAsync(s => s.EmployerId == employer.Id && s.Status == "Pending Employer Signature");
            var activeCount = await _context.Scafs.CountAsync(s => s.EmployerId == employer.Id && s.Status == "Signed & Approved");
            var totalCapacity = employer.MaxStudentCapacity;

            return Ok(new
            {
                PendingApprovals = pendingCount,
                ActiveStudents = activeCount,
                TotalCapacity = totalCapacity,
                AvailableSlots = totalCapacity - activeCount
            });
        }

        [HttpGet("employer/pending")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> GetPendingScafs()
        {
            // 1. Find out which company is logged in via their JWT token
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;

            // 2. Look up the company in the National Registry
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.CompanyName == orgName);

            if(employer == null)
            {
                return Unauthorized(new { message = "Employer Registry Profile not found." });
            }

            // 3. Fetch all the SCAF's that are routed to this company for their digital signature

            var pendingScafs = await _context.Scafs
                .Where(s => s.EmployerId == employer.Id && s.Status == "Pending Employer Signature")
                .OrderBy(s => s.DateSubmitted)
                .ToListAsync();

            return Ok(pendingScafs);
        }

        [HttpGet("employer/active")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> GetActiveStudents()
        {
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.CompanyName == orgName);
            if (employer == null) return Unauthorized();

            // Fetch students who have officially started their attachment
            var activeStudents = await _context.Scafs
                .Where(s => s.EmployerId == employer.Id && s.Status == "Signed & Approved")
                .OrderByDescending(s => s.CommencementDate) // Newest first
                .ToListAsync();

            return Ok(activeStudents);
        }

        [HttpPost("employer/sign/{scafId}")]
        [Authorize(Roles = "employer")]
        public async Task<IActionResult> SignScaf(int scafId)
        {
            var orgName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;

            var employer = await _context.Employers.FirstOrDefaultAsync(d => d.CompanyName == orgName);

            if (employer == null)
            {
                return Unauthorized();
            }

            var scaf = await _context.Scafs.FirstOrDefaultAsync(c => c.Id == scafId && c.EmployerId == employer.Id);

            if(scaf == null)
            {
                return NotFound(new { message = "SCAF record not found or access unauthorized" });
            }

            // Apply the digital signature 
            scaf.Status = "Signed & Approved";
            await _context.SaveChangesAsync();

            return Ok(new { message = $"SCAF for {scaf.FullName} has been digitally signed and officially approved." });
        }

    }
}
