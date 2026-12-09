using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BonusCalcApi.V1.Gateways.Interfaces;
using BonusCalcApi.V1.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BonusCalcApi.V1.Gateways
{
    public class FailedWorkOrderEventGateway : IFailedWorkOrderEventGateway
    {
        private readonly BonusCalcContext _context;

        public FailedWorkOrderEventGateway(BonusCalcContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<FailedWorkOrderEvent>> GetFailedWorkOrderEventsAsync()
        {
            return await _context.FailedWorkOrderEvents
                .OrderByDescending(f => f.LastFailedAt)
                .ToListAsync();
        }

        public async Task<FailedWorkOrderEvent> GetFailedWorkOrderEventAsync(int id)
        {
            return await _context.FailedWorkOrderEvents.FindAsync(id);
        }
    }
}
