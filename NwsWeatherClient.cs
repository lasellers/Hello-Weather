using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace WeatherTray;

public sealed class NwsWeatherClient : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient httpClient = new();

    public NwsWeatherClient()
    {
        httpClient.BaseAddress = new Uri("https://api.weather.gov/");
        httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("HelloWeather", "1.0"));
        httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("(local Codex experiment; contact: user@example.local)"));
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/geo+json"));
    }

    public async Task<WeatherSnapshot> GetWeatherAsync(GeoPoint location, bool usedFallbackLocation, CancellationToken cancellationToken)
    {
        var point = await GetJsonAsync<PointResponse>(
            $"points/{FormatCoordinate(location.Latitude)},{FormatCoordinate(location.Longitude)}",
            cancellationToken);

        var stationId = await GetNearestStationIdAsync(point, cancellationToken);

        var forecastTask = GetJsonFromUriAsync<ForecastResponse>(
            RequiredUri(point.Properties.ForecastHourly, "NWS point response did not include an hourly forecast URL."),
            cancellationToken);

        var observationTask = GetJsonAsync<ObservationResponse>(
            $"stations/{stationId}/observations/latest",
            cancellationToken);

        await Task.WhenAll(forecastTask, observationTask);

        var forecast = await forecastTask;
        var observation = await observationTask;
        var later = PickLaterPeriod(forecast.Properties.Periods);

        return new WeatherSnapshot(
            point.Properties.RelativeLocation?.Properties?.City is { Length: > 0 } city
                ? $"{city}, {point.Properties.RelativeLocation?.Properties?.State}"
                : location.Label,
            stationId,
            location,
            usedFallbackLocation,
            observation.Properties.Timestamp ?? DateTimeOffset.Now,
            CelsiusToFahrenheit(observation.Properties.Temperature?.Value),
            observation.Properties.TextDescription ?? later.ShortForecast,
            FormatWind(observation.Properties.WindSpeed?.Value, observation.Properties.WindDirection?.Value),
            FormatHumidity(observation.Properties.RelativeHumidity?.Value),
            later);
    }

    public void Dispose() => httpClient.Dispose();

    private async Task<string> GetNearestStationIdAsync(PointResponse point, CancellationToken cancellationToken)
    {
        var stationsUri = RequiredUri(point.Properties.ObservationStations, "NWS point response did not include observation stations.");
        var stations = await GetJsonFromUriAsync<ObservationStationsResponse>(stationsUri, cancellationToken);
        return stations.Features
            .Select(feature => feature.Properties.StationIdentifier)
            .FirstOrDefault(id => !string.IsNullOrWhiteSpace(id))
            ?? throw new InvalidOperationException("NWS returned no nearby observation stations.");
    }

    private async Task<T> GetJsonAsync<T>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(relativeUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException($"NWS returned an empty response for {relativeUrl}.");
    }

    private async Task<T> GetJsonFromUriAsync<T>(Uri uri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException($"NWS returned an empty response for {uri}.");
    }

    private static Uri RequiredUri(string? value, string message) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) ? uri : throw new InvalidOperationException(message);

    private static string FormatCoordinate(double coordinate) =>
        Math.Round(coordinate, 4).ToString("0.####", CultureInfo.InvariantCulture);

    private static ForecastPeriod PickLaterPeriod(IReadOnlyList<NwsForecastPeriod> periods)
    {
        if (periods.Count == 0)
        {
            throw new InvalidOperationException("NWS returned no hourly forecast periods.");
        }

        var target = DateTimeOffset.Now.AddHours(8);
        var period = periods.FirstOrDefault(p => p.StartTime <= target && target < p.EndTime)
            ?? periods.Skip(Math.Min(8, periods.Count - 1)).First();

        return new ForecastPeriod(
            period.Name,
            period.StartTime,
            period.EndTime,
            period.Temperature,
            period.TemperatureUnit ?? "F",
            period.ShortForecast ?? "Forecast unavailable",
            period.DetailedForecast ?? period.ShortForecast ?? "Forecast unavailable",
            string.Join(" ", new[] { period.WindDirection, period.WindSpeed }.Where(s => !string.IsNullOrWhiteSpace(s))),
            Uri.TryCreate(period.Icon, UriKind.Absolute, out var iconUri) ? iconUri : null);
    }

    private static double? CelsiusToFahrenheit(double? celsius) =>
        celsius is null ? null : Math.Round((celsius.Value * 9d / 5d) + 32d, 1);

    private static string? FormatHumidity(double? value) =>
        value is null ? null : $"{Math.Round(value.Value):0}% humidity";

    private static string? FormatWind(double? metersPerSecond, double? degrees)
    {
        if (metersPerSecond is null)
        {
            return null;
        }

        var mph = metersPerSecond.Value * 2.23693629;
        var direction = degrees is null ? string.Empty : DegreesToCompass(degrees.Value) + " ";
        return $"{direction}{Math.Round(mph):0} mph wind";
    }

    private static string DegreesToCompass(double degrees)
    {
        string[] points = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];
        return points[(int)Math.Round(((degrees % 360) / 45), MidpointRounding.AwayFromZero) % 8];
    }

    private sealed record PointResponse(PointProperties Properties);
    private sealed record PointProperties(string? ForecastHourly, string? ObservationStations, RelativeLocation? RelativeLocation);
    private sealed record RelativeLocation(RelativeLocationProperties Properties);
    private sealed record RelativeLocationProperties(string? City, string? State);

    private sealed record ObservationStationsResponse(IReadOnlyList<ObservationStationFeature> Features);
    private sealed record ObservationStationFeature(ObservationStationProperties Properties);
    private sealed record ObservationStationProperties(string? StationIdentifier);

    private sealed record ObservationResponse(ObservationProperties Properties);
    private sealed record ObservationProperties(
        DateTimeOffset? Timestamp,
        string? TextDescription,
        QuantitativeValue? Temperature,
        QuantitativeValue? WindSpeed,
        QuantitativeValue? WindDirection,
        QuantitativeValue? RelativeHumidity);

    private sealed record QuantitativeValue(double? Value);

    private sealed record ForecastResponse(ForecastProperties Properties);
    private sealed record ForecastProperties(IReadOnlyList<NwsForecastPeriod> Periods);
    private sealed record NwsForecastPeriod(
        string Name,
        DateTimeOffset StartTime,
        DateTimeOffset EndTime,
        int? Temperature,
        string? TemperatureUnit,
        string? WindSpeed,
        string? WindDirection,
        string? Icon,
        string? ShortForecast,
        string? DetailedForecast);
}
