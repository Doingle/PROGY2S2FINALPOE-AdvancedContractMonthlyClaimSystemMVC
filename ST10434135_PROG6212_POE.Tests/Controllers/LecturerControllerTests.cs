using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using ST10434135_PROG6212_POE.Controllers;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;
using Xunit;

namespace ST10434135_PROG6212_POE.Tests.Controllers
{
    public class LecturerControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly LecturerController _controller;

        public LecturerControllerTests()
        {
            //setup test database
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);

            //setup tempdata for controller
            var httpContext = new DefaultHttpContext();
            var tempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());

            //initialize controller with test context
            _controller = new LecturerController(_context)
            {
                TempData = tempData
            };

            SetupTestData();
        }

        private void SetupTestData()
        {
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();

            var lecturer = new Lecturer
            {
                Name = "Test Lecturer",
                HourlyRate = 350M
            };
            _context.Lecturers.Add(lecturer);
            _context.SaveChanges();
        }

        //-------------------------------------------------------------------------------------------------------
        //this test confirms dashboard view returns successfully
        [Fact]
        public void Dashboard_ReturnsViewResult()
        {
            //retrieve dashboard view
            var result = _controller.Dashboard();

            //verify view response
            var viewResult = Assert.IsType<ViewResult>(result);
            Assert.NotNull(viewResult);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies successful claim creation with valid inputs
        [Fact]
        public async Task CreateClaim_ValidInput_CreatesNewClaim()
        {
            //setup valid claim data
            int hours = 10;
            string subject = "Test Subject";
            var mockFile = new Mock<IFormFile>();
            string comments = "Test comments";

            //create the claim
            var result = await _controller.CreateClaim(hours, subject, mockFile.Object, comments);

            //verify claim creation
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);

            var claim = await _context.Claims.FirstOrDefaultAsync();
            Assert.NotNull(claim);
            Assert.Equal(hours, claim.HoursWorked);
            Assert.Equal(subject, claim.Subject);
            Assert.Equal(3500M, claim.Total);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test checks error handling when lecturer is not found
        [Fact]
        public async Task CreateClaim_NoLecturer_ReturnsRedirectToDashboard()
        {
            //remove all lecturers
            _context.Lecturers.RemoveRange(_context.Lecturers);
            await _context.SaveChangesAsync();

            //attempt claim creation
            var result = await _controller.CreateClaim(10, "Test Subject", null, "Test comments");

            //verify error handling
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Dashboard", redirectResult.ActionName);
            Assert.Equal("Lecturer not found. Please try again.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test validates error handling for invalid file types during claim submission
        [Fact]
        public async Task CreateClaim_InvalidFileType_ShowsErrorMessage()
        {
            //setup invalid file type
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("test.txt");
            mockFile.Setup(f => f.Length).Returns(1024);

            //attempt claim creation with invalid file
            var result = await _controller.CreateClaim(10, "Test Subject", mockFile.Object, "Test comments");

            //verify error response
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);
            Assert.Equal("An error occurred while submitting your claim. Please try again.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test ensures proper handling of files exceeding size limit
        [Fact]
        public async Task CreateClaim_FileTooLarge_ShowsErrorMessage()
        {
            //setup oversized file mock
            var mockFile = new Mock<IFormFile>();
            mockFile.Setup(f => f.FileName).Returns("test.pdf");
            mockFile.Setup(f => f.Length).Returns(6 * 1024 * 1024); // 6MB exceeds limit

            //attempt claim creation with large file
            var result = await _controller.CreateClaim(10, "Test Subject", mockFile.Object, "Test comments");

            //verify size limit enforcement
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);
            Assert.Equal("An error occurred while submitting your claim. Please try again.", _controller.TempData["Error"]);
        }

        //-------------------------------------------------------------------------------------------------------
        //this test verifies validation of working hours input
        [Fact]
        public async Task CreateClaim_InvalidHours_ShowsValidationError()
        {
            //setup invalid hours validation
            _controller.ModelState.AddModelError("hours", "Hours must be between 1 and 200");

            //attempt claim creation with invalid hours
            var result = await _controller.CreateClaim(0, "Test Subject", null, "Test comments");

            //verify hours validation
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);
            Assert.False(_controller.ModelState.IsValid);
            Assert.True(_controller.ModelState.ContainsKey("hours"));
        }

        //-------------------------------------------------------------------------------------------------------
        //this test checks validation of empty subject field
        [Fact]
        public async Task CreateClaim_MissingSubject_ShowsValidationError()
        {
            //attempt claim creation without subject
            var result = await _controller.CreateClaim(10, "", null, "Test comments");

            //verify subject validation
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("ClaimHistory", redirectResult.ActionName);
            Assert.Equal("An error occurred while submitting your claim. Please try again.", _controller.TempData["Error"]);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}
//----------------------------------------------------------------------EOF----------------------------------------------------------------------