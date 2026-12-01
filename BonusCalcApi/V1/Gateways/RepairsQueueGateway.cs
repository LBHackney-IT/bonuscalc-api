using System;
using System.Threading.Tasks;
using Amazon.SQS;
using Amazon.SQS.Model;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using Microsoft.Extensions.Logging;

namespace BonusCalcApi.V1.Gateways
{
    public class RepairsQueueGateway : IRepairsQueueGateway
    {
        private readonly IAmazonSQS _sqs;
        private readonly ILogger<RepairsQueueGateway> _logger;

        public RepairsQueueGateway(IAmazonSQS sqs, ILogger<RepairsQueueGateway> logger)
        {
            _sqs = sqs;
            _logger = logger;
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
                _logger.LogError(e, "Failed to send failed work order event {FailedEventId} for work order {WorkOrderId} to the listener queue. QueueUrl: {QueueUrl}; Region: {Region}; Error: {ErrorMessage}",
                    failedWorkOrderEvent.Id, failedWorkOrderEvent.WorkOrderId, queueUrl ?? "(not set)", _sqs.Config.RegionEndpoint?.SystemName ?? "(not set)", e.Message);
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
