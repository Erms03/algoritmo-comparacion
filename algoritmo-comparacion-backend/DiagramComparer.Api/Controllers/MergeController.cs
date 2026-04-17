using DiagramComparer.Api.Contracts;
using DiagramComparer.Core.Models;
using DiagramComparer.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace DiagramComparer.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MergeController(IMergeAnalysisService mergeAnalysisService) : ControllerBase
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

        var result = mergeAnalysisService.Analyze(request.Base, request.Left, request.Right);
        return Ok(result);
    }
}
