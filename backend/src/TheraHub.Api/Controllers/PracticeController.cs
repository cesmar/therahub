using Microsoft.AspNetCore.Mvc;
using TheraHub.Api.Extensions;
using TheraHub.Application.Abstractions.Mediator;
using TheraHub.Application.Practices;

namespace TheraHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PracticeController(ISender sender) : ControllerBase
{
    [HttpPut("name")]
    public async Task<IActionResult> Rename(
        [FromBody] RenamePracticeRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.SendCommandAsync(new RenamePracticeCommand(request.Name), cancellationToken);
        return this.ToNoContentResult(result);
    }
}

public sealed record RenamePracticeRequest(string Name);
