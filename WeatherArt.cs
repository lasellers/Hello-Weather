using System.Drawing.Drawing2D;

namespace WeatherTray;

public static class WeatherArt
{
    public static Icon CreateTrayIcon(string condition, double? temperatureF)
    {
        using var bitmap = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        DrawCondition(graphics, new Rectangle(0, 0, 32, 32), condition, false);

        if (temperatureF is not null)
        {
            using var font = new Font("Segoe UI", 7, FontStyle.Bold);
            using var brush = new SolidBrush(Color.FromArgb(35, 35, 35));
            var text = Math.Round(temperatureF.Value).ToString("0");
            graphics.DrawString(text, font, brush, new PointF(1, 20));
        }

        return Icon.FromHandle(bitmap.GetHicon());
    }

    public static Bitmap CreateCurrentImage(string condition, double? temperatureF)
    {
        var bitmap = new Bitmap(220, 140);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        DrawSky(graphics, bitmap.Size, condition);
        DrawCondition(graphics, new Rectangle(18, 14, 118, 100), condition, true);

        using var tempFont = new Font("Segoe UI", 30, FontStyle.Bold);
        using var labelFont = new Font("Segoe UI", 10, FontStyle.Regular);
        using var white = new SolidBrush(Color.White);
        using var shadow = new SolidBrush(Color.FromArgb(90, 0, 0, 0));
        var temp = temperatureF is null ? "--" : $"{Math.Round(temperatureF.Value):0}°";
        DrawShadowedString(graphics, temp, tempFont, white, shadow, new PointF(132, 34));
        DrawShadowedString(graphics, condition, labelFont, white, shadow, new RectangleF(132, 82, 78, 42));
        return bitmap;
    }

    public static Bitmap CreateForecastImage(string condition)
    {
        var bitmap = new Bitmap(420, 240);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        DrawSky(graphics, bitmap.Size, condition);
        DrawCondition(graphics, new Rectangle(60, 30, 260, 170), condition, true);
        return bitmap;
    }

    private static void DrawSky(Graphics graphics, Size size, string condition)
    {
        var lower = condition.ToLowerInvariant();
        var top = lower.Contains("night") ? Color.FromArgb(28, 36, 72) : Color.FromArgb(70, 156, 218);
        var bottom = lower.Contains("rain") || lower.Contains("storm") ? Color.FromArgb(78, 99, 120) : Color.FromArgb(149, 210, 238);
        using var brush = new LinearGradientBrush(new Rectangle(Point.Empty, size), top, bottom, LinearGradientMode.Vertical);
        graphics.FillRectangle(brush, 0, 0, size.Width, size.Height);
    }

    private static void DrawCondition(Graphics graphics, Rectangle bounds, string condition, bool large)
    {
        var lower = condition.ToLowerInvariant();
        if (lower.Contains("snow"))
        {
            DrawCloud(graphics, bounds, large);
            DrawSnow(graphics, bounds);
        }
        else if (lower.Contains("thunder") || lower.Contains("storm"))
        {
            DrawCloud(graphics, bounds, large);
            DrawLightning(graphics, bounds);
            DrawRain(graphics, bounds);
        }
        else if (lower.Contains("rain") || lower.Contains("shower") || lower.Contains("drizzle"))
        {
            DrawCloud(graphics, bounds, large);
            DrawRain(graphics, bounds);
        }
        else if (lower.Contains("cloud") || lower.Contains("overcast") || lower.Contains("fog"))
        {
            if (lower.Contains("partly") || lower.Contains("mostly"))
            {
                DrawSun(graphics, bounds, large);
            }

            DrawCloud(graphics, bounds, large);
        }
        else
        {
            DrawSun(graphics, bounds, large);
        }
    }

