using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Amazon.Runtime;
using Amazon.SQS;
using Amazon.SQS.Model;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using Microsoft.Extensions.Logging;

namespace BonusCalcApi.V1.Gateways
{
    public class RepairsQueueGateway : IRepairsQueueGateway
    {
        private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(15);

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
            var stopwatch = Stopwatch.StartNew();

            // Backstop in case the SDK's own timeout doesn't fire, so we never hang until the Lambda times out
            using var cts = new CancellationTokenSource(SendTimeout);

            try
            {
                queueUrl = QueueUrl();

                _logger.LogInformation("Sending failed work order event {FailedEventId} for work order {WorkOrderId} to the listener queue. QueueUrl: {QueueUrl}; Region: {Region}",
                    failedWorkOrderEvent.Id, failedWorkOrderEvent.WorkOrderId, queueUrl, _sqs.Config.RegionEndpoint?.SystemName ?? "(not set)");

                var request = new SendMessageRequest
                {
                    QueueUrl = queueUrl,
                    MessageBody = failedWorkOrderEvent.MessageBody,
                    MessageGroupId = failedWorkOrderEvent.MessageGroupId ?? "fake",
                    // The queue deduplicates on content, so without this a retry within 5 minutes of the last one would be dropped
                    MessageDeduplicationId = Guid.NewGuid().ToString()
                };

                var response = await _sqs.SendMessageAsync(request, cts.Token);

                _logger.LogInformation("Sent failed work order event {FailedEventId} to the listener queue in {ElapsedMs}ms. SqsMessageId: {SqsMessageId}; RequestId: {RequestId}",
                    failedWorkOrderEvent.Id, stopwatch.ElapsedMilliseconds, response.MessageId, response.ResponseMetadata?.RequestId);
            }
            catch (OperationCanceledException e)
            {
                // No response at all - typically no network route from the VPC to SQS (no endpoint/NAT) or a blocked security group
                _logger.LogError(e, "Timed out after {ElapsedMs}ms sending failed work order event {FailedEventId} to the listener queue. No response from SQS, so this is likely a network problem rather than permissions. QueueUrl: {QueueUrl}",
                    stopwatch.ElapsedMilliseconds, failedWorkOrderEvent.Id, queueUrl ?? "(not set)");
                throw new TimeoutException($"Timed out sending to the listener queue after {stopwatch.ElapsedMilliseconds}ms", e);
            }
            catch (AmazonServiceException e)
            {
                // SQS/KMS replied with an error, e.g. AccessDenied or KMS.AccessDeniedException
                _logger.LogError(e, "AWS rejected failed work order event {FailedEventId} after {ElapsedMs}ms. ErrorCode: {ErrorCode}; ErrorType: {ErrorType}; HttpStatus: {HttpStatus}; RequestId: {RequestId}; QueueUrl: {QueueUrl}; Error: {ErrorMessage}",
                    failedWorkOrderEvent.Id, stopwatch.ElapsedMilliseconds, e.ErrorCode, e.ErrorType, (int) e.StatusCode, e.RequestId, queueUrl ?? "(not set)", e.Message);
                throw;
            }
            catch (Exception e)
            {
                // e.g. connection refused / DNS failure surface as AmazonClientException wrapping the inner cause
                _logger.LogError(e, "Failed to send failed work order event {FailedEventId} after {ElapsedMs}ms. ExceptionType: {ExceptionType}; InnerException: {InnerException}; QueueUrl: {QueueUrl}; Region: {Region}; Error: {ErrorMessage}",
                    failedWorkOrderEvent.Id, stopwatch.ElapsedMilliseconds, e.GetType().Name, e.InnerException?.Message ?? "(none)", queueUrl ?? "(not set)", _sqs.Config.RegionEndpoint?.SystemName ?? "(not set)", e.Message);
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
