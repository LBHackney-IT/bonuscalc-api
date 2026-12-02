using Asp.Versioning;
using BonusCalcApi.V1.Boundary.Response;
using BonusCalcApi.V1.Factories;
using BonusCalcApi.V1.UseCase.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BonusCalcApi.V1.Controllers
{
    [ApiController]
    [Route("api/v1/failed-work-order-events")]
    [Produces("application/json")]
    [ApiVersion("1.0")]
    public class FailedWorkOrderEventsController : BaseController
    {
        private readonly IGetFailedWorkOrderEventsUseCase _getFailedWorkOrderEventsUseCase;

        public FailedWorkOrderEventsController(IGetFailedWorkOrderEventsUseCase getFailedWorkOrderEventsUseCase)
        {
            _getFailedWorkOrderEventsUseCase = getFailedWorkOrderEventsUseCase;
        }

        /// <summary>
        /// Work order events that bonuscalc-listener could not process, most recent failure first.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<FailedWorkOrderEventResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetFailedWorkOrderEvents()
        {
            var failedWorkOrderEvents = await _getFailedWorkOrderEventsUseCase.ExecuteAsync();
            return Ok(failedWorkOrderEvents.Select(f => f.ToResponse()).ToList());
        }
    }
}
