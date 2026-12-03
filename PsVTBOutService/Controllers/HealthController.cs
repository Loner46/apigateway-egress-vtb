using Microsoft.AspNetCore.Mvc;

namespace PsVTBOutService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            service = "ps-vtb-out-service",
            status = "healthy"
        });
    }
}
