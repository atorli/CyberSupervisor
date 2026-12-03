using System;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace CyberSupervisor;

public sealed class AudioLoopbackService : IDisposable
{
    private readonly WasapiLoopbackCapture _capture;
    private readonly float[] _ringSamples;
    private readonly object _sync = new();
    private long _lastPacketTicks;

    public int SampleCount => _ringSamples.Length;

    public AudioLoopbackService(int sampleCount = 128)
    {        
        _ringSamples = new float[sampleCount];
        _capture = new WasapiLoopbackCapture();
        _capture.DataAvailable += OnDataAvailable;
        _capture.StartRecording();
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0) return;

        // WASAPI Loopback 默认输出 32-bit IEEE Float
        ReadOnlySpan<float> floats = MemoryMarshal.Cast<byte, float>(e.Buffer.AsSpan(0, e.BytesRecorded));
        int channels = Math.Max(1, _capture.WaveFormat.Channels);
        int totalFrames = floats.Length / channels;
        if (totalFrames == 0) return;

        int step = Math.Max(1, totalFrames / _ringSamples.Length);

        lock (_sync)
        {
            for (int i = 0; i < _ringSamples.Length; i++)
            {
                int frameIdx = Math.Min(i * step, totalFrames - 1);
                float mono = 0f;
                for (int c = 0; c < channels; c++)
                    mono += floats[frameIdx * channels + c];

                float target = mono / channels;
                // 轻量低通平滑，避免线条抖得像触电
                _ringSamples[i] = _ringSamples[i] * 0.45f + target * 0.55f;
            }
            _lastPacketTicks = Environment.TickCount64;
        }
    }

    /// <summary>拷贝当前波形快照；若静音则自动衰减，返回是否处于活跃音频状态</summary>
    public bool CopySamples(Span<float> destination)
    {
        lock (_sync)
        {
            bool isSilent = Environment.TickCount64 - _lastPacketTicks > 120;
            float energy = 0f;

            for (int i = 0; i < destination.Length && i < _ringSamples.Length; i++)
            {
                if (isSilent) _ringSamples[i] *= 0.86f;
                destination[i] = _ringSamples[i];
                energy += MathF.Abs(_ringSamples[i]);
            }
            return energy > 0.08f;
        }
    }

    public void Dispose()
    {
        _capture.DataAvailable -= OnDataAvailable;
        _capture.StopRecording();
        _capture.Dispose();
    }
}