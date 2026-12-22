using System.ComponentModel.DataAnnotations;
using CargoTrack.Domain.Entities;

namespace CargoTrack.Application.DTOs;

public class ShipmentQuery
{
    [Range(1, 1_000_000, ErrorMessage = "Sayfa numarası 1 ile 1.000.000 arasında olmalıdır")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Sayfa boyutu 1 ile 100 arasında olmalıdır")]
    public int PageSize { get; set; } = 20;

    [StringLength(50, ErrorMessage = "Şehir en fazla 50 karakter olabilir")]
    public string? City { get; set; }

    public ShipmentStatus? Status { get; set; }
}
