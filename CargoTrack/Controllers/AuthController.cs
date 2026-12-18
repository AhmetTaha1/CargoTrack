
using CargoTrack.Application.DTOs;
using CargoTrack.Application.Services;
using CargoTrack.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CargoTrack.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService=authService;
    }


    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user=await _authService.RegisterAsync(request);
        return StatusCode(StatusCodes.Status201Created,user);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var response=await _authService.LoginAsync(request);
        return Ok(response);
    }

    [HttpPost("users")]
    [Authorize(Roles =RoleGroups.Admin)]
    public async Task<IActionResult> CreateUser(CreateUserRequest request)
    {
        var user=await _authService.CreateStaffAsync(request);
        return StatusCode(StatusCodes.Status201Created, user);
    }

}