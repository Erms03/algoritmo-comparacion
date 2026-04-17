using DiagramComparer.Api.Contracts;
using DiagramComparer.Core.Application;
using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace DiagramComparer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MergeController(
    IDiagramMergeFacade mergeFacade,
    IDiagramConflictResolutionFacade conflictResolutionFacade,
    IOperationHistoryService historyService,
    ILogger<MergeController> logger) : ControllerBase
{
    [HttpPost("analyze")]
    [ProducesResponseType(typeof(DiagramMergeAnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramMergeAnalysisResult>> Analyze([FromBody] MergeAnalyzeRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        var result = mergeFacade.Analyze(request.Base, request.Left, request.Right);
        await TryRecordAsync(OperationHistoryType.MergeAnalyze, request, result);
        return Ok(result);
    }

    [HttpPost("raw/analyze")]
    [ProducesResponseType(typeof(DiagramMergeAnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramMergeAnalysisResult>> AnalyzeRaw([FromBody] MergeAnalyzeRawRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        try
        {
            var result = mergeFacade.Analyze(
                new RawDiagramInput
                {
                    Format = request.Base.Format,
                    Content = request.Base.Content
                },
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

            await TryRecordAsync(OperationHistoryType.MergeAnalyzeRaw, request, result);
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

    [HttpPost("resolve")]
    [ProducesResponseType(typeof(DiagramMergeResolutionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramMergeResolutionResult>> Resolve([FromBody] MergeResolveRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        var result = conflictResolutionFacade.Resolve(
            request.Base,
            request.Left,
            request.Right,
            ParseChoices(request.NodeChoices),
            ParseChoices(request.EdgeChoices));

        await TryRecordAsync(OperationHistoryType.MergeResolve, request, result);
        return Ok(result);
    }

    [HttpPost("resolve/recommended")]
    [ProducesResponseType(typeof(DiagramMergeResolutionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramMergeResolutionResult>> ResolveRecommended([FromBody] MergeAnalyzeRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        var result = conflictResolutionFacade.ResolveUsingRecommendations(request.Base, request.Left, request.Right);
        await TryRecordAsync(OperationHistoryType.MergeResolveRecommended, request, result);
        return Ok(result);
    }

    [HttpPost("raw/resolve")]
    [ProducesResponseType(typeof(DiagramMergeResolutionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramMergeResolutionResult>> ResolveRaw([FromBody] MergeResolveRawRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        try
        {
            var result = conflictResolutionFacade.Resolve(
                new RawDiagramInput
                {
                    Format = request.Base.Format,
                    Content = request.Base.Content
                },
                new RawDiagramInput
                {
                    Format = request.Left.Format,
                    Content = request.Left.Content
                },
                new RawDiagramInput
                {
                    Format = request.Right.Format,
                    Content = request.Right.Content
                },
                ParseChoices(request.NodeChoices),
                ParseChoices(request.EdgeChoices));

            await TryRecordAsync(OperationHistoryType.MergeResolveRaw, request, result);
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

    [HttpPost("raw/resolve/recommended")]
    [ProducesResponseType(typeof(DiagramMergeResolutionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiagramMergeResolutionResult>> ResolveRawRecommended([FromBody] MergeAnalyzeRawRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        try
        {
            var result = conflictResolutionFacade.ResolveUsingRecommendations(
                new RawDiagramInput
                {
                    Format = request.Base.Format,
                    Content = request.Base.Content
                },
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

            await TryRecordAsync(OperationHistoryType.MergeResolveRawRecommended, request, result);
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

    private static IReadOnlyCollection<ConflictResolutionChoice> ParseChoices(IEnumerable<ConflictResolutionChoiceContract> contracts)
    {
        return contracts
            .Select(contract => new ConflictResolutionChoice(
                contract.ElementKey,
                Enum.Parse<MergeResolutionStrategy>(contract.Strategy, ignoreCase: true),
                contract.PropertyName))
            .ToArray();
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
