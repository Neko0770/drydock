using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Drydock.App.Controls;

/// <summary>
/// Gráfica pequeña de línea con el área rellena (la velocidad de descarga del panel de la izquierda).
/// La escala se ajusta sola al valor más alto que se ve.
/// </summary>
public sealed class Sparkline : Control
{
    public static readonly StyledProperty<IReadOnlyList<double>?> ValuesProperty =
        AvaloniaProperty.Register<Sparkline, IReadOnlyList<double>?>(nameof(Values));

    public static readonly StyledProperty<IBrush?> StrokeProperty =
        AvaloniaProperty.Register<Sparkline, IBrush?>(nameof(Stroke));

    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<Sparkline, IBrush?>(nameof(Fill));

    static Sparkline()
    {
        AffectsRender<Sparkline>(ValuesProperty, StrokeProperty, FillProperty);
    }

    public IReadOnlyList<double>? Values
    {
        get => GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public IBrush? Stroke
    {
        get => GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public IBrush? Fill
    {
        get => GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var values = Values;
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (values is null || values.Count < 2 || width <= 0 || height <= 0)
        {
            return;
        }

        var max = Math.Max(values.Max(), 1);
        var step = width / (values.Count - 1);
        Point PointAt(int index) => new(index * step, height - 2 - (values[index] / max * (height - 4)));

        var area = new StreamGeometry();
        using (var geometry = area.Open())
        {
            geometry.BeginFigure(new Point(0, height), true);
            for (var i = 0; i < values.Count; i++)
            {
                geometry.LineTo(PointAt(i), true);
            }

            geometry.LineTo(new Point(width, height), true);
            geometry.EndFigure(true);
        }

        var line = new StreamGeometry();
        using (var geometry = line.Open())
        {
            geometry.BeginFigure(PointAt(0), false);
            for (var i = 1; i < values.Count; i++)
            {
                geometry.LineTo(PointAt(i), true);
            }

            geometry.EndFigure(false);
        }

        if (Fill is { } fill)
        {
            context.DrawGeometry(fill, null, area);
        }

        if (Stroke is { } stroke)
        {
            context.DrawGeometry(null, new Pen(stroke, 1.5, null, PenLineCap.Round, PenLineJoin.Round), line);
        }
    }
}
