using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Domain;

namespace TradingPlatform.Controllers;

[Authorize(Policy = "ClientsAndAbove")]
[Route("api/v1/[controller]")]
[ApiController]
public class InstrumentsController(
    IInstrumentQueryService queryService,
    IInstrumentCommandService commandService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Instrument>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<Instrument>>> GetAll(CancellationToken ct) =>
        Ok(await queryService.GetAllAsync(ct));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType<Instrument>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Instrument>> Add(AddInstrumentRequest request, CancellationToken ct)
    {
        var instrument = await commandService.AddAsync(request, ct);
        return CreatedAtAction(nameof(GetAll), instrument);
    }

    /// <summary>
    /// Deactivates (soft-deletes) an instrument. The record is retained for trade history integrity.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Deactivate(int id, CancellationToken ct)
    {
        var found = await commandService.DeactivateAsync(id, ct);
        return found ? NoContent() : NotFound();
    }
}
