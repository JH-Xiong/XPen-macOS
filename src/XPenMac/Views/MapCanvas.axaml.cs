using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;
using XPenMac.Rendering;
using XPenMac.ViewModels;

namespace XPenMac.Views;

/// <summary>
/// Skia-backed map canvas.  Handles pan/zoom gestures and delegates
/// all drawing to a <see cref="ICustomDrawOperation"/> that leases the
/// underlying Skia canvas from Avalonia.
///
/// Phase 1 goal: prove Skia draws and the basic interaction loop works.
/// Phase 3: wire in IGraphicsTarget / MapRenderer for real map painting.
/// </summary>
public partial class MapCanvas : UserControl
{
    private MapCanvasViewModel? _vm;

    // Pan state
    private bool   _panning;
    private Point  _panStart;
    private double _panStartX;
    private double _panStartY;

    public MapCanvas()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            _vm = DataContext as MapCanvasViewModel;
            if (_vm != null)
            {
                _vm.RedrawRequested += (_, _) => InvalidateVisual();
                _vm.FitRequested    += (_, _) => InvalidateVisual();
            }
        };

        PointerPressed  += OnPointerPressed;
        PointerMoved    += OnPointerMoved;
        PointerReleased += OnPointerReleased;
        PointerWheelChanged += OnPointerWheelChanged;
    }

    // ── Avalonia rendering entry point ────────────────────────────────────────

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
        context.Custom(new SkiaDrawOperation(bounds, this));
    }

    /// <summary>
    /// Custom draw operation that leases the Skia canvas from Avalonia's
    /// rendering pipeline and paints the map via the Skia backend.
    /// </summary>
    private sealed class SkiaDrawOperation : ICustomDrawOperation
    {
        private readonly Rect _bounds;
        private readonly MapCanvas _owner;

        public SkiaDrawOperation(Rect bounds, MapCanvas owner)
        {
            _bounds = bounds;
            _owner  = owner;
        }

        public Rect Bounds => _bounds;

        public void Dispose() { }

        public bool HitTest(Point p) => _bounds.Contains(p);

        public bool Equals(ICustomDrawOperation? other) =>
            other is SkiaDrawOperation op && op._bounds == _bounds;

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) as ISkiaSharpApiLeaseFeature;
            if (leaseFeature is null)
                return; // Skia renderer unavailable (e.g. custom software backend)

            using ISkiaSharpApiLease lease = leaseFeature.Lease();
            SKCanvas canvas = lease.SkCanvas;

            var vm = _owner._vm;
            if (vm == null || !vm.HasMap)
            {
                DrawNoMapMessage(canvas);
                return;
            }

            canvas.Save();
            canvas.Translate((float)vm.PanX, (float)vm.PanY);
            canvas.Scale((float)vm.Zoom);

            // ── Phase 1: test pattern (AvaloniaMapRenderer.DrawTestPattern).
            // Replace with Skia_GraphicsTarget + MapDisplay.Draw() in Phase 3.
            AvaloniaMapRenderer.DrawTestPattern(canvas, 600, 400);
            // ── End Phase 1 placeholder ────────────────────────────────────────

            canvas.Restore();
        }

        private static void DrawNoMapMessage(SKCanvas canvas)
        {
            canvas.Clear(new SKColor(64, 64, 64));
            using var paint = new SKPaint
            {
                Color       = new SKColor(160, 160, 160),
                TextSize    = 16,
                IsAntialias = true,
            };
            canvas.DrawText("Open a .xpen or .ppen file to begin", 20, 30, paint);
        }
    }

    // ── Gesture handling ──────────────────────────────────────────────────────

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _panning   = true;
        _panStart  = e.GetPosition(this);
        _panStartX = _vm?.PanX ?? 0;
        _panStartY = _vm?.PanY ?? 0;
        e.Handled  = true;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_panning || _vm == null) return;
        var pos   = e.GetPosition(this);
        _vm.PanX  = _panStartX + (pos.X - _panStart.X);
        _vm.PanY  = _panStartY + (pos.Y - _panStart.Y);
        e.Handled = true;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _panning  = false;
        e.Handled = true;
    }

    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_vm == null) return;

        // Zoom toward the cursor position.
        var pos      = e.GetPosition(this);
        double factor = e.Delta.Y > 0 ? 1.15 : 1.0 / 1.15;
        double oldZoom = _vm.Zoom;
        double newZoom = Math.Clamp(oldZoom * factor, 0.05, 50.0);
        _vm.PanX = pos.X - (pos.X - _vm.PanX) * (newZoom / oldZoom);
        _vm.PanY = pos.Y - (pos.Y - _vm.PanY) * (newZoom / oldZoom);
        _vm.Zoom = newZoom;

        e.Handled = true;
    }
}
