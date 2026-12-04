using Microsoft.AspNetCore.Mvc;
using TheraHub.Api.Extensions;
using TheraHub.Application.Abstractions.Mediator;
using TheraHub.Application.Me;

namespace TheraHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MeController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await sender.SendQueryAsync(new GetMeQuery(), cancellationToken);
        return this.ToActionResult(result);
    }
}
