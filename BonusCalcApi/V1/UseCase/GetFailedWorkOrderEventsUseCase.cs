using System.Collections.Generic;
using System.Threading.Tasks;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using BonusCalcApi.V1.UseCase.Interfaces;

namespace BonusCalcApi.V1.UseCase
{
    public class GetFailedWorkOrderEventsUseCase : IGetFailedWorkOrderEventsUseCase
    {
        private readonly IFailedWorkOrderEventGateway _failedWorkOrderEventGateway;

        public GetFailedWorkOrderEventsUseCase(IFailedWorkOrderEventGateway failedWorkOrderEventGateway)
        {
            _failedWorkOrderEventGateway = failedWorkOrderEventGateway;
        }

        public async Task<IEnumerable<FailedWorkOrderEvent>> ExecuteAsync()
        {
            return await _failedWorkOrderEventGateway.GetFailedWorkOrderEventsAsync();
        }
    }
}
