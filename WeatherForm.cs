namespace WeatherTray;

public sealed class WeatherForm : Form
{
    private readonly PictureBox currentImage = new();
    private readonly PictureBox forecastImage = new();
    private readonly Label titleLabel = new();
    private readonly Label currentLabel = new();
    private readonly Label detailsLabel = new();
    private readonly Label forecastTitleLabel = new();
    private readonly Label forecastDetailsLabel = new();

    public WeatherForm()
    {
        Text = "Hello Weather";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(720, 560);
        Size = new Size(760, 600);
        BackColor = Color.FromArgb(246, 248, 250);
        Font = new Font("Segoe UI", 10);

        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22),
            ColumnCount = 2,
            RowCount = 4
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        titleLabel.Dock = DockStyle.Fill;
        titleLabel.Font = new Font("Segoe UI Semibold", 16);
        titleLabel.ForeColor = Color.FromArgb(24, 32, 42);
        main.Controls.Add(titleLabel, 0, 0);
        main.SetColumnSpan(titleLabel, 2);

        currentImage.Dock = DockStyle.Fill;
        currentImage.SizeMode = PictureBoxSizeMode.CenterImage;
        currentImage.BackColor = Color.Transparent;
        main.Controls.Add(currentImage, 0, 1);

        var currentTextPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        currentTextPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
        currentTextPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
        currentLabel.Dock = DockStyle.Fill;
        currentLabel.Font = new Font("Segoe UI Semibold", 24);
        currentLabel.ForeColor = Color.FromArgb(24, 32, 42);
        detailsLabel.Dock = DockStyle.Fill;
        detailsLabel.ForeColor = Color.FromArgb(74, 84, 96);
        currentTextPanel.Controls.Add(currentLabel, 0, 0);
        currentTextPanel.Controls.Add(detailsLabel, 0, 1);
        main.Controls.Add(currentTextPanel, 1, 1);

        forecastTitleLabel.Dock = DockStyle.Fill;
        forecastTitleLabel.Font = new Font("Segoe UI Semibold", 14);
        forecastTitleLabel.ForeColor = Color.FromArgb(24, 32, 42);
        main.Controls.Add(forecastTitleLabel, 0, 2);
        main.SetColumnSpan(forecastTitleLabel, 2);

        forecastImage.Dock = DockStyle.Fill;
        forecastImage.SizeMode = PictureBoxSizeMode.Zoom;
        main.Controls.Add(forecastImage, 0, 3);

        forecastDetailsLabel.Dock = DockStyle.Fill;
        forecastDetailsLabel.ForeColor = Color.FromArgb(55, 65, 78);
        forecastDetailsLabel.Font = new Font("Segoe UI", 11);
        main.Controls.Add(forecastDetailsLabel, 1, 3);

        Controls.Add(main);
    }

    public void ShowWeather(WeatherSnapshot snapshot)
    {
        var temp = snapshot.TemperatureF is null ? "--" : $"{Math.Round(snapshot.TemperatureF.Value):0}°F";
        titleLabel.Text = $"{snapshot.LocationName} via {snapshot.StationId}";
        currentLabel.Text = $"{temp}  {snapshot.CurrentText}";
        detailsLabel.Text = string.Join("   ", new[]
        {
            snapshot.WindText,
            snapshot.RelativeHumidityText,
            snapshot.UsedFallbackLocation ? "Using KTYS fallback location" : $"Lat {snapshot.Coordinates.Latitude:0.0000}, Lon {snapshot.Coordinates.Longitude:0.0000}",
            $"Updated {snapshot.UpdatedAt.LocalDateTime:g}"
        }.Where(s => !string.IsNullOrWhiteSpace(s)));

        forecastTitleLabel.Text = $"Later: {snapshot.LaterPeriod.Name} ({snapshot.LaterPeriod.StartTime.LocalDateTime:t})";
        forecastDetailsLabel.Text = $"{snapshot.LaterPeriod.TemperatureF}°{snapshot.LaterPeriod.TemperatureUnit}  {snapshot.LaterPeriod.ShortForecast}"
            + Environment.NewLine + Environment.NewLine
            + snapshot.LaterPeriod.DetailedForecast
            + (string.IsNullOrWhiteSpace(snapshot.LaterPeriod.WindText) ? string.Empty : Environment.NewLine + Environment.NewLine + snapshot.LaterPeriod.WindText);

        currentImage.Image?.Dispose();
        forecastImage.Image?.Dispose();
        currentImage.Image = WeatherArt.CreateCurrentImage(snapshot.CurrentText, snapshot.TemperatureF);
        forecastImage.Image = WeatherArt.CreateForecastImage(snapshot.LaterPeriod.ShortForecast);
    }
}
