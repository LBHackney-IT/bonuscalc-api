using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AutoFixture;
using BonusCalcApi.Tests.V1.Helpers;
using BonusCalcApi.V1.Exceptions;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase;
using FluentAssertions;
using Hackney.Core.Sns;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace BonusCalcApi.Tests.V1.UseCase
{
    public class RetryFailedWorkOrderEventUseCaseTests
    {
        private RetryFailedWorkOrderEventUseCase _classUnderTest;
        private Fixture _fixture;
        private Mock<IFailedWorkOrderEventGateway> _failedWorkOrderEventGatewayMock;
        private Mock<ISnsGateway> _snsGatewayMock;
        private const string TopicArn = "arn:aws:sns:eu-west-2:123456789012:repairs.fifo";

        [SetUp]
        public void Setup()
        {
            _fixture = FixtureHelpers.Fixture;

            _failedWorkOrderEventGatewayMock = new Mock<IFailedWorkOrderEventGateway>();
            _snsGatewayMock = new Mock<ISnsGateway>();
            Environment.SetEnvironmentVariable("REPAIRS_SNS_ARN", TopicArn);

            _classUnderTest = new RetryFailedWorkOrderEventUseCase(
                _failedWorkOrderEventGatewayMock.Object,
                _snsGatewayMock.Object,
                NullLogger<RetryFailedWorkOrderEventUseCase>.Instance);
        }

        [Test]
        public async Task RepublishesPendingFailedWorkOrderEvent()
        {
            // Arrange
            var failedWorkOrderEvent = CreateExistingFailedWorkOrderEvent("Pending");

            // Act
            var result = await _classUnderTest.ExecuteAsync(failedWorkOrderEvent.Id);

            // Assert
            result.Should().BeSameAs(failedWorkOrderEvent);
            _snsGatewayMock.Verify(x => x.Publish(
                It.Is<JsonNode>(n => n.ToJsonString() == JsonNode.Parse(failedWorkOrderEvent.MessageBody).ToJsonString()),
                TopicArn,
                failedWorkOrderEvent.MessageGroupId), Times.Once);
        }

        [Test]
        public async Task LeavesTheStatusForTheListenerToUpdate()
        {
            // Arrange
            var failedWorkOrderEvent = CreateExistingFailedWorkOrderEvent("Pending");

            // Act
            var result = await _classUnderTest.ExecuteAsync(failedWorkOrderEvent.Id);

            // Assert
            result.Status.Should().Be("Pending");
            result.ResolvedAt.Should().BeNull();
            result.ResolvedBy.Should().BeNull();
        }

        [Test]
        public async Task ReturnsNullWhenFailedWorkOrderEventDoesNotExist()
        {
            // Arrange
            const int failedEventId = 42;

            _failedWorkOrderEventGatewayMock
                .Setup(x => x.GetFailedWorkOrderEventAsync(failedEventId))
                .ReturnsAsync(null as FailedWorkOrderEvent);

            // Act
            var result = await _classUnderTest.ExecuteAsync(failedEventId);

            // Assert
            result.Should().BeNull();
            _snsGatewayMock.Verify(x => x.Publish(It.IsAny<JsonNode>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task ThrowsWhenFailedWorkOrderEventIsResolved()
        {
            // Arrange
            var failedWorkOrderEvent = CreateExistingFailedWorkOrderEvent("Resolved");

            // Act
            var act = () => _classUnderTest.ExecuteAsync(failedWorkOrderEvent.Id);

            // Assert
            await act.Should().ThrowAsync<ResourceNotProcessableException>()
                .WithMessage($"Failed work order event {failedWorkOrderEvent.Id} is Resolved, so it cannot be retried");
            _snsGatewayMock.Verify(x => x.Publish(It.IsAny<JsonNode>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        private FailedWorkOrderEvent CreateExistingFailedWorkOrderEvent(string status)
        {
            var failedWorkOrderEvent = _fixture.Build<FailedWorkOrderEvent>()
                .With(f => f.Status, status)
                .With(f => f.ResolvedAt, (DateTime?) null)
                .With(f => f.ResolvedBy, (string) null)
                .With(f => f.MessageGroupId, "fake")
                .With(f => f.MessageBody, "{\"id\":\"6d754a7e-bde6-4821-b88a-fab8576115ab\",\"eventType\":\"WorkOrderUpdatedEvent\",\"eventData\":{\"workOrderId\":\"10006044\",\"operativePrn\":\"020954\"}}")
                .Create();

            _failedWorkOrderEventGatewayMock
                .Setup(x => x.GetFailedWorkOrderEventAsync(failedWorkOrderEvent.Id))
                .ReturnsAsync(failedWorkOrderEvent);

            return failedWorkOrderEvent;
        }
    }
}
