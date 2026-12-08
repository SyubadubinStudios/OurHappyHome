using Android.Media;
using ThreeNet;

namespace OurHappyHome.Droid;

/// <summary>
/// Sound on Android. ThreeNet's device backend (cpal) aborts inside a .NET app because the native Android
/// context is never handed to it, so the game opens an offline <see cref="AudioEngine"/> instead and a
/// background thread streams its mix into an <see cref="AudioTrack"/>. The engine's mixer is locked
/// natively, so rendering here while the game plays sounds on the UI thread is safe.
/// </summary>
internal static class AndroidAudioOutput
{
    private const int SampleRate = 48000;
    private const int FramesPerChunk = 960; // 20 ms
    private static readonly object Gate = new();
    private static AudioTrack? _track;
    private static Thread? _thread;
    private static volatile bool _running;

    public static AudioEngine Open()
    {
        AudioEngine engine = AudioEngine.CreateOffline(SampleRate);
        int minimum = AudioTrack.GetMinBufferSize(SampleRate, ChannelOut.Stereo, Encoding.PcmFloat);
        AudioTrack track = new AudioTrack.Builder()
            .SetAudioAttributes(new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Game)!
                .SetContentType(AudioContentType.Music)!
                .Build()!)!
            .SetAudioFormat(new AudioFormat.Builder()
                .SetEncoding(Encoding.PcmFloat)!
                .SetSampleRate(SampleRate)!
                .SetChannelMask(ChannelOut.Stereo)!
                .Build()!)!
            .SetBufferSizeInBytes(Math.Max(minimum, FramesPerChunk * 2 * sizeof(float) * 4))!
            .SetTransferMode(AudioTrackMode.Stream)!
            .SetPerformanceMode(AudioTrackPerformanceMode.LowLatency)!
            .Build()!;

        lock (Gate)
        {
            _track = track;
            _running = true;
            track.Play();
            _thread = new Thread(() => Pump(engine, track)) { IsBackground = true, Name = "OHH audio", Priority = ThreadPriority.AboveNormal };
            _thread.Start();
        }

        return engine;
    }

    private static void Pump(AudioEngine engine, AudioTrack track)
    {
        float[] buffer = new float[FramesPerChunk * 2];
        while (_running)
        {
            try
            {
                int frames = engine.Render(buffer);
                if (frames <= 0)
                {
                    Array.Clear(buffer);
                }

                // Blocks while the track's buffer is full (and while paused), which paces this loop.
                track.Write(buffer, 0, buffer.Length, WriteMode.Blocking);
            }
            catch (Exception)
            {
                if (!_running)
                {
                    break;
                }

                Thread.Sleep(20);
            }
        }
    }

    /// <summary>App went to the background: silence.</summary>
    public static void Pause()
    {
        lock (Gate)
        {
            try
            {
                _track?.Pause();
            }
            catch (Exception)
            {
                // Already released.
            }
        }
    }

    public static void Resume()
    {
        lock (Gate)
        {
            try
            {
                _track?.Play();
            }
            catch (Exception)
            {
                // Already released.
            }
        }
    }

    /// <summary>Stops the thread before the engine is disposed.</summary>
    public static void Close()
    {
        Thread? thread;
        AudioTrack? track;
        lock (Gate)
        {
            _running = false;
            thread = _thread;
            track = _track;
            _thread = null;
            _track = null;
        }

        try
        {
            track?.Pause();
            track?.Flush();
        }
        catch (Exception)
        {
            // Releasing anyway.
        }

        thread?.Join(500);
        track?.Release();
    }
}
