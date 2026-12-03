using SkiaSharp;

namespace XPenMac.Rendering;

/// <summary>
/// Bridges the Avalonia rendering pipeline to XPen's existing Skia backend.
///
/// Usage in <see cref="Views.MapCanvas.Render"/>:
/// <code>
///   var renderer = new AvaloniaMapRenderer(eventDB, mapDisplay);
///   renderer.Draw(skCanvas, viewportRect);
/// </code>
///
/// Phase 1: class scaffolded — integration with MapModel and EventDB wired
///          once cross-platform compilation is confirmed on macOS.
/// Phase 3: will accept a Controller-managed MapDisplay for full course rendering.
/// </summary>
public sealed class AvaloniaMapRenderer
{
    // ── Phase 1: direct Skia_GraphicsTarget usage ─────────────────────────────
    //
    // The existing Skia backend is already cross-platform.  To render the map:
    //
    //   using var gfx = new Skia_GraphicsTarget(skCanvas);
    //   mapDisplay.Draw(gfx, drawBounds, screenScale, renderOptions);
    //
    // No Windows-specific code is needed in this path.
    //
    // For Phase 1 validation, call DrawTestPattern() to confirm Skia is working.

    /// <summary>
    /// Draw a visual test pattern — used in Phase 1 to verify the Skia→Avalonia
    /// pipeline works before MapModel integration is complete.
    /// </summary>
    public static void DrawTestPattern(SKCanvas canvas, float width, float height)
    {
        // Map paper background
        using var bgPaint = new SKPaint { Color = new SKColor(255, 253, 230) };
        canvas.DrawRect(0, 0, width, height, bgPaint);

        // Simple course circle (control symbol)
        using var circlePaint = new SKPaint
        {
            Color       = new SKColor(200, 0, 0),
            Style       = SKPaintStyle.Stroke,
            StrokeWidth = 3f,
            IsAntialias = true,
        };
        canvas.DrawCircle(width / 2, height / 2, 30, circlePaint);

        // Start triangle
        using var trianglePaint = new SKPaint
        {
            Color       = new SKColor(200, 0, 0),
            Style       = SKPaintStyle.Stroke,
            StrokeWidth = 3f,
            IsAntialias = true,
        };
        float cx = width / 2 - 100, cy = height / 2;
        float r  = 25;
        var path = new SKPath();
        path.MoveTo(cx,     cy - r);
        path.LineTo(cx + r * 0.866f, cy + r * 0.5f);
        path.LineTo(cx - r * 0.866f, cy + r * 0.5f);
        path.Close();
        canvas.DrawPath(path, trianglePaint);

        // Label
        using var textPaint = new SKPaint
        {
            Color       = SKColors.Black,
            TextSize    = 14,
            IsAntialias = true,
        };
        canvas.DrawText("XPen macOS — Phase 1 Skia render test", 20, height - 20, textPaint);
    }

    // ── Future integration point ──────────────────────────────────────────────
    //
    // Phase 3 signature (not yet active):
    //
    //   private readonly object /*MapDisplay*/ _mapDisplay;
    //
    //   public void Draw(SKCanvas canvas, System.Drawing.RectangleF viewportInPaperCoords)
    //   {
    //       using var gfx = new Skia_GraphicsTarget(canvas);
    //       // _mapDisplay.Draw(gfx, viewportInPaperCoords, ...);
    //   }
}
