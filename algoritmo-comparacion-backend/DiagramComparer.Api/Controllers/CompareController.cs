using DiagramComparer.Api.Contracts;
using DiagramComparer.Core.Application;
using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace DiagramComparer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CompareController(
    IDiagramComparisonFacade comparisonFacade,
    IOperationHistoryService historyService,
    ILogger<CompareController> logger) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(DiagramComparisonResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramComparisonResult>> Compare([FromBody] CompareDiagramsRequest request)
    {
        if (request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include both 'left' and 'right' diagrams.");
        }

        var result = comparisonFacade.Compare(request.Left, request.Right);
        await TryRecordAsync(OperationHistoryType.Compare, request, result);
        return Ok(result);
    }

    [HttpPost("raw")]
    [ProducesResponseType(typeof(DiagramComparisonResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramComparisonResult>> CompareRaw([FromBody] CompareRawDiagramsRequest request)
    {
        if (request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include both 'left' and 'right' diagrams.");
        }

        try
        {
            var result = comparisonFacade.Compare(
                new RawDiagramInput
                {
                    Format = request.Left.Format,
                    Content = request.Left.Content
                },
                new RawDiagramInput
                {
                    Format = request.Right.Format,
                    Content = request.Right.Content
                });

            await TryRecordAsync(OperationHistoryType.CompareRaw, request, result);
            return Ok(result);
        }
        catch (UnsupportedDiagramFormatException exception)
        {
            return BadRequest(new { message = exception.Message, format = exception.Format });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    private async Task TryRecordAsync(OperationHistoryType operationType, object request, object response)
    {
        try
        {
            await historyService.RecordAsync(operationType, request, response, HttpContext.RequestAborted);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to persist history for {OperationType}.", operationType);
        }
    }
}
