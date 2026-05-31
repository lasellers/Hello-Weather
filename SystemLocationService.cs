using Windows.Devices.Geolocation;

namespace WeatherTray;

public sealed class SystemLocationService
{
    public static readonly GeoPoint FallbackLocation = new(35.8110, -83.9940, "Knoxville / KTYS fallback");

    public async Task<(GeoPoint Location, bool UsedFallback)> GetLocationAsync(CancellationToken cancellationToken)
    {
        try
        {
            var access = await Geolocator.RequestAccessAsync();
            if (access != GeolocationAccessStatus.Allowed)
            {
                return (FallbackLocation, true);
            }

            var geolocator = new Geolocator
            {
                DesiredAccuracy = PositionAccuracy.Default,
                MovementThreshold = 1000
            };

            var positionTask = geolocator.GetGeopositionAsync(
                maximumAge: TimeSpan.FromMinutes(20),
                timeout: TimeSpan.FromSeconds(12)).AsTask(cancellationToken);

            var position = await positionTask;
            var point = position.Coordinate.Point.Position;
            return (new GeoPoint(point.Latitude, point.Longitude, "Current Windows location"), false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return (FallbackLocation, true);
        }
    }
}
