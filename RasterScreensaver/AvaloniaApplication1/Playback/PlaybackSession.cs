using System.Diagnostics;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Slideshow;

namespace AvaloniaApplication1.Playback;

internal sealed class PlaybackSession : IDisposable
{
    private sealed record Frame(int Index, string Path, Bitmap Bitmap);
    private readonly Settings _settings;
    private readonly Playlist _playlist;
    private readonly Action<Bitmap?, Bitmap?, TransitionKind, double> _render;
    private readonly Stopwatch _clock = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Queue<int> _steps = new();
    private readonly HashSet<int> _broken = [];
    private readonly double _interval;
    private readonly double _duration;
    private Frame _current;
    private Frame? _incoming;
    private double _started;
    private double _due;
    private bool _reading;
    private bool _paused;
    private bool _closed;

    private PlaybackSession(Settings settings, Playlist playlist, Frame first,
        Action<Bitmap?, Bitmap?, TransitionKind, double> render)
    {
        _settings = settings;
        _playlist = playlist;
        _current = first;
        _interval = (double)settings.IntervalSeconds;
        if (settings.Transition != TransitionKind.Instant)
            _duration = Math.Min(0.9, _interval * 0.8);
        _due = _interval;
        _render = render;
        Display();
        _timer.Tick += (_, _) => Tick();
    }

    internal void Start()
    {
        _clock.Start();
        _timer.Start();
    }

    internal void Move(int direction)
    {
        _steps.Enqueue(direction);
        Tick();
    }

    internal void Pause()
    {
        _paused = true;
        _clock.Stop();
    }

    internal void Resume()
    {
        _paused = false;
        if (!_closed)
            _clock.Start();
    }

    internal string CurrentFile => Path.GetFileName(_current.Path);

    internal static async Task<PlaybackSession> CreateAsync(Settings settings, Action<Bitmap?, Bitmap?, TransitionKind, double> render)
    {
        var (playlist, first) = await Task.Run(() =>
        {
            var list = new Playlist(settings);
            var frame = ReadFrame(list.Walk(list.FirstIndex, 1, true), [])
                ?? throw new InvalidDataException("Не удалось открыть ни одного изображения.");
            return (list, frame);
        });
        return new PlaybackSession(settings, playlist, first, render);
    }

    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        _timer.Stop();
        _clock.Stop();
        _render(null, null, TransitionKind.Instant, 0);
        _current.Bitmap.Dispose();
        _incoming?.Bitmap.Dispose();
    }

    private static Frame? ReadFrame(IEnumerable<(int Index, string Path)> candidates, HashSet<int> broken)
    {
        foreach (var (index, path) in candidates)
        {
            if (broken.Contains(index))
                continue;
            try
            {
                return new Frame(index, path, new Bitmap(path));
            }
            catch (Exception error) when (error is IOException or ArgumentException or UnauthorizedAccessException
                or InvalidOperationException or NotSupportedException)
            {
                broken.Add(index);
            }
        }
        return null;
    }

    private double Now => _clock.Elapsed.TotalSeconds;

    private void Tick()
    {
        if (_paused || _reading || _closed)
            return;

        if (_incoming is not null)
        {
            if (Now - _started >= _duration || _steps.Count > 0)
                Commit();
            else
                Display();
        }

        if (_steps.TryDequeue(out int step))
            ReadNext(step);
        else if (_settings.AutoAdvance && _incoming is null && Now >= _due)
            ReadNext(1);
    }

    private async void ReadNext(int step)
    {
        _reading = true;
        try
        {
            var candidates = _playlist.Walk(_current.Index, step, false, _settings.LoopPlayback);
            var frame = await Task.Run(() => ReadFrame(candidates, _broken));
            if (_closed)
            {
                frame?.Bitmap.Dispose();
                return;
            }

            if (frame is null && !_settings.LoopPlayback)
            {
                if (step > 0)
                    _due = double.PositiveInfinity;
                return;
            }

            _incoming = frame;
            _started = Now;
            _due = _started + _interval;
            if (_duration == 0 && frame is not null)
                Commit();
            else
                Display();
        }
        finally
        {
            _reading = false;
        }
    }

    private void Commit()
    {
        var unused = _current;
        _current = _incoming!;
        _incoming = null;
        Display();
        unused.Bitmap.Dispose();
    }

    private void Display()
    {
        double progress = 0;
        if (_incoming != null && _duration > 0)
        {
            double elapsed = Now - _started;
            progress = Math.Clamp(elapsed / _duration, 0, 1);
        }

        _render(_current.Bitmap, _incoming?.Bitmap, _settings.Transition, progress);
    }
}
