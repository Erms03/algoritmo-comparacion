using DiagramComparer.Api.Contracts;
using DiagramComparer.Core.Application;
using DiagramComparer.Core.Exceptions;
using DiagramComparer.Core.Models;
using Microsoft.AspNetCore.Mvc;

namespace DiagramComparer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CompareController(IDiagramComparisonFacade comparisonFacade) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(DiagramComparisonResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<DiagramComparisonResult> Compare([FromBody] CompareDiagramsRequest request)
    {
        if (request.Left is null || request.Right is null)
        {
            return BadRequest("The request must include both 'left' and 'right' diagrams.");
        }

        var result = comparisonFacade.Compare(request.Left, request.Right);
        return Ok(result);
    }

    [HttpPost("raw")]
    [ProducesResponseType(typeof(DiagramComparisonResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<DiagramComparisonResult> CompareRaw([FromBody] CompareRawDiagramsRequest request)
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
}
