using Microsoft.AspNetCore.Mvc;
using Weather.Api.Services;

namespace Weather.Api.Controllers;

[ApiController]
[Route("api/weather")]
public sealed class WeatherController : ControllerBase
{
    private readonly WeatherService _weatherService;

    public WeatherController(WeatherService weatherService)
    {
        _weatherService = weatherService;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var entries = await _weatherService.GetWeatherAsync(cancellationToken);
        return Ok(entries);
    }
}
