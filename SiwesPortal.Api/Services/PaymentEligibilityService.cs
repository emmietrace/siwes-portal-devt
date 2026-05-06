using Microsoft.EntityFrameworkCore;
using SiwesPortal.Api.Data;

namespace SiwesPortal.Api.Services
{
    public class PaymentEligibilityService : IPaymentEligibilityService
    {
        private readonly AppDbContext _context;

        public PaymentEligibilityService(AppDbContext context)
        {
            _context = context;
        }

        // ── Single-student eligibility check ──────────────────────────────────
        public async Task<EligibilityResult> CheckEligibilityAsync(string matricNumber)
        {
            // Run all five DB queries concurrently — they are independent of each other
            var scafTask = CheckScafAsync(matricNumber);
            var logbookTask = CheckLogbookAsync(matricNumber);
            var form8Task = CheckForm8Async(matricNumber);
            var nubanTask = CheckNubanAsync(matricNumber);
            var institutionTask = CheckInstitutionAsync(matricNumber);

            await Task.WhenAll(scafTask, logbookTask, form8Task, nubanTask, institutionTask);

            return new EligibilityResult
            {
                MatricNumber = matricNumber,
                ScafApproved = await scafTask,
                LogbookComplete = await logbookTask,
                Form8Received = await form8Task,
                NubanVerified = await nubanTask,
                InstitutionConfirmed = await institutionTask,
            };
        }

        // ── Bulk eligible students for batch generation ───────────────────────
        public async Task<IReadOnlyList<EligibleStudent>> GetAllEligibleAsync(string? areaOffice)
        {
            // Step 1: Collect all matric numbers that have cleared each gate individually.
            //         We do set-intersection in C# rather than a single mega-join because
            //         it's significantly easier to maintain and test gate logic independently.

            // Gate 1 — approved SCAFs
            var scafApproved = await _context.Scafs
                .Where(s => s.Status == "Signed & Approved")
                .Select(s => s.MatricNumber)
                .ToHashSetAsync();

            if (scafApproved.Count == 0) return Array.Empty<EligibleStudent>();

            // Gate 3 — fully signed Form 8s
            var form8Complete = await _context.Form8Records
                .Where(f => f.Status == "Fully Signed")
                .Select(f => f.MatricNumber)
                .ToHashSetAsync();

            // Gate 4 — valid NUBAN (10-digit account number on record)
            var nubanVerified = await _context.Students
                .Where(s => s.AccountNumber.Length == 10)
                .Select(s => s.MatricNumber)
                .ToHashSetAsync();

            // Gate 5 — on the placement list (institution has confirmed placement)
            var institutionConfirmed = await _context.MasterList
                .Join(_context.Scafs.Where(s => s.Status == "Signed & Approved"),
                      m => m.MatricNumber,
                      s => s.MatricNumber,
                      (m, s) => m.MatricNumber)
                .ToHashSetAsync();

            // Gate 2 — all logbook weeks approved.
            // We cross-reference the SCAF duration so the required week count is
            // student-specific (6-month = ~24 weeks, 4-month = ~16 weeks).
            var scafDurations = await _context.Scafs
                .Where(s => s.Status == "Signed & Approved")
                .Select(s => new { s.MatricNumber, s.DurationInMonths })
                .ToDictionaryAsync(s => s.MatricNumber, s => s.DurationInMonths);

            // Count approved logbook entries per student in one query
            var approvedWeekCounts = await _context.LogbookRecords
                .Where(l => l.Status == "Signed & Approved" && scafApproved.Contains(l.MatricNumber))
                .GroupBy(l => l.MatricNumber)
                .Select(g => new { MatricNumber = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.MatricNumber, g => g.Count);

            var logbookComplete = scafDurations
                .Where(kv =>
                {
                    int requiredWeeks = kv.Value == 4 ? 16 : 24; // 4-month or 6-month programme
                    approvedWeekCounts.TryGetValue(kv.Key, out int actual);
                    return actual >= requiredWeeks;
                })
                .Select(kv => kv.Key)
                .ToHashSet();

            // Step 2: Intersection of all five gate sets
            var eligibleMatrics = scafApproved
                .Intersect(form8Complete)
                .Intersect(nubanVerified)
                .Intersect(institutionConfirmed)
                .Intersect(logbookComplete)
                .ToHashSet();

            if (eligibleMatrics.Count == 0) return Array.Empty<EligibleStudent>();

            // Step 3: Fetch full student details for matched matric numbers.
            //         Join MasterList + Students in one query to get all display fields.
            var eligibleQuery = _context.MasterList
                .Where(m => eligibleMatrics.Contains(m.MatricNumber))
                .Join(_context.Students,
                      m => m.MatricNumber,
                      s => s.MatricNumber,
                      (m, s) => new EligibleStudent
                      {
                          MatricNumber = m.MatricNumber,
                          FullName = m.FullName,
                          InstitutionName = m.InstitutionName,
                          BankName = s.BankName,
                          AccountNumber = s.AccountNumber,
                          StipendAmount = 15_000m
                      });

            // Step 4: Area office scoping.
            // TODO: When the AreaOffice ↔ Institution formal mapping table is added in the
            // next migration, replace this string-contains heuristic with a proper FK join.
            // For now, area officers see all eligible students (scoping is a display concern
            // handled by the frontend using the areaOffice claim from the JWT).
            // HQ (areaOffice == null) sees everything with no filter.

            return await eligibleQuery.ToListAsync();
        }

        // ── Private gate helpers ──────────────────────────────────────────────

        private Task<bool> CheckScafAsync(string matricNumber) =>
            _context.Scafs.AnyAsync(s => s.MatricNumber == matricNumber && s.Status == "Signed & Approved");

        private async Task<bool> CheckLogbookAsync(string matricNumber)
        {
            var scaf = await _context.Scafs
                .FirstOrDefaultAsync(s => s.MatricNumber == matricNumber && s.Status == "Signed & Approved");

            if (scaf == null) return false;

            int requiredWeeks = scaf.DurationInMonths == 4 ? 16 : 24;
            int approvedWeeks = await _context.LogbookRecords
                .CountAsync(l => l.MatricNumber == matricNumber && l.Status == "Signed & Approved");

            return approvedWeeks >= requiredWeeks;
        }

        private Task<bool> CheckForm8Async(string matricNumber) =>
            _context.Form8Records.AnyAsync(f => f.MatricNumber == matricNumber && f.Status == "Fully Signed");

        private async Task<bool> CheckNubanAsync(string matricNumber)
        {
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.MatricNumber == matricNumber);
            return student != null && student.AccountNumber.Length == 10;
        }

        private async Task<bool> CheckInstitutionAsync(string matricNumber)
        {
            // Gate passes if the student appears on their institution's placement list,
            // which means their SCAF is approved AND the institution has uploaded a
            // master list containing them (confirming the institution recognises the placement).
            var onMasterList = await _context.MasterList
                .AnyAsync(m => m.MatricNumber == matricNumber);

            var scafApproved = await _context.Scafs
                .AnyAsync(s => s.MatricNumber == matricNumber && s.Status == "Signed & Approved");

            return onMasterList && scafApproved;
        }
    }
}