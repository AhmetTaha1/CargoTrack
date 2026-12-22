using CargoTrack.Application.DTOs;
using CargoTrack.Domain.Entities;

namespace CargoTrack.Application.Interfaces;

public interface IShipmentRepository
{
    Task<PagedResult<Shipment>> GetPagedAsync(ShipmentQuery query);
    Task<Shipment?> GetByTrackingNumberAsync(string trackingNumber);
    Task<bool> TrackingNumberExistsAsync(string trackingNumber);
    void Add(Shipment shipment);
    void Remove(Shipment shipment);
    Task SaveChangesAsync();
    






}