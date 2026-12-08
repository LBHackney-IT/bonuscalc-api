using System;
using System.Threading.Tasks;
using AutoFixture;
using BonusCalcApi.Tests.V1.Helpers;
using BonusCalcApi.V1.Exceptions;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace BonusCalcApi.Tests.V1.UseCase
{
    public class RetryFailedWorkOrderEventUseCaseTests
    {
        private Mock<IFailedWorkOrderEventGateway> _mockFailedWorkOrderEventGateway;
        private Mock<IRepairsQueueGateway> _mockRepairsQueueGateway;
        private RetryFailedWorkOrderEventUseCase _classUnderTest;
        private Fixture _fixture;

        [SetUp]
        public void Setup()
        {
            _fixture = FixtureHelpers.Fixture;
            _mockFailedWorkOrderEventGateway = new Mock<IFailedWorkOrderEventGateway>();
            _mockRepairsQueueGateway = new Mock<IRepairsQueueGateway>();
            _classUnderTest = new RetryFailedWorkOrderEventUseCase(
                _mockFailedWorkOrderEventGateway.Object,
                _mockRepairsQueueGateway.Object,
                Mock.Of<ILogger<RetryFailedWorkOrderEventUseCase>>());
        }

        [Test]
        public async Task ReturnsNullWhenEventCannotBeFound()
        {
            // Act
            var result = await _classUnderTest.ExecuteAsync(_fixture.Create<int>());

            // Assert
            result.Should().BeNull();
        }

        [Test]
        public async Task ThrowsErrorWhenEventIsResolved()
        {
            // Arrange
            var failedEvent = SetupFailedEvent("Resolved");

            // Act
            Func<Task> act = () => _classUnderTest.ExecuteAsync(failedEvent.Id);

            // Assert
            await act.Should().ThrowAsync<ResourceNotProcessableException>();
        }

        [TestCase("Pending")]
        [TestCase("Skipped")]
        public async Task DoesNotThrowErrorWhenEventIsPendingOrSkipped(string status)
        {
            // Arrange
            var failedEvent = SetupFailedEvent(status);

            // Act
            Func<Task> act = () => _classUnderTest.ExecuteAsync(failedEvent.Id);

            // Assert
            await act.Should().NotThrowAsync();
        }

        [Test]
        public async Task SendsEventToQueue()
        {
            // Arrange
            var failedEvent = SetupFailedEvent("Pending");

            // Act
            await _classUnderTest.ExecuteAsync(failedEvent.Id);

            // Assert
            _mockRepairsQueueGateway.Verify(x => x.SendAsync(failedEvent), Times.Once);
        }

        private FailedWorkOrderEvent SetupFailedEvent(string status)
        {
            var failedEvent = _fixture.Build<FailedWorkOrderEvent>()
                .With(x => x.Status, status)
                .Create();

            _mockFailedWorkOrderEventGateway
                .Setup(x => x.GetFailedWorkOrderEventAsync(failedEvent.Id))
                .ReturnsAsync(failedEvent);

            return failedEvent;
        }
    }
}
