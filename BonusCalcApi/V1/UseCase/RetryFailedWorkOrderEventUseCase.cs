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
        private const string ResolvedStatus = "Resolved";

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
            var failedEvent = await _failedWorkOrderEventGateway.GetFailedWorkOrderEventAsync(failedEventId);

            if (failedEvent is null) return null;

            EnsureCanBeRetried(failedEvent);

            await _repairsQueueGateway.SendAsync(failedEvent);

            _logger.LogInformation("Sent failed work order event {FailedEventId} for work order {WorkOrderId} back to the listener queue",
                failedEvent.Id, failedEvent.WorkOrderId);

            return failedEvent;
        }

        // A later event may have been processed since, so replaying a resolved one could overwrite it
        private static void EnsureCanBeRetried(FailedWorkOrderEvent failedEvent)
        {
            if (failedEvent.Status == ResolvedStatus)
            {
                throw new ResourceNotProcessableException(
                    $"Failed work order event {failedEvent.Id} is {failedEvent.Status}, so it cannot be retried");
            }
        }
    }
}
