using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Slideshow;
using Slideshow.Transitions;

namespace AvaloniaApplication1.Views;

internal sealed class FrameSurface : Control
{
    private Bitmap? _current;
    private Bitmap? _incoming;
    private TransitionKind _effect;
    private double _progress;

    internal void Update(Bitmap? current, Bitmap? incoming, TransitionKind effect, double progress)
    {
        _current = current;
        _incoming = incoming;
        _effect = effect;
        _progress = progress;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var screen = new Rect(Bounds.Size);
        context.FillRectangle(Brushes.Black, screen);
        Bitmap? current = _current;
        if (current == null || screen.Width <= 0 || screen.Height <= 0)
            return;

        using var viewport = context.PushClip(screen);
        Bitmap? incoming = _incoming;
        if (incoming == null)
        {
            DrawFrame(context, current, screen, fill: true);
            return;
        }

        foreach (var layer in TransitionLayout.GetLayers(_effect, _progress))
        {
            using var clip = layer.Clip is FrameArea area ? context.PushClip(Scale(area, screen)) : default;
            using var opacity = layer.Opacity < 1 ? context.PushOpacity(layer.Opacity) : default;
            var target = Scale(layer.Area, screen);
            if (layer.Content == LayerContent.Black)
                context.FillRectangle(Brushes.Black, target);
            else
            {
                Bitmap bitmap = layer.Content == LayerContent.Current ? current : incoming;
                DrawFrame(context, bitmap, target, layer.Fill);
            }
        }
    }

    private static Rect Scale(FrameArea area, Rect screen) =>
        new(area.X * screen.Width, area.Y * screen.Height, area.Width * screen.Width, area.Height * screen.Height);

    private static void DrawFrame(DrawingContext context, Bitmap bitmap, Rect area, bool fill)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;
        if (fill)
            context.FillRectangle(Brushes.Black, area);

        var source = new Rect(bitmap.Size);
        double scale = Math.Min(area.Width / source.Width, area.Height / source.Height);
        double width = source.Width * scale;
        double height = source.Height * scale;
        var target = new Rect(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
        context.DrawImage(bitmap, source, target);
    }
}
