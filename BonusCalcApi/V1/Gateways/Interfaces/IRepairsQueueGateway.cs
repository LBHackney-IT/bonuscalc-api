using System.Threading.Tasks;
using BonusCalcApi.V1.Infrastructure;

namespace BonusCalcApi.V1.Gateways.Interfaces
{
    public interface IRepairsQueueGateway
    {
        /// <summary>
        /// Sends the failed event's original message back to the queue bonuscalc-listener reads from.
        /// </summary>
        Task SendAsync(FailedWorkOrderEvent failedWorkOrderEvent);
    }
}
