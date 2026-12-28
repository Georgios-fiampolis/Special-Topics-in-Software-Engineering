using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HotelChain.Application.DTOs.Reservations;
using HotelChain.Application.Interfaces;
using HotelChain.Domain.Enums;
using HotelChain.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelChain.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservationService;

    public ReservationsController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    [HttpGet("availability")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<AvailableRoomResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<AvailableRoomResponse>>> SearchAvailability(
        [FromQuery] int? hotelId,
        [FromQuery] DateOnly checkIn,
        [FromQuery] DateOnly checkOut,
        [FromQuery] int guests = 1,
        CancellationToken ct = default)
    {
        var rooms = await _reservationService.SearchAvailableRoomsAsync(hotelId, checkIn, checkOut, guests, ct);
        return Ok(rooms);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationResponse>> Create(
        [FromBody] CreateReservationRequest request,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var created = await _reservationService.CreateReservationAsync(userId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("my")]
    [Authorize]
    [ProducesResponseType(typeof(List<ReservationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ReservationResponse>>> GetMy(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var items = await _reservationService.GetMyReservationsAsync(userId, ct);
        return Ok(items);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(List<ReservationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<ReservationResponse>>> GetAll(
        [FromQuery] int? hotelId,
        [FromQuery] ReservationStatus? status,
        CancellationToken ct)
    {
        var items = await _reservationService.GetAllReservationsAsync(hotelId, status, ct);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReservationResponse>> GetById(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var item = await _reservationService.GetReservationByIdAsync(id, userId, isAdmin, ct);
        return Ok(item);
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationResponse>> Cancel(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var updated = await _reservationService.CancelReservationAsync(id, userId, isAdmin, ct);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReservationResponse>> UpdateStatus(
        int id,
        [FromBody] UpdateReservationStatusRequest request,
        CancellationToken ct)
    {
        var updated = await _reservationService.UpdateReservationStatusAsync(id, request.Status, ct);
        return Ok(updated);
    }

    private int GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(raw, out var userId))
            throw new UnauthorizedException("Invalid or missing user identifier claim.");

        return userId;
    }
}
