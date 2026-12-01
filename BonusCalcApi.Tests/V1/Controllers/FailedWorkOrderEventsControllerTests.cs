using AutoFixture;
using BonusCalcApi.Tests.V1.Helpers;
using BonusCalcApi.V1.Boundary.Response;
using BonusCalcApi.V1.Controllers;
using BonusCalcApi.V1.Exceptions;
using BonusCalcApi.V1.Factories;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace BonusCalcApi.Tests.V1.Controllers
{
    [TestFixture]
    public class FailedWorkOrderEventsControllerTests : ControllerTests
    {
        private Fixture _fixture;
        private Mock<IGetFailedWorkOrderEventsUseCase> _getFailedWorkOrderEventsUseCaseMock;
        private Mock<IRetryFailedWorkOrderEventUseCase> _retryFailedWorkOrderEventUseCaseMock;
        private FailedWorkOrderEventsController _classUnderTest;

        [SetUp]
        public void SetUp()
        {
            _fixture = FixtureHelpers.Fixture;
            _getFailedWorkOrderEventsUseCaseMock = new Mock<IGetFailedWorkOrderEventsUseCase>();
            _retryFailedWorkOrderEventUseCaseMock = new Mock<IRetryFailedWorkOrderEventUseCase>();

            _classUnderTest = new FailedWorkOrderEventsController(
                _getFailedWorkOrderEventsUseCaseMock.Object,
                _retryFailedWorkOrderEventUseCaseMock.Object);
        }

        [Test]
        public async Task GetsFailedWorkOrderEvents()
        {
            // Arrange
            var expected = _fixture.CreateMany<FailedWorkOrderEvent>();
            _getFailedWorkOrderEventsUseCaseMock.Setup(x => x.ExecuteAsync())
                .ReturnsAsync(expected);

            // Act
            var objectResult = await _classUnderTest.GetFailedWorkOrderEvents();
            var statusCode = GetStatusCode(objectResult);
            var result = GetResultData<List<FailedWorkOrderEventResponse>>(objectResult);

            // Assert
            statusCode.Should().Be((int) HttpStatusCode.OK);
            result.Should().BeEquivalentTo(expected.Select(f => f.ToResponse()).ToList());
        }

        [Test]
        public async Task RetriesFailedWorkOrderEvent()
        {
            // Arrange
            var retried = _fixture.Create<FailedWorkOrderEvent>();

            _retryFailedWorkOrderEventUseCaseMock.Setup(x => x.ExecuteAsync(retried.Id))
                .ReturnsAsync(retried);

            // Act
            var objectResult = await _classUnderTest.RetryFailedWorkOrderEvent(retried.Id);
            var statusCode = GetStatusCode(objectResult);
            var result = GetResultData<FailedWorkOrderEventResponse>(objectResult);

            // Assert
            statusCode.Should().Be((int) HttpStatusCode.OK);
            result.Should().BeEquivalentTo(retried.ToResponse());
        }

        [Test]
        public async Task ReturnsNotFoundWhenFailedWorkOrderEventDoesNotExist()
        {
            // Arrange
            const int failedEventId = 42;

            _retryFailedWorkOrderEventUseCaseMock.Setup(x => x.ExecuteAsync(failedEventId))
                .ReturnsAsync(null as FailedWorkOrderEvent);

            // Act
            var objectResult = await _classUnderTest.RetryFailedWorkOrderEvent(failedEventId);
            var statusCode = GetStatusCode(objectResult);
            var result = GetResultData<int>(objectResult);

            // Assert
            statusCode.Should().Be((int) HttpStatusCode.NotFound);
            result.Should().Be(failedEventId);
        }

        [Test]
        public async Task ReturnsUnprocessableEntityWhenFailedWorkOrderEventCannotBeRetried()
        {
            // Arrange
            const int failedEventId = 42;
            const string message = "Failed work order event 42 is Resolved, so it cannot be retried";

            _retryFailedWorkOrderEventUseCaseMock.Setup(x => x.ExecuteAsync(failedEventId))
                .ThrowsAsync(new ResourceNotProcessableException(message));

            // Act
            var objectResult = await _classUnderTest.RetryFailedWorkOrderEvent(failedEventId);
            var statusCode = GetStatusCode(objectResult);
            var result = GetResultData<ProblemDetails>(objectResult);

            // Assert
            statusCode.Should().Be((int) HttpStatusCode.UnprocessableEntity);
            result.Status.Should().Be((int) HttpStatusCode.UnprocessableEntity);
            result.Detail.Should().Be(message);
            result.Instance.Should().Be($"/api/v1/failed-work-order-events/{failedEventId}/retry");
        }
    }
}
