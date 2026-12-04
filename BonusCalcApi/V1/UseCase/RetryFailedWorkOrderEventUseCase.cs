using System;
using System.Threading.Tasks;
using BonusCalcApi.V1.Exceptions;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase.Interfaces;
using Microsoft.Extensions.Logging;

namespace BonusCalcApi.V1.UseCase
{
    public class RetryFailedWorkOrderEventUseCase : IRetryFailedWorkOrderEventUseCase
    {
        private const string PendingStatus = "Pending";

        private readonly IFailedWorkOrderEventGateway _failedWorkOrderEventGateway;
        private readonly IRepairsQueueGateway _repairsQueueGateway;
        private readonly ILogger<RetryFailedWorkOrderEventUseCase> _logger;

        public RetryFailedWorkOrderEventUseCase(
            IFailedWorkOrderEventGateway failedWorkOrderEventGateway,
            IRepairsQueueGateway repairsQueueGateway,
            ILogger<RetryFailedWorkOrderEventUseCase> logger)
        {
            _failedWorkOrderEventGateway = failedWorkOrderEventGateway;
            _repairsQueueGateway = repairsQueueGateway;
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

            // Send the original message back to the listener's queue as it was received, so it is processed exactly as before.
            // The listener resolves the failure if it succeeds, or records another attempt if it fails again.
            try
            {
                await _repairsQueueGateway.SendAsync(failedWorkOrderEvent);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to send failed work order event {FailedEventId} for work order {WorkOrderId} back to the listener queue. MessageGroupId: {MessageGroupId}; Error: {ErrorMessage}",
                    failedWorkOrderEvent.Id, failedWorkOrderEvent.WorkOrderId, failedWorkOrderEvent.MessageGroupId, e.Message);
                throw;
            }

            _logger.LogInformation("Sent failed work order event {FailedEventId} for work order {WorkOrderId} back to the listener queue",
                failedWorkOrderEvent.Id, failedWorkOrderEvent.WorkOrderId);

            return failedWorkOrderEvent;
        }
    }
}
