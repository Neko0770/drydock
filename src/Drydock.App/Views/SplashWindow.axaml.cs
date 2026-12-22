using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Drydock.App.Views;

/// <summary>
/// Pantalla de inicio: anima la secuencia del pato (6 fotogramas) mientras camina por la ventana.
/// Se cierra cuando la ventana principal está lista; si algo falla al arrancar, enseña el error.
/// </summary>
public partial class SplashWindow : Window
{
    private const int FrameCount = 6;
    private const double StepPixels = 6; // Lo que avanza el pato en cada fotograma

    private readonly Bitmap[] _frames;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(110) };
    private int _frame;
    private double _x;

    public SplashWindow()
    {
        InitializeComponent();

        _frames = Enumerable.Range(0, FrameCount)
            .Select(index => new Bitmap(AssetLoader.Open(new Uri($"avares://Drydock.App/Assets/Splash/duck-walk-{index}.png"))))
            .ToArray();
        Duck.Source = _frames[0];
        _x = -Duck.Width; // Empieza fuera de la franja, por la izquierda
        Canvas.SetTop(Duck, 0);
        Canvas.SetLeft(Duck, _x);

        _timer.Tick += (_, _) => NextFrame();
        Opened += (_, _) => _timer.Start();
        Closed += (_, _) =>
        {
            _timer.Stop();
            foreach (var frame in _frames)
            {
                frame.Dispose();
            }
        };
        CloseButton.Click += (_, _) => Close();
    }

    /// <summary>Enseña un error de arranque y deja de animar.</summary>
    public void ShowError(string message)
    {
        _timer.Stop();
        Progress.IsVisible = false;
        ErrorText.Text = message;
        ErrorPanel.IsVisible = true;
    }

    private void NextFrame()
    {
        _frame = (_frame + 1) % FrameCount;
        Duck.Source = _frames[_frame];

        // Cuando sale por la derecha, vuelve a entrar por la izquierda
        _x += StepPixels;
        if (_x > Stage.Bounds.Width)
        {
            _x = -Duck.Width;
        }

        Canvas.SetLeft(Duck, _x);
        Canvas.SetTop(Duck, Math.Max(0, (Stage.Bounds.Height - Duck.Height) / 2));
    }
}
