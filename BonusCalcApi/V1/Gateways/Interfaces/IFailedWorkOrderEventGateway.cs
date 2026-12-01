using System.Collections.Generic;
using System.Threading.Tasks;
using BonusCalcApi.V1.Infrastructure;

namespace BonusCalcApi.V1.Gateways.Interfaces
{
    public interface IFailedWorkOrderEventGateway
    {
        public Task<IEnumerable<FailedWorkOrderEvent>> GetFailedWorkOrderEventsAsync();

        public Task<FailedWorkOrderEvent> GetFailedWorkOrderEventAsync(int id);
    }
}
