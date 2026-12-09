using AutoFixture;
using BonusCalcApi.Tests.V1.Helpers;
using BonusCalcApi.V1.Boundary.Response;
using BonusCalcApi.V1.Controllers;
using BonusCalcApi.V1.Exceptions;
using BonusCalcApi.V1.Factories;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase.Interfaces;
using FluentAssertions;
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

            _classUnderTest = new FailedWorkOrderEventsController(_getFailedWorkOrderEventsUseCaseMock.Object, _retryFailedWorkOrderEventUseCaseMock.Object);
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
        public async Task RetryReturnsNotFoundWhenEventIsNotFound()
        {
            // Arrange
            var failedEventId = _fixture.Create<int>();

            // Act
            var objectResult = await _classUnderTest.RetryFailedWorkOrderEvent(failedEventId);

            // Assert
            GetStatusCode(objectResult).Should().Be((int) HttpStatusCode.NotFound);
        }

        [Test]
        public async Task RetryReturnsUnprocessableEntityWhenEventIsUnprocessable()
        {
            // Arrange
            var failedEventId = _fixture.Create<int>();
            _retryFailedWorkOrderEventUseCaseMock.Setup(x => x.ExecuteAsync(failedEventId))
                .ThrowsAsync(new ResourceNotProcessableException());

            // Act
            var objectResult = await _classUnderTest.RetryFailedWorkOrderEvent(failedEventId);

            // Assert
            GetStatusCode(objectResult).Should().Be((int) HttpStatusCode.UnprocessableEntity);
            GetResultData<string>(objectResult).Should().Be("Resolved events cannot be reprocessed");
        }

        [Test]
        public async Task RetryReturnsOkWhenSuccessful()
        {
            // Arrange
            var expected = _fixture.Create<FailedWorkOrderEvent>();
            _retryFailedWorkOrderEventUseCaseMock.Setup(x => x.ExecuteAsync(expected.Id))
                .ReturnsAsync(expected);

            // Act
            var objectResult = await _classUnderTest.RetryFailedWorkOrderEvent(expected.Id);

            // Assert
            GetStatusCode(objectResult).Should().Be((int) HttpStatusCode.OK);
            GetResultData<FailedWorkOrderEventResponse>(objectResult).Should().BeEquivalentTo(expected.ToResponse());
        }
    }
}
