using HotelChain.Application.DTOs.Inventory;
using HotelChain.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelChain.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomTypesController : ControllerBase
{
    private readonly IRoomTypeService _roomTypeService;

    public RoomTypesController(IRoomTypeService roomTypeService)
    {
        _roomTypeService = roomTypeService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<RoomTypeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RoomTypeResponse>>> GetAll(CancellationToken ct)
    {
        var items = await _roomTypeService.GetRoomTypesAsync(ct);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RoomTypeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomTypeResponse>> GetById(int id, CancellationToken ct)
    {
        var item = await _roomTypeService.GetRoomTypeByIdAsync(id, ct);
        return Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RoomTypeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomTypeResponse>> Create([FromBody] CreateRoomTypeRequest request, CancellationToken ct)
    {
        var created = await _roomTypeService.CreateRoomTypeAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RoomTypeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomTypeResponse>> Update(int id, [FromBody] UpdateRoomTypeRequest request, CancellationToken ct)
    {
        var updated = await _roomTypeService.UpdateRoomTypeAsync(id, request, ct);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _roomTypeService.DeleteRoomTypeAsync(id, ct);
        return NoContent();
    }
}
