# Hello Weather

A small Windows tray weather app written in C# and WinForms.

It asks Windows for the current latitude/longitude, then uses the official National Weather Service API:

- `points/{lat},{lon}` to discover the forecast grid for the location.
- The returned observation-stations URL to pick the nearest current-condition station.
- The returned hourly forecast URL for later weather.

If Windows location permission is denied or unavailable, the app falls back to Knoxville's McGhee Tyson airport coordinates (`KTYS`).

## Run

```powershell
dotnet run --project WeatherTray.csproj
```

The app starts in the system tray. Left-click the tray icon to open the weather window, or right-click it for Open, Refresh, and Exit.

## Build

```powershell
dotnet build WeatherTray.csproj
dotnet publish WeatherTray.csproj -c Release -o ..\..\outputs\HelloWeather
```

## Notes

The app is intentionally package-free. Weather artwork is drawn locally from the NWS condition text so it does not need bundled image assets.
