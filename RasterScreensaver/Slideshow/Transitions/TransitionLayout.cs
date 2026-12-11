namespace Slideshow.Transitions;

public static class TransitionLayout
{
    public static IEnumerable<TransitionLayer> GetLayers(TransitionKind kind, double progress)
    {
        progress = Math.Clamp(progress, 0, 1);
        var screen = FrameArea.Screen;
        var current = new TransitionLayer(LayerContent.Current, screen);
        var incoming = new TransitionLayer(LayerContent.Incoming, screen);

        switch (kind)
        {
            case TransitionKind.Fade:
                double darkness = progress * progress * progress;
                var black = new TransitionLayer(LayerContent.Black, screen, darkness);
                return [current, black, incoming with { Opacity = progress, Fill = false }];
            case TransitionKind.Crossfade:
                return [current, incoming with { Opacity = progress }];
            case TransitionKind.Slide:
                var currentArea = new FrameArea(-progress, 0, 1, 1);
                var incomingArea = new FrameArea(1 - progress, 0, 1, 1);
                return [current with { Area = currentArea }, incoming with { Area = incomingArea }];
            case TransitionKind.Zoom:
                double size = 0.25 + 0.75 * progress;
                double opacity = Math.Min(1, progress * 4);
                return [current, incoming with { Area = Centered(size), Opacity = opacity }];
            case TransitionKind.Wipe:
                var visibleArea = new FrameArea(0, 0, progress, 1);
                return [current, incoming with { Clip = visibleArea }];
            case TransitionKind.Iris:
                return [current, incoming with { Clip = Centered(progress) }];
            case TransitionKind.Split:
                double shift = progress / 2;
                var leftArea = new FrameArea(-shift, 0, 1, 1);
                var rightArea = new FrameArea(shift, 0, 1, 1);
                var leftClip = new FrameArea(0, 0, 0.5 - shift, 1);
                var rightClip = new FrameArea(0.5 + shift, 0, 0.5 - shift, 1);
                return [incoming, current with { Area = leftArea, Clip = leftClip },
                    current with { Area = rightArea, Clip = rightClip }];
            case TransitionKind.Mosaic:
            case TransitionKind.Checkerboard:
            case TransitionKind.Blinds:
                var layers = new List<TransitionLayer> { current };
                foreach (var clip in TileClips(kind, progress))
                    layers.Add(incoming with { Clip = clip });
                return layers;
            default:
                return [incoming];
        }
    }

    private static FrameArea Centered(double size)
    {
        double offset = (1 - size) / 2;
        return new FrameArea(offset, offset, size, size);
    }

    private static IEnumerable<FrameArea> TileClips(TransitionKind kind, double progress)
    {
        int rows = 8;
        int columns = 12;
        if (kind == TransitionKind.Blinds)
        {
            rows = 10;
            columns = 1;
        }
        else if (kind == TransitionKind.Checkerboard)
        {
            columns = 10;
        }
        double width = 1d / columns;
        double height = 1d / rows;
        int tileCount = rows * columns;

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                double amount;
                if (kind == TransitionKind.Blinds)
                {
                    amount = progress;
                }
                else if (kind == TransitionKind.Mosaic)
                {
                    int tileIndex = row * columns + column;
                    int revealOrder = tileIndex * 37 % tileCount;
                    double revealAt = (double)revealOrder / tileCount;
                    if (progress <= revealAt)
                        continue;

                    amount = 1;
                }
                else
                {
                    int phase = (row + column) % 2;
                    amount = Math.Clamp(2 * progress - phase, 0, 1);
                }

                if (amount > 0)
                    yield return new FrameArea(column * width, row * height, width, height * amount);
            }
        }
    }
}
