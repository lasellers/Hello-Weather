namespace WeatherTray;

public sealed record WeatherSnapshot(
    string LocationName,
    string StationId,
    GeoPoint Coordinates,
    bool UsedFallbackLocation,
    DateTimeOffset UpdatedAt,
    double? TemperatureF,
    string CurrentText,
    string? WindText,
    string? RelativeHumidityText,
    ForecastPeriod LaterPeriod);

public sealed record ForecastPeriod(
    string Name,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    int? TemperatureF,
    string TemperatureUnit,
    string ShortForecast,
    string DetailedForecast,
    string? WindText,
    Uri? IconUri);

public sealed record GeoPoint(double Latitude, double Longitude, string Label);
