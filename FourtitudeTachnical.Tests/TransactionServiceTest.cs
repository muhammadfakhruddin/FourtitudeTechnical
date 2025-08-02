using NUnit.Framework;
using FourtitudeTechnical.Services;
using FourtitudeTechnical.Models.DTO;

namespace FourtitudeTechnical.Tests.Services
{
    [TestFixture]
    public class TransactionServiceTests
    {
        private TransactionService _transactionService;

        [SetUp]
        public void Setup()
        {
            _transactionService = new TransactionService();
        }

        [Test]
        public async Task ProcessTransaction_ValidRequest_ReturnsSuccess()
        {
            var request = CreateValidRequest(500);

            var result = await _transactionService.ProcessTransaction(request);

            Assert.That(result.Result, Is.EqualTo(1));
            Assert.That(result.TotalAmount, Is.EqualTo(500));
            Assert.That(result.FinalAmount, Is.EqualTo(475));
        }

        [Test]
        public async Task ProcessTransaction_AmountBelow200_NoDiscount()
        {
            var request = CreateValidRequest(100);

            var result = await _transactionService.ProcessTransaction(request);

            Assert.That(result.Result, Is.EqualTo(1));
            Assert.That(result.TotalDiscount, Is.EqualTo(0));
            Assert.That(result.FinalAmount, Is.EqualTo(100));
        }

        [Test]
        public async Task ProcessTransaction_Amount1000_Gets10PercentDiscount()
        {
            var request = CreateValidRequest(1000);

            var result = await _transactionService.ProcessTransaction(request);

            Assert.That(result.TotalDiscount, Is.EqualTo(100));
            Assert.That(result.FinalAmount, Is.EqualTo(900));
        }

        [Test]
        public async Task Test_HighAmount_GetsMaxDiscount()
        {
            var request = CreateValidRequest(2000);

            var result = await _transactionService.ProcessTransaction(request);

            Assert.That(result.Result, Is.EqualTo(1));
            Assert.That(result.TotalDiscount, Is.EqualTo(300));
        }

        [Test]
        public async Task ProcessTransaction_InvalidPartner_ReturnsError()
        {
            var request = CreateValidRequest(500);
            request.PartnerKey = "BADPARTNER";

            var result = await _transactionService.ProcessTransaction(request);

            Assert.That(result.Result, Is.EqualTo(0));
            Assert.That(result.ResultMessage, Is.EqualTo("Access Denied!"));
        }

        [Test]
        public async Task ProcessTransaction_MissingPartnerKey_ReturnsError()
        {
            var request = CreateValidRequest(500);
            request.PartnerKey = null;

            var result = await _transactionService.ProcessTransaction(request);

            Assert.That(result.Result, Is.EqualTo(0));
            Assert.That(result.ResultMessage, Contains.Substring("Required"));
        }

        [Test]
        public async Task ProcessTransaction_NegativeAmount_ReturnsError()
        {
            var request = CreateValidRequest(-100);

            var result = await _transactionService.ProcessTransaction(request);

            Assert.That(result.Result, Is.EqualTo(0));
        }

        private TransactionRequestDto CreateValidRequest(long amount)
        {
            var timestamp = DateTime.UtcNow;
            var partnerKey = "FAKEGOOGLE";
            var partnerRefNo = "TEST123";
            var password = "FAKEPASSWORD1234";
            var encodedPassword = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(password));

            var sigTime = timestamp.ToString("yyyyMMddHHmmss");
            var signatureData = $"{sigTime}{partnerKey}{partnerRefNo}{amount}{encodedPassword}";

            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(signatureData));
                var hash = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
                var signature = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(hash));

                return new TransactionRequestDto
                {
                    PartnerKey = partnerKey,
                    PartnerRefNo = partnerRefNo,
                    PartnerPassword = encodedPassword,
                    TotalAmount = amount,
                    Timestamp = timestamp,
                    Sig = signature
                };
            }
        }
    }
}