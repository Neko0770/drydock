using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Drydock.App.Controls;

/// <summary>
/// Oscurece toda la ventana menos un hueco redondeado (lo que explica el tutorial) y le pone un borde naranja.
/// Sin hueco, lo oscurece todo.
/// </summary>
public sealed class SpotlightOverlay : Control
{
    public static readonly StyledProperty<Rect?> HoleProperty =
        AvaloniaProperty.Register<SpotlightOverlay, Rect?>(nameof(Hole));

    public static readonly StyledProperty<IBrush?> ShadeProperty =
        AvaloniaProperty.Register<SpotlightOverlay, IBrush?>(nameof(Shade), new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)));

    public static readonly StyledProperty<IBrush?> RingProperty =
        AvaloniaProperty.Register<SpotlightOverlay, IBrush?>(nameof(Ring));

    private const double Radius = 12;

    static SpotlightOverlay()
    {
        AffectsRender<SpotlightOverlay>(HoleProperty, ShadeProperty, RingProperty);
    }

    public Rect? Hole
    {
        get => GetValue(HoleProperty);
        set => SetValue(HoleProperty, value);
    }

    public IBrush? Shade
    {
        get => GetValue(ShadeProperty);
        set => SetValue(ShadeProperty, value);
    }

    public IBrush? Ring
    {
        get => GetValue(RingProperty);
        set => SetValue(RingProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var all = new Rect(Bounds.Size);
        if (Hole is not { } hole)
        {
            context.DrawRectangle(Shade, null, all);
            return;
        }

        var shade = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(all), new RectangleGeometry(hole, Radius, Radius));
        context.DrawGeometry(Shade, null, shade);
        if (Ring is { } ring)
        {
            context.DrawRectangle(null, new Pen(ring, 2), new RoundedRect(hole, Radius));
        }
    }
}
