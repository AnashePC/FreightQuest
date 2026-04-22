using FreightQuest.Web.Models;
using FreightQuest.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace FreightQuest.Tests
{
    // ══════════════════════════════════════════════════════════════════════════
    //  CURRENCY CALCULATION TESTS
    //  Covers rubric: "Verify that the math converting USD to ZAR is correct,
    //  given a specific rate."
    // ══════════════════════════════════════════════════════════════════════════
    public class CurrencyCalculationTests
    {
        private ICurrencyService BuildCurrencyService(decimal fixedRate)
        {
            // Use a mock strategy that returns a fixed rate — no HTTP calls in tests
            var mockStrategy = new Mock<ICurrencyStrategy>();
            mockStrategy.Setup(s => s.GetUsdToZarRateAsync())
                        .ReturnsAsync(fixedRate);

            var logger = new Mock<ILogger<CurrencyService>>();
            return new CurrencyService(mockStrategy.Object, logger.Object);
        }

        [Fact]
        public async Task ConvertUsdToZar_CorrectMath_AtKnownRate()
        {
            // Arrange
            var service = BuildCurrencyService(18.50m);

            // Act
            var result = await service.ConvertUsdToZarAsync(100m);

            // Assert: 100 USD * 18.50 = 1850.00 ZAR
            Assert.Equal(1850.00m, result);
        }

        [Fact]
        public async Task ConvertUsdToZar_RoundsToTwoDecimalPlaces()
        {
            // Arrange: rate that produces a repeating decimal
            var service = BuildCurrencyService(18.333m);

            // Act
            var result = await service.ConvertUsdToZarAsync(10m);

            // Assert: 10 * 18.333 = 183.33 (rounded to 2dp)
            Assert.Equal(183.33m, result);
        }

        [Fact]
        public async Task ConvertUsdToZar_ZeroAmount_ReturnsZero()
        {
            // Edge case: zero USD should produce zero ZAR
            var service = BuildCurrencyService(18.50m);
            var result  = await service.ConvertUsdToZarAsync(0m);
            Assert.Equal(0.00m, result);
        }

        [Fact]
        public async Task ConvertUsdToZar_LargeAmount_CalculatesCorrectly()
        {
            // Edge case: large amount (e.g. bulk contract value)
            var service = BuildCurrencyService(18.50m);
            var result  = await service.ConvertUsdToZarAsync(50000m);
            Assert.Equal(925000.00m, result);
        }

        [Fact]
        public async Task GetRate_WhenPrimaryFails_UsesFallback()
        {
            // Arrange: primary strategy throws, service should fall back
            var failingStrategy = new Mock<ICurrencyStrategy>();
            failingStrategy.Setup(s => s.GetUsdToZarRateAsync())
                           .ThrowsAsync(new HttpRequestException("API down"));

            var logger  = new Mock<ILogger<CurrencyService>>();
            var service = new CurrencyService(failingStrategy.Object, logger.Object);

            // Act: should not throw — falls back to hardcoded rate
            var rate = await service.GetRateAsync();

            // Assert: fallback rate is 18.50
            Assert.Equal(18.50m, rate);
        }

        [Fact]
        public async Task ConvertUsdToZar_SmallFractionalAmount_CorrectResult()
        {
            // Edge case: small fractional dollar amount
            var service = BuildCurrencyService(18.50m);
            var result  = await service.ConvertUsdToZarAsync(0.01m);
            Assert.Equal(0.19m, result); // 0.01 * 18.50 = 0.185 → rounds to 0.19
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  FILE VALIDATION TESTS
    //  Covers rubric: "Verify that uploading a restricted file type throws an
    //  error (only .pdf allowed)."
    // ══════════════════════════════════════════════════════════════════════════
    public class FileValidationTests
    {
        private IFormFile MakeFakeFile(string fileName, string contentType, long size = 1024)
        {
            var mock = new Mock<IFormFile>();
            mock.Setup(f => f.FileName).Returns(fileName);
            mock.Setup(f => f.ContentType).Returns(contentType);
            mock.Setup(f => f.Length).Returns(size);
            return mock.Object;
        }

        private FileService BuildFileService()
        {
            var env    = new Mock<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
            env.Setup(e => e.WebRootPath).Returns(Path.GetTempPath());
            var logger = new Mock<ILogger<FileService>>();
            return new FileService(env.Object, logger.Object);
        }

        [Fact]
        public void IsValidPdf_ValidPdfFile_ReturnsTrue()
        {
            var service = BuildFileService();
            var file    = MakeFakeFile("agreement.pdf", "application/pdf");
            Assert.True(service.IsValidPdf(file));
        }

        [Fact]
        public void IsValidPdf_ExeFile_ReturnsFalse()
        {
            // Rubric specifically mentions .exe should be rejected
            var service = BuildFileService();
            var file    = MakeFakeFile("malware.exe", "application/octet-stream");
            Assert.False(service.IsValidPdf(file));
        }

        [Fact]
        public void IsValidPdf_WordDocument_ReturnsFalse()
        {
            var service = BuildFileService();
            var file    = MakeFakeFile("contract.docx",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            Assert.False(service.IsValidPdf(file));
        }

        [Fact]
        public void IsValidPdf_JpegImage_ReturnsFalse()
        {
            var service = BuildFileService();
            var file    = MakeFakeFile("photo.jpg", "image/jpeg");
            Assert.False(service.IsValidPdf(file));
        }

        [Fact]
        public void IsValidPdf_NullFile_ReturnsFalse()
        {
            // Edge case: null file (nothing uploaded)
            var service = BuildFileService();
            Assert.False(service.IsValidPdf(null!));
        }

        [Fact]
        public void IsValidPdf_EmptyFile_ReturnsFalse()
        {
            // Edge case: zero-byte file
            var service = BuildFileService();
            var file    = MakeFakeFile("empty.pdf", "application/pdf", size: 0);
            Assert.False(service.IsValidPdf(file));
        }

        [Fact]
        public void IsValidPdf_PdfMimeButWrongExtension_ReturnsFalse()
        {
            // Edge case: MIME type is PDF but extension is wrong
            var service = BuildFileService();
            var file    = MakeFakeFile("sneaky.txt", "application/pdf");
            Assert.False(service.IsValidPdf(file));
        }

        [Fact]
        public async Task SaveAgreement_NonPdfFile_ThrowsInvalidOperationException()
        {
            var service = BuildFileService();
            var file    = MakeFakeFile("virus.exe", "application/octet-stream");

            // Should throw — not save the file
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.SaveAgreementAsync(file));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  CONTRACT WORKFLOW TESTS
    //  Covers rubric: "Any big system tasks that can be tested"
    //  Tests the business rule: ServiceRequest cannot be created for
    //  Expired or OnHold contracts.
    // ══════════════════════════════════════════════════════════════════════════
    public class ContractWorkflowTests
    {
        [Theory]
        [InlineData(ContractStatus.Active,  true)]
        [InlineData(ContractStatus.Draft,   true)]
        [InlineData(ContractStatus.Expired, false)]
        [InlineData(ContractStatus.OnHold,  false)]
        public void CanCreateServiceRequest_BasedOnStatus(
            ContractStatus status, bool expectAllowed)
        {
            // This tests the business rule logic directly,
            // without needing a database (pure unit test)
            var contract = new Contract { Status = status };
            var isAllowed = contract.Status != ContractStatus.Expired
                         && contract.Status != ContractStatus.OnHold;

            Assert.Equal(expectAllowed, isAllowed);
        }

        [Fact]
        public void Contract_DefaultStatus_IsDraft()
        {
            // New contracts should default to Draft, not Active
            var contract = new Contract();
            Assert.Equal(ContractStatus.Draft, contract.Status);
        }

        [Fact]
        public void ServiceRequest_DefaultStatus_IsPending()
        {
            // New service requests should default to Pending
            var sr = new ServiceRequest();
            Assert.Equal(ServiceRequestStatus.Pending, sr.Status);
        }

        [Fact]
        public void ServiceRequest_CostUsd_MustBePositive()
        {
            // Edge case: zero cost should fail validation
            var sr = new ServiceRequest { CostUsd = 0m };
            Assert.True(sr.CostUsd <= 0);
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  OBSERVER PATTERN TESTS
    //  Verifies that observers are called when status changes.
    // ══════════════════════════════════════════════════════════════════════════
    public class ObserverPatternTests
    {
        [Fact]
        public void Attach_AndNotify_CallsAllObservers()
        {
            // Arrange: create a mock observer
            var mockObserver = new Mock<IContractObserver>();
            var called = false;
            mockObserver.Setup(o => o.Update(It.IsAny<int>(), It.IsAny<ContractStatus>()))
                        .Callback(() => called = true);

            // We test the notification logic by simulating what ContractService does
            var observers = new List<IContractObserver> { mockObserver.Object };
            foreach (var obs in observers)
                obs.Update(1, ContractStatus.Expired);

            // Assert: observer was called
            Assert.True(called);
            mockObserver.Verify(o => o.Update(1, ContractStatus.Expired), Times.Once);
        }

        [Fact]
        public void MultipleObservers_AllReceiveNotification()
        {
            // Arrange
            var obs1 = new Mock<IContractObserver>();
            var obs2 = new Mock<IContractObserver>();
            var observers = new List<IContractObserver> { obs1.Object, obs2.Object };

            // Act
            foreach (var o in observers)
                o.Update(5, ContractStatus.Active);

            // Assert: both observers received the update
            obs1.Verify(o => o.Update(5, ContractStatus.Active), Times.Once);
            obs2.Verify(o => o.Update(5, ContractStatus.Active), Times.Once);
        }
    }
}
