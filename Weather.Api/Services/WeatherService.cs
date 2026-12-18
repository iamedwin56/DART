using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Weather.Api.Models;

namespace Weather.Api.Services;

public sealed class WeatherService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<WeatherService> _logger;
    private readonly string _datesPath;
    private readonly string _dataPath;

    public WeatherService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<WeatherService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;

        var projectRoot = ResolveProjectRoot();
        _datesPath = ResolvePath(projectRoot, "dates.txt");
        _dataPath = ResolvePath(projectRoot, "weather-data");
        Directory.CreateDirectory(_dataPath);
    }

    public async Task<IReadOnlyList<object>> GetWeatherAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_datesPath))
        {
            return [new { date = (string?)null, status = "error", error = $"dates.txt was not found at {_datesPath}" }];
        }

        var lines = await File.ReadAllLinesAsync(_datesPath, cancellationToken);
        var results = new List<object>();

        foreach (var line in lines)
        {
            var rawDate = line.Trim();
            if (string.IsNullOrWhiteSpace(rawDate))
            {
                continue;
            }

            if (!TryParseDate(rawDate, out var date))
            {
                results.Add(new
                {
                    date = rawDate,
                    minTemperature = (double?)null,
                    maxTemperature = (double?)null,
                    precipitation = (double?)null,
                    status = "error",
                    error = "Invalid date"
                });
                continue;
            }

            results.Add(await GetOrFetchEntryAsync(date, cancellationToken));
        }

        return results;
    }

    private async Task<WeatherEntry> GetOrFetchEntryAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var normalizedDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var filePath = Path.Combine(_dataPath, $"{normalizedDate}.json");

        if (File.Exists(filePath))
        {
            try
            {
                var cachedJson = await File.ReadAllTextAsync(filePath, cancellationToken);
                var cached = JsonSerializer.Deserialize<WeatherEntry>(cachedJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (cached is not null)
                {
                    return cached;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not read cached weather data for {Date}", normalizedDate);
            }
        }

        return await FetchAndCacheEntryAsync(date, filePath, cancellationToken);
    }

    private async Task<WeatherEntry> FetchAndCacheEntryAsync(
        DateOnly date,
        string filePath,
        CancellationToken cancellationToken)
    {
        var normalizedDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var latitude = _configuration["Weather:Latitude"] ?? "32.78";
        var longitude = _configuration["Weather:Longitude"] ?? "-96.8";
        var uri = $"https://archive-api.open-meteo.com/v1/archive" +
                  $"?latitude={latitude}&longitude={longitude}" +
                  $"&start_date={normalizedDate}&end_date={normalizedDate}" +
                  "&daily=temperature_2m_min,temperature_2m_max,precipitation_sum&timezone=auto";

        try
        {
            using var response = await _httpClient.GetAsync(uri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return CreateError(date,
                    $"Open-Meteo returned HTTP {(int)response.StatusCode}.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<OpenMeteoResponse>(stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);

            if (payload?.Daily is null)
            {
                return CreateError(date, "No daily weather data was returned.");
            }

            var entry = new WeatherEntry
            {
                Date = normalizedDate,
                MinTemperature = FirstOrNull(payload.Daily.Temperature2mMin),
                MaxTemperature = FirstOrNull(payload.Daily.Temperature2mMax),
                Precipitation = FirstOrNull(payload.Daily.PrecipitationSum),
                Status = "success"
            };

            if (entry.MinTemperature is null && entry.MaxTemperature is null && entry.Precipitation is null)
            {
                entry = new WeatherEntry
                {
                    Date = normalizedDate,
                    Status = "error",
                    Error = "Open-Meteo returned no values for this date."
                };
            }

            await WriteJsonAsync(filePath, entry, cancellationToken);
            return entry;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Weather API call failed for {Date}", normalizedDate);
            return CreateError(date, "Unable to reach the Open-Meteo API.");
        }
    }

    private static WeatherEntry CreateError(DateOnly date, string message)
    {
        return new WeatherEntry
        {
            Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Status = "error",
            Error = message
        };
    }

    private static async Task WriteJsonAsync(string filePath, WeatherEntry entry, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(entry, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json, cancellationToken);
    }

    private static double? FirstOrNull(IEnumerable<double>? values)
    {
        if (values is null)
        {
            return null;
        }

        var array = values as double[] ?? values.ToArray();
        return array.Length == 0 ? null : array[0];
    }

    private static bool TryParseDate(string input, out DateOnly date)
    {
        var formats = new[]
        {
            "MM/dd/yyyy",
            "MMMM d, yyyy",
            "MMM-d-yyyy"
        };

        return DateOnly.TryParseExact(input, formats,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static string ResolveProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "dates.txt")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    private static string ResolvePath(string projectRoot, string relativePath)
    {
        var candidate = Path.Combine(projectRoot, relativePath);
        if (Directory.Exists(projectRoot))
        {
            return candidate;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), relativePath);
    }

    private sealed class OpenMeteoResponse
    {
        public OpenMeteoDaily? Daily { get; set; }
    }

    private sealed class OpenMeteoDaily
    {
        [JsonPropertyName("temperature_2m_min")]
        public double[]? Temperature2mMin { get; set; }
        [JsonPropertyName("temperature_2m_max")]
        public double[]? Temperature2mMax { get; set; }
        [JsonPropertyName("precipitation_sum")]
        public double[]? PrecipitationSum { get; set; }
    }
}
