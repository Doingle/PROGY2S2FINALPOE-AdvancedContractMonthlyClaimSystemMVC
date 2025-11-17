using ST10434135_PROG6212_POE.Models;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;

namespace ST10434135_PROG6212_POE.Services
{
    //-------------------------------------------------------------------------------------------------------
    //automated claim validation service for processing claims with predefined business rules
    public class AutoClaimSystem
    {
        private readonly ApplicationDbContext _context;

        //coordinator validation thresholds
        private const int MAX_HOURS_PER_CLAIM = 40;
        private const int MAX_HOURS_PER_MONTH = 160;
        private const decimal MAX_HOURLY_RATE = 500m;
        private const decimal AUTO_APPROVE_THRESHOLD = 3500m;
        private const int AUTO_APPROVE_MAX_HOURS = 10;

        //manager validation thresholds 

        //managers can automatically approve larger amounts
        private const decimal MANAGER_AUTO_APPROVE_THRESHOLD = 7000m;
        //managers can automatically approve more hours
        private const int MANAGER_AUTO_APPROVE_MAX_HOURS = 25;
        //requires special attention in the case of claims > R15000
        private const decimal HIGH_VALUE_THRESHOLD = 15000m;          

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes validator with database context
        public AutoClaimSystem(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method validates a claim and returns recommendation for coordinators
        public async Task<ValidationResult> ValidateClaimAsync(Claim claim)
        {
            var result = new ValidationResult();

            //check if hours are reasonable
            if (claim.HoursWorked > MAX_HOURS_PER_CLAIM)
            {
                result.Issues.Add($"High hours: {claim.HoursWorked} exceeds {MAX_HOURS_PER_CLAIM}");
                result.Recommendation = "Review Required";
            }

            //check monthly hours limit
            var monthlyHours = await GetMonthlyHoursAsync(claim.LecturerId, claim.DateSubmitted);
            if (monthlyHours + claim.HoursWorked > MAX_HOURS_PER_MONTH)
            {
                result.Issues.Add($"Monthly limit: Total hours would be {monthlyHours + claim.HoursWorked}");
                result.Recommendation = "Review Required";
            }

            //check hourly rate
            var lecturer = await _context.Users.FindAsync(claim.LecturerId);
            if (lecturer?.HourlyRate > MAX_HOURLY_RATE)
            {
                result.Issues.Add($"High rate: R{lecturer.HourlyRate} exceeds R{MAX_HOURLY_RATE}");
                result.Recommendation = "Review Required";
            }

            //check total calculation
            var expectedTotal = claim.HoursWorked * (lecturer?.HourlyRate ?? 0);
            if (Math.Abs(claim.Total - expectedTotal) > 1)
            {
                result.Issues.Add("Calculation error detected");
                result.Recommendation = "Reject";
                return result;
            }

            //determine auto-approval eligibility for coordinators
            if (result.Issues.Count == 0 && 
                claim.Total <= AUTO_APPROVE_THRESHOLD && 
                claim.HoursWorked <= AUTO_APPROVE_MAX_HOURS)
            {
                result.Recommendation = "Auto-Approve";
            }
            else if (result.Issues.Count == 0)
            {
                result.Recommendation = "Standard Review";
            }

            return result;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method validates a pending claim for manager approval with different thresholds
        public async Task<ManagerValidationResult> ValidateClaimForManagerAsync(Claim claim)
        {
            var result = new ManagerValidationResult();

            //check for calculation errors (critical)
            var lecturer = await _context.Users.FindAsync(claim.LecturerId);
            var expectedTotal = claim.HoursWorked * (lecturer?.HourlyRate ?? 0);
            if (Math.Abs(claim.Total - expectedTotal) > 1)
            {
                result.Issues.Add("Calculation error detected - requires immediate attention");
                result.Recommendation = "Reject";
                result.Priority = "High";
                return result;
            }

            //check for high-value claims
            if (claim.Total > HIGH_VALUE_THRESHOLD)
            {
                result.Issues.Add($"High-value claim: R{claim.Total:N2} exceeds R{HIGH_VALUE_THRESHOLD:N2}");
                result.Recommendation = "Manual Review";
                result.Priority = "High";
                return result;
            }

            //check monthly totals for this lecturer
            var monthlyTotal = await GetMonthlyTotalAsync(claim.LecturerId, claim.DateSubmitted);
            //monthly threshold for 
            if (monthlyTotal + claim.Total > 25000m) 
            {
                result.Issues.Add($"High monthly total: R{monthlyTotal + claim.Total:N2} for this lecturer");
                result.Recommendation = "Manual Review";
                result.Priority = "Medium";
            }

            //check for excessive hours
            if (claim.HoursWorked > 50)
            {
                result.Issues.Add($"Excessive hours: {claim.HoursWorked} hours in single claim");
                result.Recommendation = "Manual Review";
                result.Priority = "Medium";
            }

            //manager auto-approval criteria 
            if (result.Issues.Count == 0 && 
                claim.Total <= MANAGER_AUTO_APPROVE_THRESHOLD && 
                claim.HoursWorked <= MANAGER_AUTO_APPROVE_MAX_HOURS)
            {
                result.Recommendation = "Auto-Approve";
                result.Priority = "Low";
            }
            else if (result.Issues.Count == 0)
            {
                result.Recommendation = "Standard Review";
                result.Priority = "Low";
            }

            return result;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes automatic approvals for submitted claims 
        public async Task<ProcessingResult> ProcessAutomaticApprovalsAsync()
        {
            var result = new ProcessingResult();
            
            var submittedClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Submitted")
                .ToListAsync();

            foreach (var claim in submittedClaims)
            {
                var validation = await ValidateClaimAsync(claim);
                
                if (validation.Recommendation == "Auto-Approve")
                {
                    claim.Status = "Pending";
                    claim.Comments += $"\n[AUTO-APPROVED by Coordinator: {DateTime.Now:yyyy-MM-dd HH:mm}]";
                    result.AutoApproved++;
                }
                else if (validation.Recommendation == "Reject")
                {
                    claim.Status = "Rejected";
                    claim.Comments = $"Auto-rejected by Coordinator: {string.Join("; ", validation.Issues)}";
                    result.AutoRejected++;
                }
            }

            await _context.SaveChangesAsync();
            result.TotalProcessed = result.AutoApproved + result.AutoRejected;
            
            return result;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method processes automatic final approvals for pending claims 
        public async Task<ManagerProcessingResult> ProcessManagerAutomaticApprovalsAsync()
        {
            var result = new ManagerProcessingResult();
            
            var pendingClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Pending")
                .ToListAsync();

            foreach (var claim in pendingClaims)
            {
                var validation = await ValidateClaimForManagerAsync(claim);
                
                if (validation.Recommendation == "Auto-Approve")
                {
                    claim.Status = "Approved";
                    claim.Comments += $"\n[FINAL AUTO-APPROVAL by Manager: {DateTime.Now:yyyy-MM-dd HH:mm}]";
                    result.AutoApproved++;
                }
                else if (validation.Recommendation == "Reject")
                {
                    claim.Status = "Rejected";
                    claim.Comments += $"\n[Auto-rejected by Manager: {string.Join("; ", validation.Issues)}]";
                    result.AutoRejected++;
                }
                //claims requiring manual review are left untouched
            }

            await _context.SaveChangesAsync();
            result.TotalProcessed = result.AutoApproved + result.AutoRejected;
            
            return result;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method gets monthly hours worked for a specific lecturer
        private async Task<int> GetMonthlyHoursAsync(int lecturerId, DateTime date)
        {
            return await _context.Claims
                .Where(c => c.LecturerId == lecturerId &&
                           c.DateSubmitted.Month == date.Month &&
                           c.DateSubmitted.Year == date.Year &&
                           (c.Status == "Approved" || c.Status == "Pending"))
                .SumAsync(c => c.HoursWorked);
        }

        //-------------------------------------------------------------------------------------------------------
        //this method gets monthly total earnings for a specific lecturer
        private async Task<decimal> GetMonthlyTotalAsync(int lecturerId, DateTime date)
        {
            return await _context.Claims
                .Where(c => c.LecturerId == lecturerId &&
                           c.DateSubmitted.Month == date.Month &&
                           c.DateSubmitted.Year == date.Year &&
                           (c.Status == "Approved" || c.Status == "Pending"))
                .SumAsync(c => c.Total);
        }
    }

    //-------------------------------------------------------------------------------------------------------
    //validation result class for coordinator-level validation
    public class ValidationResult
    {
        public List<string> Issues { get; set; } = new List<string>();
        public string Recommendation { get; set; } = "Standard Review";
    }

    //-------------------------------------------------------------------------------------------------------
    //manager-specific validation result with priority levels
    public class ManagerValidationResult
    {
        public List<string> Issues { get; set; } = new List<string>();
        public string Recommendation { get; set; } = "Standard Review";
        public string Priority { get; set; } = "Low"; //low, medium, high
    }

    //-------------------------------------------------------------------------------------------------------
    //processing result for coordinator automatic approvals
    public class ProcessingResult
    {
        public int AutoApproved { get; set; }
        public int AutoRejected { get; set; }
        public int TotalProcessed { get; set; }
    }

    //-------------------------------------------------------------------------------------------------------
    //processing result for manager automatic final approvals
    public class ManagerProcessingResult
    {
        public int AutoApproved { get; set; }
        public int AutoRejected { get; set; }
        public int TotalProcessed { get; set; }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------