    private static void DrawSun(Graphics graphics, Rectangle bounds, bool large)
    {
        var diameter = large ? bounds.Width / 2 : bounds.Width * 3 / 5;
        var x = bounds.Left + bounds.Width / 8;
        var y = bounds.Top + bounds.Height / 10;
        using var rayPen = new Pen(Color.FromArgb(255, 219, 87), Math.Max(2, bounds.Width / 26));
        var center = new PointF(x + diameter / 2f, y + diameter / 2f);
        for (var angle = 0; angle < 360; angle += 45)
        {
            var radians = angle * Math.PI / 180d;
            var inner = diameter * 0.65f;
            var outer = diameter * 0.9f;
            graphics.DrawLine(
                rayPen,
                center.X + (float)Math.Cos(radians) * inner / 2,
                center.Y + (float)Math.Sin(radians) * inner / 2,
                center.X + (float)Math.Cos(radians) * outer / 2,
                center.Y + (float)Math.Sin(radians) * outer / 2);
        }

        using var sunBrush = new SolidBrush(Color.FromArgb(255, 202, 40));
        graphics.FillEllipse(sunBrush, x, y, diameter, diameter);
    }

    private static void DrawCloud(Graphics graphics, Rectangle bounds, bool large)
    {
        var y = bounds.Top + bounds.Height / 3;
        var h = bounds.Height / 3;
        using var cloudBrush = new SolidBrush(Color.FromArgb(238, 245, 250));
        using var shadeBrush = new SolidBrush(Color.FromArgb(205, 220, 230));
        graphics.FillEllipse(cloudBrush, bounds.Left + bounds.Width / 12, y, bounds.Width / 3, h);
        graphics.FillEllipse(cloudBrush, bounds.Left + bounds.Width / 4, y - h / 2, bounds.Width / 3, h + h / 2);
        graphics.FillEllipse(cloudBrush, bounds.Left + bounds.Width / 2, y, bounds.Width / 3, h);
        graphics.FillRectangle(cloudBrush, bounds.Left + bounds.Width / 5, y + h / 3, bounds.Width * 3 / 5, h / 2);
        graphics.FillEllipse(shadeBrush, bounds.Left + bounds.Width / 5, y + h / 2, bounds.Width * 3 / 5, h / 2);
    }

    private static void DrawRain(Graphics graphics, Rectangle bounds)
    {
        using var pen = new Pen(Color.FromArgb(90, 180, 230), Math.Max(2, bounds.Width / 35));
        for (var i = 0; i < 5; i++)
        {
            var x = bounds.Left + bounds.Width / 4 + i * bounds.Width / 9;
            var y = bounds.Top + bounds.Height * 2 / 3;
            graphics.DrawLine(pen, x + bounds.Width / 18, y, x, y + bounds.Height / 5);
        }
    }

    private static void DrawSnow(Graphics graphics, Rectangle bounds)
    {
        using var brush = new SolidBrush(Color.White);
        for (var i = 0; i < 6; i++)
        {
            var x = bounds.Left + bounds.Width / 4 + i * bounds.Width / 11;
            var y = bounds.Top + bounds.Height * 2 / 3 + (i % 2) * bounds.Height / 10;
            graphics.FillEllipse(brush, x, y, Math.Max(3, bounds.Width / 16), Math.Max(3, bounds.Width / 16));
        }
    }

    private static void DrawLightning(Graphics graphics, Rectangle bounds)
    {
        Point[] points =
        [
            new(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2),
            new(bounds.Left + bounds.Width * 2 / 5, bounds.Top + bounds.Height * 3 / 4),
            new(bounds.Left + bounds.Width * 3 / 5, bounds.Top + bounds.Height * 2 / 3),
            new(bounds.Left + bounds.Width / 2, bounds.Bottom)
        ];
        using var brush = new SolidBrush(Color.FromArgb(255, 214, 10));
        graphics.FillPolygon(brush, points);
    }

    private static void DrawShadowedString(Graphics graphics, string text, Font font, Brush brush, Brush shadow, PointF point)
    {
        graphics.DrawString(text, font, shadow, point.X + 2, point.Y + 2);
        graphics.DrawString(text, font, brush, point);
    }

    private static void DrawShadowedString(Graphics graphics, string text, Font font, Brush brush, Brush shadow, RectangleF rectangle)
    {
        graphics.DrawString(text, font, shadow, new RectangleF(rectangle.X + 1, rectangle.Y + 1, rectangle.Width, rectangle.Height));
        graphics.DrawString(text, font, brush, rectangle);
    }
}
