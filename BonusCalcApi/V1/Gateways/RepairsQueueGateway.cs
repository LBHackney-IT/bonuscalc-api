using System;
using System.Threading.Tasks;
using Amazon.SQS;
using Amazon.SQS.Model;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;

namespace BonusCalcApi.V1.Gateways
{
    public class RepairsQueueGateway : IRepairsQueueGateway
    {
        private readonly IAmazonSQS _sqs;

        public RepairsQueueGateway(IAmazonSQS sqs)
        {
            _sqs = sqs;
        }

        public async Task SendAsync(FailedWorkOrderEvent failedWorkOrderEvent)
        {
            var request = new SendMessageRequest
            {
                QueueUrl = QueueUrl(),
                MessageBody = failedWorkOrderEvent.MessageBody,
                MessageGroupId = failedWorkOrderEvent.MessageGroupId ?? "fake",
                // The queue deduplicates on content, so without this a retry within 5 minutes of the last one would be dropped
                MessageDeduplicationId = Guid.NewGuid().ToString()
            };

            await _sqs.SendMessageAsync(request);
        }

        // Built from the queue ARN (arn:aws:sqs:{region}:{account}:{name}) as that's what is stored in SSM
        private static string QueueUrl()
        {
            var queueArn = Environment.GetEnvironmentVariable("REPAIRS_SQS_QUEUE_ARN")
                ?? throw new InvalidOperationException("REPAIRS_SQS_QUEUE_ARN is not set");

            var parts = queueArn.Split(':');

            return $"https://sqs.{parts[3]}.amazonaws.com/{parts[4]}/{parts[5]}";
        }
    }
}
