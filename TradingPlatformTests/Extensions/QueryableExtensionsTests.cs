using TradingPlatform.Application.Contracts;
using TradingPlatform.Extensions;

namespace TradingPlatformTests.Extensions
{
    public class QueryableExtensionsTests
    {
        private static IQueryable<int> Range(int count) =>
            Enumerable.Range(1, count).AsQueryable();

        [Test]
        public void First_page_returns_correct_items()
        {
            var result = Range(50).ApplyPagination(new PaginationParams { PageNumber = 1, PageSize = 10 }).ToList();

            Assert.That(result, Is.EqualTo(Enumerable.Range(1, 10)));
        }

        [Test]
        public void Second_page_returns_correct_items()
        {
            var result = Range(50).ApplyPagination(new PaginationParams { PageNumber = 2, PageSize = 10 }).ToList();

            Assert.That(result, Is.EqualTo(Enumerable.Range(11, 10)));
        }

        [Test]
        public void Last_partial_page_returns_remaining_items()
        {
            var result = Range(25).ApplyPagination(new PaginationParams { PageNumber = 3, PageSize = 10 }).ToList();

            Assert.That(result, Is.EqualTo(Enumerable.Range(21, 5)));
        }

        [Test]
        public void Page_beyond_data_returns_empty()
        {
            var result = Range(10).ApplyPagination(new PaginationParams { PageNumber = 5, PageSize = 10 }).ToList();

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void PageSize_controls_number_of_items_returned()
        {
            var result = Range(100).ApplyPagination(new PaginationParams { PageNumber = 1, PageSize = 7 }).ToList();

            Assert.That(result.Count, Is.EqualTo(7));
        }
    }
}
