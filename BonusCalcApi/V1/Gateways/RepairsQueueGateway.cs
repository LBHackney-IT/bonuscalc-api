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
            string queueUrl = null;

            try
            {
                queueUrl = QueueUrl();

                var request = new SendMessageRequest
                {
                    QueueUrl = queueUrl,
                    MessageBody = failedWorkOrderEvent.MessageBody,
                    MessageGroupId = failedWorkOrderEvent.MessageGroupId ?? "fake",
                    // The queue deduplicates on content, so without this a retry within 5 minutes of the last one would be dropped
                    MessageDeduplicationId = Guid.NewGuid().ToString()
                };

                await _sqs.SendMessageAsync(request);
            }
            catch (Exception e)
            {
                // Written to the console as ILogger only logs to the console in development, and this needs to reach CloudWatch
                Console.WriteLine(
                    $"Failed to send failed work order event {failedWorkOrderEvent.Id} for work order {failedWorkOrderEvent.WorkOrderId} to the listener queue. " +
                    $"QueueUrl: {queueUrl ?? "(not set)"}; Region: {_sqs.Config.RegionEndpoint?.SystemName ?? "(not set)"}; " +
                    $"Error: {e.GetType().FullName}: {e.Message}{Environment.NewLine}{e}");
                throw;
            }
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
