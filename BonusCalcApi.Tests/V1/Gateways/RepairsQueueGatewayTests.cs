using System;
using System.Threading;
using System.Threading.Tasks;
using Amazon.SQS;
using Amazon.SQS.Model;
using AutoFixture;
using BonusCalcApi.Tests.V1.Helpers;
using BonusCalcApi.V1.Gateways;
using BonusCalcApi.V1.Infrastructure;
using FluentAssertions;
using Moq;
using NUnit.Framework;

namespace BonusCalcApi.Tests.V1.Gateways
{
    public class RepairsQueueGatewayTests
    {
        private Mock<IAmazonSQS> _mockSqs;
        private RepairsQueueGateway _classUnderTest;
        private Fixture _fixture;

        [SetUp]
        public void Setup()
        {
            Environment.SetEnvironmentVariable("REPAIRS_SQS_QUEUE_ARN", "arn:aws:sqs:eu-west-2:000000000000:test.fifo");

            _fixture = FixtureHelpers.Fixture;
            _mockSqs = new Mock<IAmazonSQS>();
            _classUnderTest = new RepairsQueueGateway(_mockSqs.Object);
        }

        [TearDown]
        public void TearDown()
        {
            Environment.SetEnvironmentVariable("REPAIRS_SQS_QUEUE_ARN", null);
        }

        [Test]
        public async Task SendsMessageUsingSqsClient()
        {
            // Act
            await _classUnderTest.SendAsync(_fixture.Create<FailedWorkOrderEvent>());

            // Assert
            _mockSqs.Verify(x => x.SendMessageAsync(It.IsAny<SendMessageRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task DoesNotCatchErrorsFromSqsClient()
        {
            // Arrange
            _mockSqs
                .Setup(x => x.SendMessageAsync(It.IsAny<SendMessageRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AmazonSQSException("Send failed"));

            // Act
            Func<Task> act = () => _classUnderTest.SendAsync(_fixture.Create<FailedWorkOrderEvent>());

            // Assert
            await act.Should().ThrowAsync<AmazonSQSException>().WithMessage("Send failed");
        }
    }
}
