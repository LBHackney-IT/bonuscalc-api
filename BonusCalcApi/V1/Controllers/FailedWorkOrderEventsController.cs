using System;
using Amazon.Runtime;
using Asp.Versioning;
using BonusCalcApi.V1.Boundary.Response;
using BonusCalcApi.V1.Exceptions;
using BonusCalcApi.V1.Factories;
using BonusCalcApi.V1.UseCase.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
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
        private readonly IRetryFailedWorkOrderEventUseCase _retryFailedWorkOrderEventUseCase;

        public FailedWorkOrderEventsController(
            IGetFailedWorkOrderEventsUseCase getFailedWorkOrderEventsUseCase,
            IRetryFailedWorkOrderEventUseCase retryFailedWorkOrderEventUseCase)
        {
            _getFailedWorkOrderEventsUseCase = getFailedWorkOrderEventsUseCase;
            _retryFailedWorkOrderEventUseCase = retryFailedWorkOrderEventUseCase;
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

        /// <summary>
        /// Sends a pending failed work order event back to bonuscalc-listener to be processed again.
        /// The listener resolves it if it succeeds, or records another attempt if it fails.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(FailedWorkOrderEventResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(int), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [Route("{failedEventId}/retry")]
        public async Task<IActionResult> RetryFailedWorkOrderEvent([FromRoute][Required] int failedEventId)
        {
            try
            {
                var failedWorkOrderEvent = await _retryFailedWorkOrderEventUseCase.ExecuteAsync(failedEventId);

                if (failedWorkOrderEvent is null)
                {
                    return NotFound(failedEventId);
                }

                return Ok(failedWorkOrderEvent.ToResponse());
            }
            catch (ResourceNotProcessableException e)
            {
                return Problem(
                    e.Message,
                    $"/api/v1/failed-work-order-events/{failedEventId}/retry",
                    StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity"
                );
            }
            catch (TimeoutException e)
            {
                return Problem(
                    $"{e.Message}. No response from the queue, which usually means a network problem rather than permissions.",
                    $"/api/v1/failed-work-order-events/{failedEventId}/retry",
                    StatusCodes.Status504GatewayTimeout, "Gateway Timeout"
                );
            }
            catch (AmazonServiceException e)
            {
                return Problem(
                    $"The queue rejected the message: {e.ErrorCode} (HTTP {(int) e.StatusCode}, request id {e.RequestId}). {e.Message}",
                    $"/api/v1/failed-work-order-events/{failedEventId}/retry",
                    StatusCodes.Status502BadGateway, "Bad Gateway"
                );
            }
            catch (AmazonClientException e)
            {
                return Problem(
                    $"Could not reach the queue: {e.InnerException?.Message ?? e.Message}",
                    $"/api/v1/failed-work-order-events/{failedEventId}/retry",
                    StatusCodes.Status502BadGateway, "Bad Gateway"
                );
            }
        }
    }
}
