using HotelChain.Application.DTOs.Inventory;
using HotelChain.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelChain.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HotelsController : ControllerBase
{
    private readonly IHotelService _hotelService;

    public HotelsController(IHotelService hotelService)
    {
        _hotelService = hotelService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<HotelResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HotelResponse>>> GetAll(
        [FromQuery] string? city,
        [FromQuery] int? minStars,
        CancellationToken ct)
    {
        var hotels = await _hotelService.GetHotelsAsync(city, minStars, ct);
        return Ok(hotels);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(HotelResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HotelResponse>> GetById(int id, CancellationToken ct)
    {
        var hotel = await _hotelService.GetHotelByIdAsync(id, ct);
        return Ok(hotel);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(HotelResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<HotelResponse>> Create([FromBody] CreateHotelRequest request, CancellationToken ct)
    {
        var created = await _hotelService.CreateHotelAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(HotelResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HotelResponse>> Update(int id, [FromBody] UpdateHotelRequest request, CancellationToken ct)
    {
        var updated = await _hotelService.UpdateHotelAsync(id, request, ct);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _hotelService.DeleteHotelAsync(id, ct);
        return NoContent();
    }
}
