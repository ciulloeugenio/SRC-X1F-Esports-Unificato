using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using PedalCalibrator3Axis.Models;

namespace PedalCalibrator3Axis.Controls;

public sealed class TelemetryScope : FrameworkElement
{
    private readonly TelemetryHistory _history = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private bool _connected;
    public double Seconds { get; set; } = 5;
    public void Push(TelemetryReport report, HapticSignals? signals = null) { _history.Add(report, _clock.Elapsed.TotalSeconds, signals); if (!_history.Paused) InvalidateVisual(); }
    public void SetPaused(bool paused) { if (_history.Paused && !paused) _history.Clear(); _history.Paused = paused; InvalidateVisual(); }
    public void SetConnected(bool connected) { _connected = connected; if (connected) _history.Clear(); InvalidateVisual(); }
    public void Clear() { _history.Clear(); InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double w = ActualWidth, h = ActualHeight;
        if (w < 80 || h < 60) return;
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(11, 16, 25)), new Pen(new SolidColorBrush(Color.FromRgb(45, 58, 78)), 1), new Rect(0, 0, w, h), 6, 6);
        var muted = new SolidColorBrush(Color.FromRgb(139, 156, 182));
        void Label(string text, double x, double y, Brush color, double size = 10) => dc.DrawText(new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, color, VisualTreeHelper.GetDpi(this).PixelsPerDip), new Point(x, y));
        Label(L.T("TELEMETRIA LIVE"), 10, 4, Brushes.White);
        Brush[] colors = { new SolidColorBrush(Color.FromRgb(0, 255, 102)), new SolidColorBrush(Color.FromRgb(255, 90, 35)), new SolidColorBrush(Color.FromRgb(0, 229, 255)), new SolidColorBrush(Color.FromRgb(255, 220, 0)), new SolidColorBrush(Color.FromRgb(190, 90, 255)) };
        string[] names = { L.T("GAS"), L.T("FRENO"), L.T("FRIZIONE"), "ABS · ON/OFF", L.T("BLOCCAGGIO · %") };
        double legendX = 180;
        for (int i = 0; i < 5; i++)
        {
            Label(names[i], legendX, 4, colors[i]);
            legendX += new FormattedText(names[i], CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 10, colors[i], VisualTreeHelper.GetDpi(this).PixelsPerDip).Width + 18;
        }
        Label(_history.Paused ? L.T("FERMO") : _connected ? L.T("ACQUISIZIONE") : L.T("IN ATTESA DELLA PEDALIERA"), w - 200, 4, muted);
        var plot = new Rect(39, 23, w - 50, h - 42);
        var grid = new Pen(new SolidColorBrush(Color.FromRgb(30, 43, 61)), 0.7);
        for (int i = 0; i <= 4; i++)
        {
            double y = plot.Bottom - i * plot.Height / 4;
            dc.DrawLine(grid, new Point(plot.Left, y), new Point(plot.Right, y));
            Label($"{i * 25}%", 5, y - 6, muted, 9);
        }
        for (int i = 0; i <= 5; i++)
        {
            double x = plot.Left + i * plot.Width / 5;
            dc.DrawLine(grid, new Point(x, plot.Top), new Point(x, plot.Bottom));
            Label($"{-Seconds + i * Seconds / 5:0.#}s", x - 8, plot.Bottom + 3, muted, 9);
        }
        var samples = _history.Window(Seconds);
        double end = _history.LastTime;
        dc.PushClip(new RectangleGeometry(plot));
        for (int channel = 0; channel < 5; channel++)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                double previous = double.NegativeInfinity;
                foreach (var sample in samples)
                {
                    double? value = channel switch { 0 => sample.Gas, 1 => sample.Brake, 2 => sample.Clutch, 3 => sample.Abs, _ => sample.WheelLock };
                    if (!value.HasValue) { previous = double.NegativeInfinity; continue; }
                    var point = new Point(plot.Right - (end - sample.Time) * plot.Width / Seconds, plot.Bottom - value.Value * plot.Height);
                    if (sample.Time - previous > 0.2) context.BeginFigure(point, false, false);
                    else context.LineTo(point, true, false);
                    previous = sample.Time;
                }
            }
            dc.DrawGeometry(null, new Pen(colors[channel], 1.5), geometry);
        }
        dc.Pop();
    }
}
