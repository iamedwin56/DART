namespace Weather.Api.Models;

public sealed class WeatherEntry
{
    public string Date { get; init; } = string.Empty;
    public double? MinTemperature { get; init; }
    public double? MaxTemperature { get; init; }
    public double? Precipitation { get; init; }
    public string Status { get; init; } = "success";
    public string? Error { get; init; }
}
