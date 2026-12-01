using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using BonusCalcApi.V1.Exceptions;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase.Interfaces;
using Hackney.Core.Sns;
using Microsoft.Extensions.Logging;

namespace BonusCalcApi.V1.UseCase
{
    public class RetryFailedWorkOrderEventUseCase : IRetryFailedWorkOrderEventUseCase
    {
        private const string PendingStatus = "Pending";

        private readonly IFailedWorkOrderEventGateway _failedWorkOrderEventGateway;
        private readonly ISnsGateway _snsGateway;
        private readonly ILogger<RetryFailedWorkOrderEventUseCase> _logger;

        public RetryFailedWorkOrderEventUseCase(
            IFailedWorkOrderEventGateway failedWorkOrderEventGateway,
            ISnsGateway snsGateway,
            ILogger<RetryFailedWorkOrderEventUseCase> logger)
        {
            _failedWorkOrderEventGateway = failedWorkOrderEventGateway;
            _snsGateway = snsGateway;
            _logger = logger;
        }

        public async Task<FailedWorkOrderEvent> ExecuteAsync(int failedEventId)
        {
            var failedWorkOrderEvent = await _failedWorkOrderEventGateway.GetFailedWorkOrderEventAsync(failedEventId);

            if (failedWorkOrderEvent is null)
            {
                return null;
            }

            // Once resolved, a later event for the work order may have been processed, so replaying this one could overwrite it
            if (failedWorkOrderEvent.Status != PendingStatus)
            {
                throw new ResourceNotProcessableException($"Failed work order event {failedWorkOrderEvent.Id} is {failedWorkOrderEvent.Status}, so it cannot be retried");
            }

            var repairsTopicArn = Environment.GetEnvironmentVariable("REPAIRS_SNS_ARN");

            // Republish the original event as it was received, so the listener processes it exactly as before.
            // The listener resolves the failure if it succeeds, or records another attempt if it fails again.
            var messageGroupId = failedWorkOrderEvent.MessageGroupId ?? "fake";

            try
            {
                var originalEvent = JsonNode.Parse(failedWorkOrderEvent.MessageBody);

                await _snsGateway.Publish(originalEvent, repairsTopicArn, messageGroupId);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to republish failed work order event {FailedEventId} for work order {WorkOrderId}. TopicArn: {TopicArn}; MessageGroupId: {MessageGroupId}; Error: {ErrorMessage}",
                    failedWorkOrderEvent.Id, failedWorkOrderEvent.WorkOrderId, repairsTopicArn, messageGroupId, e.Message);
                throw;
            }

            _logger.LogInformation("Republished failed work order event {FailedEventId} for work order {WorkOrderId} to {TopicArn}",
                failedWorkOrderEvent.Id, failedWorkOrderEvent.WorkOrderId, repairsTopicArn);

            return failedWorkOrderEvent;
        }
    }
}
