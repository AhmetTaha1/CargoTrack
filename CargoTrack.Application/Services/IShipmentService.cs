using CargoTrack.Application.DTOs;
using CargoTrack.Domain.Entities;

namespace CargoTrack.Application.Services;

public interface IShipmentService
{
    
    Task<PagedResult<Shipment>> GetPagedAsync(ShipmentQuery query);
    Task<Shipment?> GetByTrackingNumberAsync(string trackingNumber);
    Task<Shipment> CreateAsync(CreateShipmentRequest request);

    Task UpdateAsync(string trackingNumber,UpdateShipmentRequest request);
    Task UpdateStatusAsync(string trackingNumber,UpdateShipmentStatusRequest request);
    Task DeleteAsync(string trackingNumber);





}