using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace XPenMac.ViewModels;

/// <summary>
/// View model for the Skia-painted map canvas.
///
/// Phase 1: loads a .xpen/.ppen file via MapModel and paints the map
///          using the existing Skia rendering backend.
/// Phase 3: will be replaced/extended with full Controller integration.
/// </summary>
public class MapCanvasViewModel : INotifyPropertyChanged
{
    // ── Observable state ─────────────────────────────────────────────────────

    private bool _hasMap;
    public bool HasMap
    {
        get => _hasMap;
        private set { _hasMap = value; OnPropertyChanged(); }
    }

    private double _zoom = 1.0;
    public double Zoom
    {
        get => _zoom;
        set
        {
            _zoom = Math.Clamp(value, 0.05, 50.0);
            OnPropertyChanged();
            RedrawRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private double _panX;
    public double PanX
    {
        get => _panX;
        set { _panX = value; OnPropertyChanged(); RedrawRequested?.Invoke(this, EventArgs.Empty); }
    }

    private double _panY;
    public double PanY
    {
        get => _panY;
        set { _panY = value; OnPropertyChanged(); RedrawRequested?.Invoke(this, EventArgs.Empty); }
    }

    // ── Map data (Phase 1: MapModel objects; Phase 3: via Controller) ─────────

    // These will be filled in LoadFileAsync once MapModel integration is wired up.
    // Keeping them loosely typed as object? to avoid compile-time dependencies
    // on MapModel internals until Phase 1 integration is confirmed cross-platform.
    public object? LoadedMap    { get; private set; }
    public object? LoadedEvent  { get; private set; }
    public string? LoadedPath   { get; private set; }

    // ── Events ────────────────────────────────────────────────────────────────

    /// <summary>Fired when the canvas should repaint (zoom/pan changed, map loaded).</summary>
    public event EventHandler? RedrawRequested;

    // ── Operations ────────────────────────────────────────────────────────────

    public void ZoomBy(double factor)   => Zoom *= factor;
    public void FitMap()
    {
        // Reset pan and zoom; actual fit-to-viewport calculation happens in
        // MapCanvas code-behind where the control size is known.
        PanX = 0;
        PanY = 0;
        Zoom = 1.0;
        FitRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? FitRequested;

    /// <summary>
    /// Load a .xpen or .ppen file. Phase 1: validates MapModel can read the
    /// file on this platform. Phase 3: will delegate to Controller.OpenFile().
    /// </summary>
    public async Task LoadFileAsync(string path)
    {
        // Run on a background thread so the UI stays responsive.
        await Task.Run(() =>
        {
            // TODO Phase 1: wire up MapModel / EventDB loading here.
            // Example (pseudocode, not yet compiled):
            //
            //   var eventDB = new EventDB(null);
            //   eventDB.Load(path);
            //   LoadedEvent = eventDB;
            //
            // For now we just record the path so the canvas can display
            // a placeholder until Phase 1 rendering is integrated.
            LoadedPath = path;
        });

        HasMap = true;
        RedrawRequested?.Invoke(this, EventArgs.Empty);
    }

    // ── INotifyPropertyChanged ────────────────────────────────────────────────

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
