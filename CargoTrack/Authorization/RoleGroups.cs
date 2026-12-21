

using CargoTrack.Domain.Entities;

namespace CargoTrack.Authorization;

public static class RoleGroups
{

    public const string Staff=$"{nameof(UserRole.Courier)},{nameof(UserRole.BranchStaff)},{nameof(UserRole.BranchManager)},{nameof(UserRole.Admin)}";

    public const string ShipmentEditors=$"{nameof(UserRole.BranchStaff)},{nameof(UserRole.BranchManager)},{nameof(UserRole.Admin)}";
    
    public const string Admin=nameof(UserRole.Admin);






}