using Microsoft.EntityFrameworkCore;
using CargoTrack.Application.DTOs;
using CargoTrack.Application.Interfaces;
using CargoTrack.Domain.Entities;
using CargoTrack.Infrastructure.Data;

namespace CargoTrack.Infrastructure.Repositories;

public class ShipmentRepository : IShipmentRepository
{
    private readonly AppDbContext _context;

    public ShipmentRepository(AppDbContext context)
    {
        _context=context;
    }

    public async Task<PagedResult<Shipment>> GetPagedAsync(ShipmentQuery query)
    {
        var shipments = _context.Shipments.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim();
            shipments = shipments.Where(s => EF.Functions.ILike(s.ReceiverCity, city));
        }

        if (query.Status is not null)
            shipments = shipments.Where(s => s.Status == query.Status);

        var totalCount = await shipments.CountAsync();

        var items = await shipments
            .OrderByDescending(s => s.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<Shipment>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Shipment?> GetByTrackingNumberAsync(string trackingNumber)
    {
        return await _context.Shipments.FirstOrDefaultAsync(s=>s.TrackingNumber==trackingNumber);
    }

    public async Task<bool> TrackingNumberExistsAsync(string trackingNumber)
    {
        return await _context.Shipments.AnyAsync(s=>s.TrackingNumber==trackingNumber);
    }

    public void Add(Shipment shipment)
    {
        _context.Shipments.Add(shipment);
    }

    public void Remove(Shipment shipment)
    {
        _context.Shipments.Remove(shipment);
    }
    public async Task SaveChangesAsync()
    {
       await _context.SaveChangesAsync();
    }







}