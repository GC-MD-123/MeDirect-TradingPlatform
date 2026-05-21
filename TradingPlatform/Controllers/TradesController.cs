using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TradingPlatform.Controllers;

[Authorize(Policy = "ClientsAndAbove")]
[Route("api/v1/[controller]")]
[ApiController]
public class TradesController(
    ITradeCommandService commandService,
    ITradeQueryService queryService) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = "ClientOnly")]
    [ProducesResponseType<TradeResult>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TradeResult>> Execute(ExecuteTradeRequest request)
    {
        var trade = await commandService.ExecuteTradeAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = Guid.Parse(trade.TradeId) }, trade);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TradeResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TradeResult>> GetById(Guid id)
    {
        var trade = await queryService.GetByIdAsync(id);
        return this.OkOrNotFound(trade);
    }

    [HttpGet]
    [ProducesResponseType<PagedResult<TradeResult>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<TradeResult>>> GetTradesList([FromQuery] PaginationParams pagination)
    {
        var result = await queryService.GetAllAsync(pagination);
        return Ok(result);
    }
}
