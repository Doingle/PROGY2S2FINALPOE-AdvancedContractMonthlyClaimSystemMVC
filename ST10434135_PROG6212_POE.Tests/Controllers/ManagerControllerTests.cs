using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using ST10434135_PROG6212_POE.Controllers;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;
using ST10434135_PROG6212_POE.Services;
using System.Text.Json;
using Xunit;

namespace ST10434135_PROG6212_POE.Tests.Controllers
{
    public class ManagerControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly ManagerController _controller;
        private readonly AutoClaimSystem _validator;

        public ManagerControllerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _validator = new AutoClaimSystem(_context);
            
            var tempData = new TempDataDictionary(
                new DefaultHttpContext(), 
                Mock.Of<ITempDataProvider>()
            );

            var session = new Mock<ISession>();
            var httpContext = new Mock<HttpContext>();
            httpContext.Setup(x => x.Session).Returns(session.Object);
            session.Setup(x => x.GetString("UserName")).Returns("Test Manager");

            _controller = new ManagerController(_context, _validator)
            {
                TempData = tempData,
                ControllerContext = new ControllerContext()
                {
                    HttpContext = httpContext.Object
                }
            };

            SetupTestData();
        }

        private void SetupTestData()
        {
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();

            var testUser = new User
            {
                UserId = 1,
                Username = "testlecturer",
                FullName = "Test Lecturer",
                Email = "test@university.com",
                Role = UserRole.Lecturer,
                HourlyRate = 350M,
                PasswordHash = "hashedpassword",
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            _context.Users.Add(testUser);
            _context.SaveChanges();
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates manager claim approval process and status update
        [Fact]
        public async Task ApproveClaim_ValidId_UpdatesStatusAndReturnsSuccess()
        {
            //create test claim with pending status
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Pending",
                LecturerId = 1,
                Subject = "Test Subject",
                HoursWorked = 10,
                Comments = "Test Comments",
                SupportingDocPath = "/uploads/test.pdf",
                Total = 3500M,
                DateSubmitted = DateTime.Now
            };
            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            //perform approval action
            var result = await _controller.ApproveClaim(1);

            //verify json response and approved status
            var jsonResult = Assert.IsType<JsonResult>(result);
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(
                JsonSerializer.Serialize(jsonResult.Value)
            );
            Assert.True(jsonElement.GetProperty("success").GetBoolean());

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Approved", updatedClaim.Status);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test checks rejection workflow with valid input data
        [Fact]
        public async Task ManagerRejectClaim_ValidInput_UpdatesClaimAndRedirects()
        {
            //setup pending claim for rejection
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Pending",
                LecturerId = 1,
                Subject = "Test Subject",
                HoursWorked = 10,
                Comments = "Initial Comments", 
                SupportingDocPath = "/uploads/test.pdf", 
                Total = 3500M,
                DateSubmitted = DateTime.Now
            };
            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            //execute rejection with reason
            var result = await _controller.ManagerRejectClaim(1, "Invalid Hours", "Please review");

            //verify rejection outcome
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimReview", redirectResult.ActionName);

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Rejected", updatedClaim.Status);
            Assert.Contains("Invalid Hours", updatedClaim.Comments);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test ensures proper validation when rejection reason is missing
        [Fact]
        public async Task ManagerRejectClaim_MissingReason_ShowsValidationError()
        {
            //setup claim for rejection test
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Pending",
                LecturerId = 1,
                Subject = "Test Subject",
                HoursWorked = 10,
                Comments = "Test Comments",
                SupportingDocPath = "/uploads/test.pdf",
                Total = 3500M,
                DateSubmitted = DateTime.Now
            };
            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            //attempt rejection without reason
            var result = await _controller.ManagerRejectClaim(1, "", "Some comments");

            //verify error handling
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimReview", redirectResult.ActionName);
            Assert.Equal("A reason must be selected to reject the claim.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies handling of invalid claim ids during rejection
        [Fact]
        public async Task ManagerRejectClaim_InvalidClaimId_ShowsErrorMessage()
        {
            //attempt rejection with invalid id
            var result = await _controller.ManagerRejectClaim(999, "Invalid Hours", "Test comments");

            //verify not found response
            Assert.IsType<NotFoundResult>(result);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates dashboard statistics calculation
        [Fact]
        public async Task Dashboard_DisplaysCorrectStatistics()
        {
            //setup test claims with various statuses
            var currentDate = DateTime.Now;
            var claims = new List<Claim>
            {
                new Claim 
                { 
                    Status = "Approved", 
                    DateSubmitted = currentDate,
                    Subject = "Test Subject 1",
                    HoursWorked = 10,
                    Comments = "Test Comments 1",
                    SupportingDocPath = "/uploads/test1.pdf",
                    LecturerId = 1,
                    Total = 3500M
                },
                new Claim 
                { 
                    Status = "Rejected", 
                    DateSubmitted = currentDate,
                    Subject = "Test Subject 2",
                    HoursWorked = 8,
                    Comments = "Test Comments 2",
                    SupportingDocPath = "/uploads/test2.pdf",
                    LecturerId = 1,
                    Total = 2800M
                },
                new Claim 
                { 
                    Status = "Pending", 
                    DateSubmitted = currentDate,
                    Subject = "Test Subject 3",
                    HoursWorked = 5,
                    Comments = "Test Comments 3",
                    SupportingDocPath = "/uploads/test3.pdf",
                    LecturerId = 1,
                    Total = 1750M
                }
            };
            await _context.Claims.AddRangeAsync(claims);
            await _context.SaveChangesAsync();

            //retrieve dashboard data
            var result = await _controller.Dashboard();

            //verify statistics calculations
            Assert.Equal(2, _controller.ViewBag.ProcessedClaims); // Approved + Rejected
            Assert.Equal(1, _controller.ViewBag.PendingClaims);
            Assert.Equal(3, _controller.ViewBag.TotalClaims);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}
//----------------------------------------------------------------------EOF----------------------------------------------------------------------