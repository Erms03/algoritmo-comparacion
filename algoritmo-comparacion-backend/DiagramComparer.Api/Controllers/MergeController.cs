using DiagramComparer.Api.Contracts;
using DiagramComparer.Core.Application;
using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace DiagramComparer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MergeController(
    IDiagramMergeFacade mergeFacade,
    IDiagramConflictResolutionFacade conflictResolutionFacade) : ControllerBase
{
    [HttpPost("analyze")]
    [ProducesResponseType(typeof(DiagramMergeAnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<DiagramMergeAnalysisResult> Analyze([FromBody] MergeAnalyzeRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        var result = mergeFacade.Analyze(request.Base, request.Left, request.Right);
        return Ok(result);
    }

    [HttpPost("raw/analyze")]
    [ProducesResponseType(typeof(DiagramMergeAnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<DiagramMergeAnalysisResult> AnalyzeRaw([FromBody] MergeAnalyzeRawRequest request)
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
    public ActionResult<DiagramMergeResolutionResult> Resolve([FromBody] MergeResolveRequest request)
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

        return Ok(result);
    }

    [HttpPost("resolve/recommended")]
    [ProducesResponseType(typeof(DiagramMergeResolutionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<DiagramMergeResolutionResult> ResolveRecommended([FromBody] MergeAnalyzeRequest request)
    {
        if (request.Base is null || request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include 'base', 'left', and 'right' diagrams.");
        }

        var result = conflictResolutionFacade.ResolveUsingRecommendations(request.Base, request.Left, request.Right);
        return Ok(result);
    }

    [HttpPost("raw/resolve")]
    [ProducesResponseType(typeof(DiagramMergeResolutionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<DiagramMergeResolutionResult> ResolveRaw([FromBody] MergeResolveRawRequest request)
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
    public ActionResult<DiagramMergeResolutionResult> ResolveRawRecommended([FromBody] MergeAnalyzeRawRequest request)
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
}
