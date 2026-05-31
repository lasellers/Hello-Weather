namespace WeatherTray;

public sealed class WeatherTrayContext : ApplicationContext
{
    private readonly NotifyIcon notifyIcon;
    private readonly NwsWeatherClient weatherClient = new();
    private readonly SystemLocationService locationService = new();
    private readonly System.Windows.Forms.Timer refreshTimer = new();
    private WeatherForm? weatherForm;
    private WeatherSnapshot? lastSnapshot;
    private CancellationTokenSource? refreshCancellation;

    public WeatherTrayContext()
    {
        notifyIcon = new NotifyIcon
        {
            Text = "Hello Weather finding your weather...",
            Icon = WeatherArt.CreateTrayIcon("Sunny", null),
            Visible = true,
            ContextMenuStrip = BuildMenu()
        };

        notifyIcon.MouseClick += OnNotifyIconClick;
        notifyIcon.DoubleClick += (_, _) => ShowWeatherWindow();

        refreshTimer.Interval = (int)TimeSpan.FromMinutes(20).TotalMilliseconds;
        refreshTimer.Tick += async (_, _) => await RefreshAsync(false);
        refreshTimer.Start();

        _ = RefreshAsync(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            refreshCancellation?.Cancel();
            refreshCancellation?.Dispose();
            refreshTimer.Dispose();
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            weatherClient.Dispose();
            weatherForm?.Dispose();
        }

        base.Dispose(disposing);
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open weather", null, (_, _) => ShowWeatherWindow());
        menu.Items.Add("Refresh", null, async (_, _) => await RefreshAsync(true));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        return menu;
    }

    private void OnNotifyIconClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ShowWeatherWindow();
        }
    }

    private void ShowWeatherWindow()
    {
        weatherForm ??= new WeatherForm();
        weatherForm.FormClosed += (_, _) => weatherForm = null;

        if (lastSnapshot is not null)
        {
            weatherForm.ShowWeather(lastSnapshot);
        }

        weatherForm.Show();
        weatherForm.Activate();
    }

    private async Task RefreshAsync(bool showErrors)
    {
        refreshCancellation?.Cancel();
        refreshCancellation?.Dispose();
        refreshCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        try
        {
            notifyIcon.Text = "Hello Weather refreshing local weather...";
            var (location, usedFallback) = await locationService.GetLocationAsync(refreshCancellation.Token);
            var snapshot = await weatherClient.GetWeatherAsync(location, usedFallback, refreshCancellation.Token);
            lastSnapshot = snapshot;
            notifyIcon.Icon = WeatherArt.CreateTrayIcon(snapshot.CurrentText, snapshot.TemperatureF);
            notifyIcon.Text = BuildTrayText(snapshot);
            weatherForm?.ShowWeather(snapshot);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            notifyIcon.Text = "Hello Weather could not refresh weather.";
            if (showErrors)
            {
                MessageBox.Show(ex.Message, "Hello Weather refresh failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private static string BuildTrayText(WeatherSnapshot snapshot)
    {
        var temp = snapshot.TemperatureF is null ? "--" : $"{Math.Round(snapshot.TemperatureF.Value):0}°F";
        var prefix = snapshot.UsedFallbackLocation ? "Fallback" : snapshot.StationId;
        var text = $"{prefix}: {temp}, {snapshot.CurrentText}";
        return text.Length <= 63 ? text : text[..60] + "...";
    }
}
