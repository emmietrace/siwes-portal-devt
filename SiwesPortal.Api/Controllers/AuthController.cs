using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using SiwesPortal.Api.Data;
using SiwesPortal.Api.DTOs;
using SiwesPortal.Api.Models;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;

namespace SiwesPortal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto request)
        {
            // Check if the email aalready exists
            if (await _context.Users.AnyAsync(u => u.Email == request.Email)) return BadRequest(new { message = "Email already in use." });

            var masterRecord = await _context.MasterList.FirstOrDefaultAsync(m => m.MatricNumber == request.MatricNumber);

            if (masterRecord == null) 
            {
                return BadRequest(new { message = "Registration Denied: Your Matric. Number couldn't be found on the MastersList published by your school. Kindly contact your SIWES coordinator" });
            }

            // Expected to ideally check the masters list to see if the MatNumber is legally allowed to register!

            // Hash the password securely
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            var user = new User
            {
                Email = request.Email,
                PasswordHash = passwordHash,
                MatricNumber = request.MatricNumber,
                Role = "student",

                FullName = masterRecord.FullName,
                OrganizationName = masterRecord.InstitutionName
            };

            _context.Users.Add(user);
            await  _context.SaveChangesAsync();

            return Ok(new { message = "Registration Successful!" });
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDto request) 
        {
            // Find the user
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

            if(user == null)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // 2. Verifying is the password matches the hash
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash)) 
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            // 3. Generate JWT Token
            string token = CreateToken(user);

            return Ok(new
            {
                token = token,
                message = "Login Successful!",
                role = user.Role,
                orgName = user.OrganizationName,
                
            });
        }

        // Helper method to forge the cryptographic tokem
        private string CreateToken(User user) 
        {
            // These are the claims (facts) embedded in the token
            List<Claim> claims = new List<Claim> 
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("OrganizationName", user.OrganizationName ?? "Unknown Organization")
            };

            // Get the secret key from appsettings.json
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                _configuration.GetSection("AppSettings:Token").Value!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature);

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.Now.AddDays(1), // Token lasts for 1 day
                signingCredentials: creds
            );

            var jwt = new JwtSecurityTokenHandler().WriteToken(token);
            return jwt;
        }

        [HttpPost("create-staff")]
        [Authorize(Roles = "itf")] // only ITF admins can hit this endpoint
        public async Task<IActionResult> CreateStaffAccount([FromBody] CreateStaffDto request)
        {
            // 1. Validate the role is legitimate
            var validRoles = new List<string> { "employer", "institution", "itf"};
            if (!validRoles.Contains(request.Role.ToLower()))
            {
                return BadRequest(new { message = "Invalid role specified" });
            }

            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return BadRequest(new { message = "Email is already in use." });
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.TemporaryPassword);

            var newStaff = new User
            {
                Email = request.Email,
                PasswordHash = passwordHash,
                Role = request.Role.ToLower(),
                OrganizationName = request.OrganizationName

            };

            _context.Users.Add(newStaff);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"{request.Role} account successfully provisioned."});
        }


    }
}
