using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using ST10434135_PROG6212_POE.Controllers;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;
using ST10434135_PROG6212_POE.Services;
using Xunit;

namespace ST10434135_PROG6212_POE.Tests.Controllers
{
    public class CoordinatorControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly CoordinatorController _controller;
        private readonly AutoClaimSystem _validator;

        public CoordinatorControllerTests()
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
            session.Setup(x => x.GetString("UserName")).Returns("Test Coordinator");

            _controller = new CoordinatorController(_context, _validator)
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
        //this test verifies coordinator claim approval workflow by checking status change
        [Fact]
        public async Task ApproveClaim_ValidId_UpdatesStatusToPending()
        {
            // create test claim
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Submitted",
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

            //verify json response and status update
            var jsonResult = Assert.IsType<JsonResult>(result);
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(
                JsonSerializer.Serialize(jsonResult.Value)
            );
            Assert.True(jsonElement.GetProperty("success").GetBoolean());

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Pending", updatedClaim.Status);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates claim rejection process and comment storage
        [Fact]
        public async Task CoordinatorRejectClaim_ValidInput_UpdatesClaimAndRedirects()
        {
            //setup test claim
            var claim = new Claim
            {
                ClaimId = 1,
                Status = "Submitted",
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

            //perform rejection with reason
            var result = await _controller.CoordinatorRejectClaim(1, "Missing Documentation", "Please attach required documents");

            //verify redirect and status update
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimReview", redirectResult.ActionName);

            var updatedClaim = await _context.Claims.FindAsync(1);
            Assert.Equal("Rejected", updatedClaim.Status);
            Assert.Contains("Missing Documentation", updatedClaim.Comments);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test ensures claims are displayed in correct date order
        [Fact]
        public async Task ClaimReview_ReturnsAllClaimsInOrder()
        {
            //create additional test users for multiple claims
            var testUser2 = new User
            {
                UserId = 2,
                Username = "testlecturer2",
                FullName = "Test Lecturer 2",
                Email = "test2@university.com",
                Role = UserRole.Lecturer,
                HourlyRate = 350M,
                PasswordHash = "hashedpassword",
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            _context.Users.Add(testUser2);
            await _context.SaveChangesAsync();

            //create test claims with different dates
            var claims = new List<Claim>
            {
                new Claim 
                { 
                    DateSubmitted = DateTime.Now.AddDays(-1),
                    Subject = "Test Subject 1",
                    HoursWorked = 10,
                    Comments = "Test Comments 1",
                    SupportingDocPath = "/uploads/test1.pdf",
                    LecturerId = 1,
                    Status = "Submitted",
                    Total = 3500M
                },
                new Claim 
                { 
                    DateSubmitted = DateTime.Now,
                    Subject = "Test Subject 2",
                    HoursWorked = 8,
                    Comments = "Test Comments 2",
                    SupportingDocPath = "/uploads/test2.pdf",
                    LecturerId = 2,
                    Status = "Submitted",
                    Total = 2800M
                }
            };

            await _context.Claims.AddRangeAsync(claims);
            await _context.SaveChangesAsync();

            //retrieve claims through controller
            var result = await _controller.ClaimReview();

            //verify ordering and count
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Claim>>(viewResult.Model);
            var modelList = model.ToList();
            Assert.Equal(2, modelList.Count);
            Assert.Equal(claims[1].DateSubmitted.Date, modelList.First().DateSubmitted.Date);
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
                    Status = "Submitted", 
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
                    Status = "Pending", 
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
                    Status = "Approved", 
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
            Assert.Equal(1, _controller.ViewBag.SubmittedClaims); // Submitted
            Assert.Equal(1, _controller.ViewBag.PendingClaims);    // Pending
            Assert.Equal(3, _controller.ViewBag.TotalClaims);      // All claims
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------