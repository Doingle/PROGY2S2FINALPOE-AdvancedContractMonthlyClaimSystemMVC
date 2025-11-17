using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;
using System.Text;

namespace ST10434135_PROG6212_POE.Services
{
    //-------------------------------------------------------------------------------------------------------
    //HTML to PDF generation service 
    //useed HTML templates with CSS styling that browsers can natively print to PDF
    public class HtmlToPdfService
    {
        private readonly ApplicationDbContext _context;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes HTML PDF service with database context for data access
        public HtmlToPdfService(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method generates a professionally formatted invoice as HTML document
        //builds dynamic table rows for claims data and calculates totals automatically
        public async Task<string> GenerateInvoiceHtmlAsync(int invoiceId)
        {
            //retrieve invoice data with related lecturer and claims information from database
            var invoice = await _context.Invoices
                .Include(i => i.Lecturer)
                .Include(i => i.Claims)
                .FirstOrDefaultAsync(i => i.InvoiceId == invoiceId);

            if (invoice == null)
                throw new ArgumentException("Invoice not found");

            //build HTML table rows dynamically for each claim in the invoice
            //uses StringBuilder for efficient string concatenation with large datasets
            var claimsRows = new StringBuilder();
            foreach (var claim in invoice.Claims.OrderBy(c => c.DateSubmitted))
            {
                claimsRows.AppendLine($@"
                    <tr>
                        <td>{claim.ClaimId}</td>
                        <td>{claim.Subject}</td>
                        <td>{claim.DateSubmitted:yyyy-MM-dd}</td>
                        <td>{claim.HoursWorked}</td>
                        <td>R{claim.Total:F2}</td>
                    </tr>");
            }

            //create complete HTML document using template with embedded CSS styling
            //template used has been adapted from invoice home by AI, and reworked to the best of my abilities
            //structured with header, invoice details, claims table, totals, and footer sections
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Invoice {invoice.InvoiceNumber}</title>
    <style>
        body {{ 
            font-family: Arial, sans-serif; 
            margin: 40px; 
            color: #333;
        }}
        .header {{ 
            text-align: center; 
            margin-bottom: 30px;
            border-bottom: 2px solid #2e8b73;
            padding-bottom: 20px;
        }}
        .company-name {{ 
            font-size: 24px; 
            font-weight: bold; 
            color: #2e8b73; 
            margin-bottom: 10px;
        }}
        .invoice-title {{ 
            font-size: 20px; 
            font-weight: bold; 
            margin: 20px 0;
        }}
        .details {{ 
            display: flex; 
            justify-content: space-between; 
            margin-bottom: 30px;
        }}
        .detail-group {{ 
            flex: 1;
        }}
        .detail-group h3 {{ 
            color: #2e8b73; 
            border-bottom: 1px solid #ddd; 
            padding-bottom: 5px;
        }}
        table {{ 
            width: 100%; 
            border-collapse: collapse; 
            margin-bottom: 30px;
        }}
        th {{ 
            background-color: #2e8b73; 
            color: white; 
            padding: 12px; 
            text-align: left;
        }}
        td {{ 
            padding: 10px; 
            border-bottom: 1px solid #ddd;
        }}
        tr:nth-child(even) {{ 
            background-color: #f9f9f9;
        }}
        .totals {{ 
            display: flex; 
            justify-content: space-between; 
            align-items: flex-end;
        }}
        .payment-terms {{ 
            flex: 1;
            font-size: 14px;
            color: #666;
        }}
        .total-amount {{ 
            text-align: right;
        }}
        .total-amount h2 {{ 
            color: #2e8b73; 
            margin: 0;
            font-size: 24px;
        }}
        .footer {{ 
            margin-top: 40px; 
            text-align: center; 
            font-size: 12px; 
            color: #666;
            border-top: 1px solid #ddd;
            padding-top: 20px;
        }}
        @media print {{
            body {{ margin: 20px; }}
            .no-print {{ display: none; }}
        }}
    </style>
</head>
<body>
    <div class='header'>
        <div class='company-name'>CONTRACT MONTHLY CLAIM SYSTEM</div>
        <div>University Payment Processing</div>
    </div>

    <div class='invoice-title'>INVOICE</div>

    <div class='details'>
        <div class='detail-group'>
            <h3>Invoice Details</h3>
            <p><strong>Invoice Number:</strong> {invoice.InvoiceNumber}</p>
            <p><strong>Invoice Date:</strong> {invoice.InvoiceDate:yyyy-MM-dd}</p>
            <p><strong>Period:</strong> {invoice.PeriodStart:yyyy-MM-dd} to {invoice.PeriodEnd:yyyy-MM-dd}</p>
        </div>
        <div class='detail-group'>
            <h3>Bill To</h3>
            <p><strong>{invoice.Lecturer?.FullName ?? "N/A"}</strong></p>
            <p>{invoice.Lecturer?.Email ?? ""}</p>
            <p>Lecturer ID: {invoice.LecturerId}</p>
        </div>
    </div>

    <table>
        <thead>
            <tr>
                <th>Claim ID</th>
                <th>Subject</th>
                <th>Date</th>
                <th>Hours</th>
                <th>Amount</th>
            </tr>
        </thead>
        <tbody>
            {claimsRows}
        </tbody>
    </table>

    <div class='totals'>
        <div class='payment-terms'>
            <h3>Payment Terms</h3>
            <p>Payment due within 30 days of invoice date</p>
            <p>Thank you for your service!</p>
        </div>
        <div class='total-amount'>
            <p><strong>Total Hours:</strong> {invoice.TotalHours}</p>
            <h2>TOTAL: R{invoice.TotalAmount:F2}</h2>
        </div>
    </div>

    <div class='footer'>
        Generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss}
    </div>

    <script class='no-print'>
        // Auto-open print dialog for immediate PDF conversion
        window.onload = function() {{ 
            setTimeout(function() {{ window.print(); }}, 1000); 
        }};
    </script>
</body>
</html>";

            return html;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method generates a comprehensive payment report as HTML document 
        //creates detailed summary with total statistics and individual payment breakdown
        //uses HTML template with professional styling and data table for easy PDF conversion
        //filters payments by date range and orders by lecturer name for organized reporting
        //includes summary statistics section with totals for claims, hours, and amounts
        //generates responsive table with all payment details
        public async Task<string> GeneratePaymentReportHtmlAsync(DateTime startDate, DateTime endDate)
        {
            //retrieve all paid claims within specified date range with lecturer information
            //orders results by lecturer name first, then by payment date for logical grouping
            var paidClaims = await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == "Paid" && 
                           c.DatePaid >= startDate && 
                           c.DatePaid <= endDate)
                .OrderBy(c => c.Lecturer!.FullName)
                .ThenBy(c => c.DatePaid)
                .ToListAsync();

            //build HTML table rows dynamically for each paid claim in the report
            //creates structured data presentation with all relevant payment information
            var claimsRows = new StringBuilder();
            foreach (var claim in paidClaims)
            {
                claimsRows.AppendLine($@"
                    <tr>
                        <td>{claim.ClaimId}</td>
                        <td>{claim.Lecturer?.FullName ?? "N/A"}</td>
                        <td>{claim.Subject}</td>
                        <td>{claim.DatePaid?.ToString("yyyy-MM-dd") ?? "N/A"}</td>
                        <td>{claim.HoursWorked}</td>
                        <td>R{claim.Total:F2}</td>
                    </tr>");
            }

            //calculate summary statistics for report header display
            //provides quick overview of payment totals and scope
            var totalAmount = paidClaims.Sum(c => c.Total);
            var totalHours = paidClaims.Sum(c => c.HoursWorked);

            //create complete HTML report document using professional template
            //includes company branding, period specification, summary statistics, and detailed payment table
            //uses simplified styling optimized for printing and PDF generation
            //maintains consistent color scheme with main application interface
            var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Payment Report</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; }}
        .header {{ text-align: center; margin-bottom: 30px; }}
        .company-name {{ font-size: 20px; font-weight: bold; color: #2e8b73; }}
        table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
        th {{ background-color: #2e8b73; color: white; padding: 10px; }}
        td {{ padding: 8px; border-bottom: 1px solid #ddd; }}
        .summary {{ background: #f0f7f5; padding: 15px; margin: 20px 0; }}
        @media print {{ body {{ margin: 20px; }} }}
    </style>
</head>
<body>
    <div class='header'>
        <div class='company-name'>CONTRACT MONTHLY CLAIM SYSTEM</div>
        <h2>PAYMENT REPORT</h2>
        <p>Period: {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}</p>
    </div>

    <div class='summary'>
        <h3>Summary</h3>
        <p><strong>Total Claims:</strong> {paidClaims.Count}</p>
        <p><strong>Total Hours:</strong> {totalHours}</p>
        <p><strong>Total Amount:</strong> R{totalAmount:F2}</p>
    </div>

    <table>
        <thead>
            <tr>
                <th>Claim ID</th>
                <th>Lecturer</th>
                <th>Subject</th>
                <th>Date Paid</th>
                <th>Hours</th>
                <th>Amount</th>
            </tr>
        </thead>
        <tbody>
            {claimsRows}
        </tbody>
    </table>

    <div style='text-align: center; margin-top: 30px; font-size: 12px; color: #666;'>
        Generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss}
    </div>
</body>
</html>";

            return html;
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------