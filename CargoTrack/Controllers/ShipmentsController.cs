using CargoTrack.Application.DTOs;
using CargoTrack.Application.Exceptions;
using CargoTrack.Application.Services;
using CargoTrack.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CargoTrack.Controllers;

[ApiController]
[Route("api/shipments")]
[Authorize(Roles = RoleGroups.Staff)]
public class ShipmentsController : ControllerBase
{
    private readonly IShipmentService _shipmentService;
    public ShipmentsController(IShipmentService shipmentService)
    {

        _shipmentService = shipmentService;
    }


    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _shipmentService.GetAllAsync());
    }

    [HttpGet("{trackingNumber}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByTrackingNumber(string trackingNumber)
    {
        var shipment = await _shipmentService.GetByTrackingNumberAsync(trackingNumber);

        if (shipment is null)
            return NotFound();

        return Ok(shipment);

    }

    [HttpPost]
    [Authorize(Roles = RoleGroups.ShipmentEditors)]
    public async Task<IActionResult> Create(CreateShipmentRequest request)
    {

        var shipment = await _shipmentService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetByTrackingNumber),
            new { trackingNumber = shipment.TrackingNumber }, shipment
        );
    }

    [HttpPut("{trackingNumber}")]
    [Authorize(Roles = RoleGroups.ShipmentEditors)]

    public async Task<IActionResult> Update(string trackingNumber, UpdateShipmentRequest request)
    {

        await _shipmentService.UpdateAsync(trackingNumber, request);
        return NoContent();


    }

    [HttpDelete("{trackingNumber}")]
    [Authorize(Roles = RoleGroups.ShipmentEditors)]

    public async Task<IActionResult> Delete(string trackingNumber)
    {

        await _shipmentService.DeleteAsync(trackingNumber);
        return NoContent();

    }

    [HttpPatch("{trackingNumber}/status")]
    public async Task<IActionResult> UpdateStatus(string trackingNumber, UpdateShipmentStatusRequest request)
    {

        await _shipmentService.UpdateStatusAsync(trackingNumber, request);
        return NoContent();



    }


    [HttpGet("search")]
    public async Task<IActionResult> Search(string city)
    {

        return Ok(await _shipmentService.SearchAsync(city));
    }









}