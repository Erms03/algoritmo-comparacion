using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace DiagramComparer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HistoryController(IOperationHistoryService historyService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<OperationHistorySummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyCollection<OperationHistorySummary>>> List(
        [FromQuery] int limit = 20,
        [FromQuery] string? operationType = null)
    {
        if (!TryParseOperationType(operationType, out var parsedType))
        {
            return BadRequest(new { message = $"Unsupported operation type '{operationType}'." });
        }

        var result = await historyService.ListAsync(limit, parsedType, HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(OperationHistoryEntry), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OperationHistoryEntry>> GetById(string id)
    {
        var result = await historyService.GetByIdAsync(id, HttpContext.RequestAborted);
        return result is null ? NotFound() : Ok(result);
    }

    private static bool TryParseOperationType(string? rawValue, out OperationHistoryType? operationType)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            operationType = null;
            return true;
        }

        var success = Enum.TryParse<OperationHistoryType>(rawValue, ignoreCase: true, out var parsed);
        operationType = success ? parsed : null;
        return success;
    }
}
