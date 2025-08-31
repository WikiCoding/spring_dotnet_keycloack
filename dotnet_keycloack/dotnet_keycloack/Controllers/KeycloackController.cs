using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnet_keycloack.Controllers;

[Route("/")]
[ApiController]
public class KeycloakController : ControllerBase
{
    [HttpGet("public")]
    public IActionResult GetSecureData()
    {
        return Ok("This is a secure endpoint!");
    }

    [HttpGet("admin/hello")]
    [Authorize(Roles = "ADMIN")]
    public IActionResult GetAdminData()
    {
        return Ok("This is an admin-only endpoint!");
    }

    [HttpGet("user/hello")]
    [Authorize(Roles = "user")]
    public IActionResult GetUserData()
    {
        return Ok("This is a user-only endpoint!");
    }
}
