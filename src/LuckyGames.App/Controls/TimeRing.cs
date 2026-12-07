using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LuckyGames.App.Controls;

public enum TimeTone
{
    Calm,
    Play,
    Warn,
    Stop
}

public class TimeRing : Control
{
    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<TimeRing, double>(nameof(Progress));

    public static readonly StyledProperty<TimeTone> ToneProperty =
        AvaloniaProperty.Register<TimeRing, TimeTone>(nameof(Tone));

    private static readonly IBrush Track = new SolidColorBrush(Color.Parse("#243044"));
    private static readonly IBrush Calm = new SolidColorBrush(Color.Parse("#2DD4BF"));
    private static readonly IBrush Play = new SolidColorBrush(Color.Parse("#F5A524"));
    private static readonly IBrush Stop = new SolidColorBrush(Color.Parse("#FB7185"));

    static TimeRing()
    {
        AffectsRender<TimeRing>(ProgressProperty, ToneProperty);
    }

    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public TimeTone Tone
    {
        get => GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        if (size <= 0)
            return;

        const double thickness = 14;
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = (size - thickness) / 2;
        var trackPen = new Pen(Track, thickness) { LineCap = PenLineCap.Round };
        context.DrawEllipse(null, trackPen, center, radius, radius);

        var progress = Math.Clamp(Progress, 0, 1);
        if (progress <= 0)
            return;

        var sweep = Math.Min(359.9, progress * 360);
        var accent = new Pen(BrushFor(Tone), thickness) { LineCap = PenLineCap.Round };
        context.DrawGeometry(null, accent, CreateArc(center, radius, sweep));
    }

    private static IBrush BrushFor(TimeTone tone) => tone switch
    {
        TimeTone.Stop => Stop,
        TimeTone.Play or TimeTone.Warn => Play,
        _ => Calm
    };

    private static StreamGeometry CreateArc(Point center, double radius, double sweepDegrees)
    {
        var geometry = new StreamGeometry();
        var start = -Math.PI / 2;
        var sweep = sweepDegrees * Math.PI / 180;
        var startPoint = PointOnCircle(center, radius, start);
        var endPoint = PointOnCircle(center, radius, start + sweep);
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(startPoint, false);
            ctx.ArcTo(
                endPoint,
                new Size(radius, radius),
                0,
                sweepDegrees > 180,
                SweepDirection.Clockwise);
        }

        return geometry;
    }

    private static Point PointOnCircle(Point center, double radius, double radians) =>
        new(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians));
}
