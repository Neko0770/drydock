using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Drydock.App.ViewModels;

namespace Drydock.App.Views;

/// <summary>
/// Coloca el resalte y el cuadro del tutorial: busca en la ventana el control del paso (por su nombre),
/// hace el hueco a su alrededor y pone el cuadro debajo, encima o al lado, sin salirse de la ventana.
/// Se recoloca cada poco mientras está abierto (por si la ventana cambia de tamaño o el panel se pliega).
/// </summary>
public partial class TutorialLayer : UserControl
{
    private const double EdgeMargin = 8;
    private const double Gap = 14;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private Control? _copied;

    public TutorialLayer()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Place();
        PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
            {
                if (IsVisible)
                {
                    _timer.Start();
                    Place();
                }
                else
                {
                    _timer.Stop();
                }
            }
        };
    }

    private void Place()
    {
        if (!IsVisible || DataContext is not MainViewModel { Tutorial: { } tutorial } || TopLevel.GetTopLevel(this) is not { } window)
        {
            return;
        }

        var size = Bounds.Size;
        var target = tutorial.Target is { } name ? FindTarget(window, name) : null;
        Rect? hole = null;
        if (target is not null && target.TranslatePoint(new Point(0, 0), this) is { } origin && target.Bounds.Width > 0)
        {
            var box = new Rect(origin, target.Bounds.Size);
            hole = box.Inflate(6).Intersect(new Rect(size));

            TargetCopy.Width = box.Width;
            TargetCopy.Height = box.Height;
            if (!ReferenceEquals(_copied, target))
            {
                _copied = target;
                TargetCopy.Fill = new VisualBrush { Visual = target, Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
            }

            Canvas.SetLeft(TargetCopy, box.X);
            Canvas.SetTop(TargetCopy, box.Y);
            TargetCopy.IsVisible = true;
        }
        else
        {
            TargetCopy.IsVisible = false;
        }

        if (Shade.Hole != hole)
        {
            Shade.Hole = hole;
        }

        var card = Card.Bounds.Size;
        var (x, y) = hole is { } area ? NextTo(area, card, size) : ((size.Width - card.Width) / 2, (size.Height - card.Height) / 2);
        Canvas.SetLeft(Card, Math.Clamp(x, EdgeMargin, Math.Max(EdgeMargin, size.Width - card.Width - EdgeMargin)));
        Canvas.SetTop(Card, Math.Clamp(y, EdgeMargin, Math.Max(EdgeMargin, size.Height - card.Height - EdgeMargin)));
    }

    // Debajo si cabe; si no, encima; si no, a la derecha o a la izquierda; si no, en el centro
    private static (double X, double Y) NextTo(Rect hole, Size card, Size window)
    {
        if (hole.Bottom + Gap + card.Height <= window.Height)
        {
            return (hole.X, hole.Bottom + Gap);
        }

        if (hole.Y - Gap - card.Height >= 0)
        {
            return (hole.X, hole.Y - Gap - card.Height);
        }

        if (hole.Right + Gap + card.Width <= window.Width)
        {
            return (hole.Right + Gap, hole.Y + 24);
        }

        if (hole.X - Gap - card.Width >= 0)
        {
            return (hole.X - Gap - card.Width, hole.Y + 24);
        }

        return ((window.Width - card.Width) / 2, (window.Height - card.Height) / 2);
    }

    private static Control? FindTarget(TopLevel window, string name) =>
        window.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.Name == name && control.IsEffectivelyVisible);
}
