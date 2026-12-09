using Amazon.SQS.Model;
using BonusCalcApi.V1.Boundary.Response;
using BonusCalcApi.V1.Infrastructure;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace BonusCalcApi.Tests.V1.E2ETests
{
    public class FailedWorkOrderEventTests : IntegrationTests<Startup>
    {
        [Test]
        public async Task CanGetAllFailedWorkOrderEvents()
        {
            // Arrange
            var pending = await SeedFailedWorkOrderEvent("10000001", "Pending");
            var resolved = await SeedFailedWorkOrderEvent("10000002", "Resolved");

            // Act
            var (code, response) = await Get<List<FailedWorkOrderEventResponse>>("/api/v1/failed-work-order-events");

            // Assert
            code.Should().Be(HttpStatusCode.OK);
            response.Should().HaveCount(2);

            var pendingResponse = response.Single(r => r.Id == pending.Id);
            pendingResponse.WorkOrderId.Should().Be("10000001");
            pendingResponse.OperativeId.Should().Be(pending.OperativeId);
            pendingResponse.FailureReason.Should().Be(pending.FailureReason);
            pendingResponse.ErrorMessage.Should().Be(pending.ErrorMessage);
            pendingResponse.Status.Should().Be("Pending");
            pendingResponse.AttemptCount.Should().Be(pending.AttemptCount);

            response.Single(r => r.Id == resolved.Id).Status.Should().Be("Resolved");
        }

        [Test]
        public async Task ReturnsEmptyListWhenThereAreNoFailedWorkOrderEvents()
        {
            // Act
            var (code, response) = await Get<List<FailedWorkOrderEventResponse>>("/api/v1/failed-work-order-events");

            // Assert
            code.Should().Be(HttpStatusCode.OK);
            response.Should().BeEmpty();
        }

        [Test]
        public async Task CanRetryAFailedWorkOrderEvent()
        {
            // Arrange
            Environment.SetEnvironmentVariable("REPAIRS_SQS_QUEUE_ARN", "arn:aws:sqs:eu-west-2:000000000000:test.fifo");
            var failedEvent = await SeedFailedWorkOrderEvent("10000001", "Pending");

            // Act
            var (code, response) = await Post<FailedWorkOrderEventResponse>($"/api/v1/failed-work-order-events/{failedEvent.Id}/retry", null);

            // Assert
            code.Should().Be(HttpStatusCode.OK);
            response.Id.Should().Be(failedEvent.Id);

            MockSqs.Verify(x => x.SendMessageAsync(
                It.Is<SendMessageRequest>(r => r.MessageBody == failedEvent.MessageBody),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        private async Task<FailedWorkOrderEvent> SeedFailedWorkOrderEvent(string workOrderId, string status)
        {
            var now = DateTime.UtcNow;
            var failedWorkOrderEvent = new FailedWorkOrderEvent
            {
                WorkOrderId = workOrderId,
                OperativeId = "123456",
                FailureReason = "OperativeNotFound",
                ErrorMessage = "Operative 123456 does not exist in bonuscalc",
                EventId = Guid.NewGuid(),
                EventTime = now,
                MessageBody = "{}",
                Status = status,
                AttemptCount = 2,
                FirstFailedAt = now,
                LastFailedAt = now
            };

            await Context.FailedWorkOrderEvents.AddAsync(failedWorkOrderEvent);
            await Context.SaveChangesAsync();

            return failedWorkOrderEvent;
        }
    }
}
