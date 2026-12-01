using System.Threading.Tasks;
using AutoFixture;
using BonusCalcApi.Tests.V1.Helpers;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase;
using FluentAssertions;
using Moq;
using NUnit.Framework;

namespace BonusCalcApi.Tests.V1.UseCase
{
    public class GetFailedWorkOrderEventsUseCaseTests
    {
        private Mock<IFailedWorkOrderEventGateway> _mockFailedWorkOrderEventGateway;
        private GetFailedWorkOrderEventsUseCase _classUnderTest;
        private Fixture _fixture;

        [SetUp]
        public void Setup()
        {
            _fixture = FixtureHelpers.Fixture;
            _mockFailedWorkOrderEventGateway = new Mock<IFailedWorkOrderEventGateway>();
            _classUnderTest = new GetFailedWorkOrderEventsUseCase(_mockFailedWorkOrderEventGateway.Object);
        }

        [Test]
        public async Task GetsFailedWorkOrderEvents()
        {
            // Arrange
            var expected = _fixture.CreateMany<FailedWorkOrderEvent>();
            _mockFailedWorkOrderEventGateway
                .Setup(x => x.GetFailedWorkOrderEventsAsync())
                .ReturnsAsync(expected);

            // Act
            var result = await _classUnderTest.ExecuteAsync();

            // Assert
            result.Should().BeEquivalentTo(expected);
        }
    }
}
