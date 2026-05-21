using Microsoft.AspNetCore.Http;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Extensions;

namespace TradingPlatformTests.Extensions
{
    public class PaginationExtensionsTests
    {
        private readonly PaginationSettings _settings = new()
        {
            DefaultPageSize = 20,
            MaxPageSize = 100
        };

        private const int DefaultPageNumber = 1;

        private static HttpRequest BuildRequest(string queryString = "")
        {
            var context = new DefaultHttpContext();
            context.Request.QueryString = new QueryString(queryString);
            return context.Request;
        }

        [Test]
        public void No_params_returns_defaults()
        {
            var result = BuildRequest().GetPaginationParams(_settings);

            Assert.That(result.PageNumber, Is.EqualTo(DefaultPageNumber));
            Assert.That(result.PageSize, Is.EqualTo(_settings.DefaultPageSize));
        }

        [Test]
        public void PageNumber_query_param_is_used()
        {
            var result = BuildRequest("?pageNumber=3").GetPaginationParams(_settings);

            Assert.That(result.PageNumber, Is.EqualTo(3));
        }

        [Test]
        public void PageSize_query_param_is_used()
        {
            var result = BuildRequest("?pageSize=50").GetPaginationParams(_settings);

            Assert.That(result.PageSize, Is.EqualTo(50));
        }

        [Test]
        public void PageSize_above_max_is_capped()
        {
            var result = BuildRequest("?pageSize=999").GetPaginationParams(_settings);

            Assert.That(result.PageSize, Is.EqualTo(_settings.MaxPageSize));
        }

        [Test]
        public void PageSize_of_zero_uses_default()
        {
            var result = BuildRequest("?pageSize=0").GetPaginationParams(_settings);

            Assert.That(result.PageSize, Is.EqualTo(_settings.DefaultPageSize));
        }

        [Test]
        public void Negative_pageSize_uses_default()
        {
            var result = BuildRequest("?pageSize=-5").GetPaginationParams(_settings);

            Assert.That(result.PageSize, Is.EqualTo(_settings.DefaultPageSize));
        }

        [Test]
        public void PageNumber_below_one_is_clamped_to_one()
        {
            var result = BuildRequest("?pageNumber=0").GetPaginationParams(_settings);

            Assert.That(result.PageNumber, Is.EqualTo(1));
        }

        [Test]
        public void Non_numeric_pageNumber_uses_default()
        {
            var result = BuildRequest("?pageNumber=abc").GetPaginationParams(_settings);

            Assert.That(result.PageNumber, Is.EqualTo(DefaultPageNumber));
        }

        [Test]
        public void Non_numeric_pageSize_uses_default()
        {
            var result = BuildRequest("?pageSize=abc").GetPaginationParams(_settings);

            Assert.That(result.PageSize, Is.EqualTo(_settings.DefaultPageSize));
        }

        [Test]
        public void Both_params_applied_together()
        {
            var result = BuildRequest("?pageNumber=2&pageSize=10").GetPaginationParams(_settings);

            Assert.That(result.PageNumber, Is.EqualTo(2));
            Assert.That(result.PageSize, Is.EqualTo(10));
        }
    }
}
