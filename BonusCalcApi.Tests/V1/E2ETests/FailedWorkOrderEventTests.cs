using BonusCalcApi.V1.Boundary.Response;
using BonusCalcApi.V1.Infrastructure;
using FluentAssertions;
using Hackney.Core.Sns;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json.Nodes;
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
        public async Task CanRetryFailedWorkOrderEvent()
        {
            // Arrange
            const string topicArn = "arn:aws:sns:eu-west-2:123456789012:repairs.fifo";
            Environment.SetEnvironmentVariable("REPAIRS_SNS_ARN", topicArn);

            var pending = await SeedFailedWorkOrderEvent("10000001", "Pending");

            // Act
            var (code, response) = await Post<FailedWorkOrderEventResponse>(
                $"/api/v1/failed-work-order-events/{pending.Id}/retry", new { });

            // Assert
            code.Should().Be(HttpStatusCode.OK);
            response.Id.Should().Be(pending.Id);

            // The listener updates the status once it has processed the event again
            response.Status.Should().Be("Pending");

            // The original event is republished to the repairs topic as it was received
            SnsGatewayMock.Verify(x => x.Publish(
                It.Is<JsonNode>(n => n.ToJsonString() == JsonNode.Parse(pending.MessageBody).ToJsonString()),
                topicArn,
                pending.MessageGroupId), Times.Once);
        }

        [Test]
        public async Task ReturnsNotFoundWhenRetryingFailedWorkOrderEventThatDoesNotExist()
        {
            // Arrange
            const int failedEventId = 999999;

            // Act
            var (code, response) = await Post<int>(
                $"/api/v1/failed-work-order-events/{failedEventId}/retry", new { });

            // Assert
            code.Should().Be(HttpStatusCode.NotFound);
            response.Should().Be(failedEventId);

            SnsGatewayMock.Verify(x => x.Publish(It.IsAny<JsonNode>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task ReturnsUnprocessableEntityWhenRetryingResolvedFailedWorkOrderEvent()
        {
            // Arrange
            var resolved = await SeedFailedWorkOrderEvent("10000002", "Resolved");

            // Act
            var (code, response) = await Post<ProblemDetails>(
                $"/api/v1/failed-work-order-events/{resolved.Id}/retry", new { });

            // Assert
            code.Should().Be(HttpStatusCode.UnprocessableEntity);
            response.Detail.Should().Be($"Failed work order event {resolved.Id} is Resolved, so it cannot be retried");

            SnsGatewayMock.Verify(x => x.Publish(It.IsAny<JsonNode>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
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
                MessageBody = $"{{\"id\":\"{Guid.NewGuid()}\",\"eventType\":\"WorkOrderUpdatedEvent\",\"eventData\":{{\"workOrderId\":\"{workOrderId}\",\"operativePrn\":\"123456\"}}}}",
                MessageGroupId = "fake",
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
