using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using SiwesPortal.Api.Data;
using SiwesPortal.Api.Models;

namespace SiwesPortal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "institution")]
    public class InstitutionController : ControllerBase
    {
        private readonly AppDbContext _context;

        public InstitutionController(AppDbContext context)
        {
            _context = context;
            ExcelPackage.License.SetNonCommercialOrganization("SiwesPortal");
        }

        [HttpPost("upload-master-list")]
        public async Task<IActionResult> UploadMasterList(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file uploaded." });

            if (!file.FileName.EndsWith(".xlsx"))
                return BadRequest(new { message = "Only .xlsx files are supported." });

            var schoolName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value
                ?? "Unknown Institution";

            var parsedRecords = new List<MasterListRecord>();

            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);
                using var package = new ExcelPackage(stream);

                var worksheet = package.Workbook.Worksheets[0];
                var rowCount = worksheet.Dimension?.Rows ?? 0;

                for (int row = 2; row <= rowCount; row++)
                {
                    var matricNo = worksheet.Cells[row, 1].Text.Trim();
                    if (string.IsNullOrEmpty(matricNo)) continue;

                    var durationText = worksheet.Cells[row, 5].Text.Trim();
                    int durationInMonths = 6;
                    var digitString = new string(durationText.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digitString, out int parsedDuration))
                        durationInMonths = parsedDuration;

                    parsedRecords.Add(new MasterListRecord
                    {
                        InstitutionName = schoolName,
                        MatricNumber = matricNo,
                        FullName = worksheet.Cells[row, 2].Text.Trim(),
                        CourseOfStudy = worksheet.Cells[row, 3].Text.Trim(),
                        Level = worksheet.Cells[row, 4].Text.Trim(),
                        DurationInMonths = durationInMonths
                    });
                }
            }

            if (parsedRecords.Count == 0)
                return BadRequest(new { message = "The Excel file contained no valid student records." });

            // FIX: Duplicate protection — fetch all matric numbers that already exist
            // in the master list for this institution and filter them out before inserting.
            // This prevents re-uploading the same file from creating duplicate rows.
            var incomingMatricNumbers = parsedRecords.Select(r => r.MatricNumber).ToHashSet();
            var existingMatricNumbers = await _context.MasterList
                .Where(m => m.InstitutionName == schoolName && incomingMatricNumbers.Contains(m.MatricNumber))
                .Select(m => m.MatricNumber)
                .ToHashSetAsync();

            var newRecords = parsedRecords
                .Where(r => !existingMatricNumbers.Contains(r.MatricNumber))
                .ToList();

            int duplicateCount = parsedRecords.Count - newRecords.Count;

            if (newRecords.Count == 0)
            {
                return BadRequest(new
                {
                    message = $"Upload rejected: all {duplicateCount} matric number(s) in this file already exist in the Master List for {schoolName}."
                });
            }

            _context.MasterList.AddRange(newRecords);
            int rowsSaved = await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Successfully uploaded {rowsSaved} new student record(s) to the Master List." +
                          (duplicateCount > 0 ? $" {duplicateCount} duplicate(s) were skipped." : ""),
                newRecords = rowsSaved,
                duplicatesSkipped = duplicateCount
            });
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetSubmissionHistory()
        {
            var schoolName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;

            if (string.IsNullOrEmpty(schoolName))
                return Unauthorized();

            var historyDb = await _context.MasterList
                .Where(m => m.InstitutionName == schoolName)
                .GroupBy(m => m.UploadDate.Date)
                .Select(g => new { Date = g.Key, StudentCount = g.Count() })
                .OrderByDescending(h => h.Date)
                .ToListAsync();

            var history = historyDb.Select(h => new
            {
                BatchDate = h.Date.ToString("yyyy-MM-dd"),
                Year = h.Date.ToString("yyyy"),
                StudentCount = h.StudentCount,
                Status = "APPROVED"
            }).ToList();

            return Ok(history);
        }

        [HttpGet("history/{batchDate}")]
        public async Task<IActionResult> GetBatchDetails(string batchDate)
        {
            var schoolName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;

            if (!DateTime.TryParse(batchDate, out DateTime parsedDate))
                return BadRequest(new { message = "Invalid date format." });

            var students = await _context.MasterList
                .Where(m => m.InstitutionName == schoolName && m.UploadDate.Date == parsedDate.Date)
                .Select(m => new { m.MatricNumber, m.FullName, m.CourseOfStudy, m.Level, m.DurationInMonths })
                .ToListAsync();

            return Ok(students);
        }

        // MODULE 6: PLACEMENT LIST GENERATION
        [HttpGet("placement-list")]
        public async Task<IActionResult> GeneratePlacementList()
        {
            var institutionName = User.Claims.FirstOrDefault(c => c.Type == "OrganizationName")?.Value;

            if (string.IsNullOrEmpty(institutionName))
                return Unauthorized(new { message = "Institution identity not found in token." });

            var placementList = await (
                from m in _context.MasterList
                where m.InstitutionName == institutionName
                join s in _context.Scafs on m.MatricNumber equals s.MatricNumber
                where s.Status == "Signed & Approved"
                join e in _context.Employers on s.EmployerId equals e.Id
                orderby m.FullName
                select new
                {
                    StudentName = m.FullName,
                    MatriculationNo = m.MatricNumber,
                    CourseOfStudy = m.CourseOfStudy,
                    Level = m.Level,
                    PlacementOrganization = e.CompanyName,
                    IndustrySupervisor = s.IndustrySupervisorName,
                    EmployerState = e.State,
                    CommencementDate = s.CommencementDate,
                    Duration = s.DurationInMonths
                }
            ).ToListAsync();

            return Ok(new
            {
                ReportTitle = "Official SIWES Placement List",
                Institution = institutionName,
                AcademicYear = DateTime.Now.Year.ToString(),
                TotalPlacements = placementList.Count,
                GeneratedAt = DateTime.UtcNow,
                Students = placementList
            });
        }
    }
}