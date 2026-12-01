using BonusCalcApi.V1.Gateways;
using BonusCalcApi.V1.Infrastructure;
using FluentAssertions;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BonusCalcApi.Tests.V1.Gateways
{
    [TestFixture]
    public class FailedWorkOrderEventGatewayTests : DatabaseTests
    {
        private FailedWorkOrderEventGateway _classUnderTest;

        [SetUp]
        public void Setup()
        {
            _classUnderTest = new FailedWorkOrderEventGateway(BonusCalcContext);
        }

        [Test]
        public async Task ReturnsAllFailedWorkOrderEventsMostRecentFirst()
        {
            // Arrange
            var now = DateTime.UtcNow;
            await AddFailedWorkOrderEvents(
                FailedWorkOrderEvent("10000001", "Pending", now.AddHours(-2)),
                FailedWorkOrderEvent("10000002", "Resolved", now),
                FailedWorkOrderEvent("10000003", "Pending", now.AddHours(-1)));

            // Act
            var result = await _classUnderTest.GetFailedWorkOrderEventsAsync();

            // Assert
            result.Select(f => f.WorkOrderId).Should().Equal("10000002", "10000003", "10000001");
        }

        [Test]
        public async Task ReturnsEmptyListWhenThereAreNoFailedWorkOrderEvents()
        {
            // Act
            var result = await _classUnderTest.GetFailedWorkOrderEventsAsync();

            // Assert
            result.Should().BeEmpty();
        }

        [Test]
        public async Task GetFailedWorkOrderEventReturnsMatchingEvent()
        {
            // Arrange
            var now = DateTime.UtcNow;
            var expected = FailedWorkOrderEvent("10000001", "Pending", now);
            await AddFailedWorkOrderEvents(expected, FailedWorkOrderEvent("10000002", "Pending", now));
            BonusCalcContext.ChangeTracker.Clear(); // Make sure the event is read from the database

            // Act
            var result = await _classUnderTest.GetFailedWorkOrderEventAsync(expected.Id);

            // Assert
            result.Should().NotBeNull();
            result.Id.Should().Be(expected.Id);
            result.WorkOrderId.Should().Be("10000001");
        }

        [Test]
        public async Task GetFailedWorkOrderEventReturnsNullWhenNotFound()
        {
            // Arrange
            var existing = FailedWorkOrderEvent("10000001", "Pending", DateTime.UtcNow);
            await AddFailedWorkOrderEvents(existing);

            // Act
            var result = await _classUnderTest.GetFailedWorkOrderEventAsync(existing.Id + 1);

            // Assert
            result.Should().BeNull();
        }

        private async Task AddFailedWorkOrderEvents(params FailedWorkOrderEvent[] failedWorkOrderEvents)
        {
            BonusCalcContext.FailedWorkOrderEvents.AddRange(failedWorkOrderEvents);
            await BonusCalcContext.SaveChangesAsync();
        }

        private static FailedWorkOrderEvent FailedWorkOrderEvent(string workOrderId, string status, DateTime lastFailedAt)
        {
            return new FailedWorkOrderEvent
            {
                WorkOrderId = workOrderId,
                OperativeId = "123456",
                FailureReason = "OperativeNotFound",
                ErrorMessage = "Operative 123456 does not exist in bonuscalc",
                EventId = Guid.NewGuid(),
                EventTime = lastFailedAt,
                MessageBody = "{}",
                Status = status,
                FirstFailedAt = lastFailedAt,
                LastFailedAt = lastFailedAt
            };
        }
    }
}
