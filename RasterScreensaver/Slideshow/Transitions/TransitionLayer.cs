namespace Slideshow.Transitions;

public enum LayerContent { Current, Incoming, Black }

public readonly record struct FrameArea(double X, double Y, double Width, double Height)
{
    public static FrameArea Screen { get; } = new(0, 0, 1, 1);
}

public readonly record struct TransitionLayer(
    LayerContent Content, FrameArea Area, double Opacity = 1, FrameArea? Clip = null, bool Fill = true);
