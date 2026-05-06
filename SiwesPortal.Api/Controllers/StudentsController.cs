using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiwesPortal.Api.Data;
using SiwesPortal.Api.DTOs;
using SiwesPortal.Api.Models;
using System.Security.Claims;

namespace SiwesPortal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StudentsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StudentsController(AppDbContext context)
        {
            _context = context;
        }

        // FIX 1: Added [Authorize(Roles = "student")] — this endpoint was previously
        // completely public. Any anonymous caller could POST arbitrary NIN + bank data.
        //
        // FIX 2: The matric number is now read from the authenticated user's JWT claims
        // rather than trusting the value sent in the request body. This prevents a student
        // from onboarding under someone else's matric number.
        [HttpPost("Onboard")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> Onboard([FromBody] StudentOnboardDto data)
        {
            // Resolve the caller's identity from the JWT — not from the request body
            var userEmail = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null || string.IsNullOrEmpty(user.MatricNumber))
            {
                return Unauthorized(new { message = "Could not verify your student identity. Please log in again." });
            }

            // Check if this student has already completed onboarding
            bool alreadyExists = await _context.Students.AnyAsync(e => e.MatricNumber == user.MatricNumber);
            if (alreadyExists)
            {
                return BadRequest(new { message = "You have already completed your enrollment. Contact your SIWES coordinator if you need to update your details." });
            }

            var newStudent = new Student
            {
                // Matric number comes from the trusted JWT identity, not the request body
                MatricNumber = user.MatricNumber,
                NIN = data.NIN,
                BankName = data.BankName,
                AccountNumber = data.AccountNumber,
                CourseOfStudy = data.CourseOfStudy
            };

            _context.Students.Add(newStudent);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Enrollment completed successfully. Your NIN and bank details have been recorded." });
        }
    }
}