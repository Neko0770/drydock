using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Drydock.App.Localization;
using Drydock.Core.Text;
using Drydock.Core.Updates;

namespace Drydock.App.ViewModels;

/// <summary>
/// La parte de abajo del panel de la izquierda: la velocidad de las descargas (con su gráfica) y el espacio de los discos.
/// La velocidad la calcula <see cref="TransferSpeedMeter"/> (Core) con lo que va diciendo WinGet.
/// </summary>
public sealed partial class ActivityViewModel : ViewModelBase, IDisposable
{
    private const int DiskRefreshSeconds = 30;

    // Degradados de las barras de los discos (uno por disco, se repiten si hay más)
    private static readonly (string From, string To)[] DiskGradients =
    [
        ("#FF8BD37A", "#FF7FD6D0"),
        ("#FFF97316", "#FFFDE68A"),
        ("#FFA78BFA", "#FFF472B6"),
        ("#FF60A5FA", "#FF67E8F9"),
    ];

    private readonly TransferSpeedMeter _meter = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly TimeProvider _time;
    private int _secondsSinceDisks;

    public ActivityViewModel(Localizer localizer, UpdatesViewModel updates, TimeProvider time)
    {
        Loc = localizer;
        Updates = updates;
        _time = time;
        Updates.ProgressReported += (_, progress) =>
        {
            if (progress is { Stage: UpdateStage.Downloading, BytesDownloaded: { } bytes })
            {
                _meter.Report(bytes);
            }
            else
            {
                _meter.ResetDownload();
            }
        };

        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        RefreshDisks();
    }

    public Localizer Loc { get; }

    public UpdatesViewModel Updates { get; }

    /// <summary>Las últimas muestras de velocidad (bytes por segundo), para la gráfica.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<double> SpeedSamples { get; set; } = [];

    [ObservableProperty]
    public partial string SpeedText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PeakText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<DiskViewModel> Disks { get; set; } = [];

    public void Dispose() => _timer.Stop();

    /// <summary>Al cambiar de idioma.</summary>
    public void RefreshTexts()
    {
        UpdateSpeedTexts();
        RefreshDisks();
    }

    /// <summary>Vuelve a leer el espacio de los discos (por ejemplo, después de desinstalar).</summary>
    public void RefreshDisks()
    {
        _secondsSinceDisks = 0;
        var disks = new List<DiskViewModel>();
        foreach (var drive in ReadDrives())
        {
            var (from, to) = DiskGradients[disks.Count % DiskGradients.Length];
            var brush = new LinearGradientBrush
            {
                StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative),
                EndPoint = new Avalonia.RelativePoint(1, 0, Avalonia.RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse(from), 0),
                    new GradientStop(Color.Parse(to), 1),
                },
            };
            var label = string.IsNullOrWhiteSpace(drive.Label) ? Loc.DiskLocalName : drive.Label;
            disks.Add(new DiskViewModel(
                $"{label} ({drive.Name.TrimEnd('\\')})",
                Loc.Format(Loc.DiskFreeFormat, ByteSizeFormatter.Format(drive.Free, Loc.Culture), ByteSizeFormatter.Format(drive.Total, Loc.Culture)),
                drive.Total > 0 ? 100d * (drive.Total - drive.Free) / drive.Total : 0,
                brush));
        }

        Disks = disks;
    }

    private void Tick()
    {
        _meter.Tick(_time.GetUtcNow());
        SpeedSamples = _meter.Samples;
        UpdateSpeedTexts();

        if (++_secondsSinceDisks >= DiskRefreshSeconds)
        {
            RefreshDisks();
        }
    }

    private void UpdateSpeedTexts()
    {
        SpeedText = Loc.Format(Loc.SpeedFormat, ByteSizeFormatter.Format((long)_meter.CurrentBytesPerSecond, Loc.Culture));
        PeakText = _meter.PeakBytesPerSecond > 0
            ? Loc.Format(Loc.SpeedPeakFormat, ByteSizeFormatter.Format((long)_meter.PeakBytesPerSecond, Loc.Culture))
            : Loc.SpeedIdle;
    }

    // Discos fijos que estén listos (los de red y los USB vacíos se saltan); un disco que falla no para el resto
    private static IEnumerable<(string Name, string? Label, long Free, long Total)> ReadDrives()
    {
        DriveInfo[] drives;
        try
        {
            drives = DriveInfo.GetDrives();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var drive in drives)
        {
            (string, string?, long, long)? info = null;
            try
            {
                if (drive is { IsReady: true, DriveType: DriveType.Fixed })
                {
                    info = (drive.Name, drive.VolumeLabel, drive.AvailableFreeSpace, drive.TotalSize);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Se salta
            }

            if (info is { } value)
            {
                yield return value;
            }
        }
    }
}

/// <summary>Un disco del panel: nombre, «X libres de Y» y cuánto está lleno.</summary>
public sealed record DiskViewModel(string Name, string FreeText, double UsedPercent, IBrush BarBrush);
