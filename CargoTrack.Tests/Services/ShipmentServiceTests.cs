using CargoTrack.Application.DTOs;
using CargoTrack.Application.Exceptions;
using CargoTrack.Application.Interfaces;
using CargoTrack.Application.Services;
using CargoTrack.Domain.Entities;
using Moq;

namespace CargoTrack.Tests.Services;

public class ShipmentServiceTests
{
    private const string TrackingNumber = "TR123456";

    private readonly Mock<IShipmentRepository> _repository = new();
    private readonly ShipmentService _service;

    public ShipmentServiceTests()
    {
        _service = new ShipmentService(_repository.Object);
    }

    private Shipment GivenShipment(ShipmentStatus status)
    {
        var shipment = new Shipment
        {
            TrackingNumber = TrackingNumber,
            SenderCity = "Ankara",
            ReceiverCity = "Van",
            Status = status
        };
        _repository.Setup(r => r.GetByTrackingNumberAsync(TrackingNumber)).ReturnsAsync(shipment);
        return shipment;
    }

    [Fact]
    public async Task CreateAsync_NewShipment_StartsAsReceivedWithTrackingNumber()
    {
        _repository.Setup(r => r.TrackingNumberExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        var request = new CreateShipmentRequest { SenderCity = "Ankara", ReceiverCity = "Van" };

        var shipment = await _service.CreateAsync(request);

        Assert.Equal(ShipmentStatus.Received, shipment.Status);
        Assert.Matches(@"^TR\d{6}$", shipment.TrackingNumber);
        Assert.Equal("Ankara", shipment.SenderCity);
        Assert.Equal("Van", shipment.ReceiverCity);
        _repository.Verify(r => r.Add(shipment), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_TrackingNumberTaken_GeneratesAnotherOne()
    {
        _repository.SetupSequence(r => r.TrackingNumberExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);
        var request = new CreateShipmentRequest { SenderCity = "Ankara", ReceiverCity = "Van" };

        await _service.CreateAsync(request);

        _repository.Verify(r => r.TrackingNumberExistsAsync(It.IsAny<string>()), Times.Exactly(2));
    }

    [Fact]
    public async Task UpdateAsync_ShipmentNotFound_ThrowsNotFound()
    {
        _repository.Setup(r => r.GetByTrackingNumberAsync(TrackingNumber)).ReturnsAsync((Shipment?)null);

        var act = () => _service.UpdateAsync(TrackingNumber, new UpdateShipmentRequest());

        await Assert.ThrowsAsync<NotFoundException>(act);
    }

    [Fact]
    public async Task UpdateAsync_DeliveredShipment_ThrowsConflict()
    {
        GivenShipment(ShipmentStatus.Delivered);

        var act = () => _service.UpdateAsync(TrackingNumber, new UpdateShipmentRequest());

        await Assert.ThrowsAsync<ConflictException>(act);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ValidShipment_UpdatesCities()
    {
        var shipment = GivenShipment(ShipmentStatus.InTransit);
        var request = new UpdateShipmentRequest { SenderCity = "İzmir", ReceiverCity = "Bursa" };

        await _service.UpdateAsync(TrackingNumber, request);

        Assert.Equal("İzmir", shipment.SenderCity);
        Assert.Equal("Bursa", shipment.ReceiverCity);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(ShipmentStatus.Received, ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.Received, ShipmentStatus.Delivered)]
    [InlineData(ShipmentStatus.OutForDelivery, ShipmentStatus.Delivered)]
    public async Task UpdateStatusAsync_ForwardStatus_UpdatesStatus(ShipmentStatus current, ShipmentStatus next)
    {
        var shipment = GivenShipment(current);

        await _service.UpdateStatusAsync(TrackingNumber, new UpdateShipmentStatusRequest { Status = next });

        Assert.Equal(next, shipment.Status);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.Received)]
    [InlineData(ShipmentStatus.Delivered, ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.InTransit, ShipmentStatus.InTransit)]
    public async Task UpdateStatusAsync_BackwardOrSameStatus_ThrowsConflict(ShipmentStatus current, ShipmentStatus next)
    {
        var shipment = GivenShipment(current);

        var act = () => _service.UpdateStatusAsync(TrackingNumber, new UpdateShipmentStatusRequest { Status = next });

        await Assert.ThrowsAsync<ConflictException>(act);
        Assert.Equal(current, shipment.Status);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ReceivedShipment_RemovesIt()
    {
        var shipment = GivenShipment(ShipmentStatus.Received);

        await _service.DeleteAsync(TrackingNumber);

        _repository.Verify(r => r.Remove(shipment), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(ShipmentStatus.InTransit)]
    [InlineData(ShipmentStatus.OutForDelivery)]
    [InlineData(ShipmentStatus.Delivered)]
    public async Task DeleteAsync_ShipmentNotReceived_ThrowsConflict(ShipmentStatus status)
    {
        GivenShipment(status);

        var act = () => _service.DeleteAsync(TrackingNumber);

        await Assert.ThrowsAsync<ConflictException>(act);
        _repository.Verify(r => r.Remove(It.IsAny<Shipment>()), Times.Never);
    }
}
