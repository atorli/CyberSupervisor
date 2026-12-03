using System;
using System.Windows;
using System.Windows.Media;

namespace CyberSupervisor;

public sealed class OscilloscopeCanvas : FrameworkElement
{
    public static readonly DependencyProperty TraceColorProperty =
        DependencyProperty.Register(nameof(TraceColor), typeof(Color), typeof(OscilloscopeCanvas),
            new PropertyMetadata(Color.FromRgb(0xFF, 0x5C, 0x93)));

    public static readonly DependencyProperty NoiseIntensityProperty =
        DependencyProperty.Register(nameof(NoiseIntensity), typeof(double), typeof(OscilloscopeCanvas),
            new PropertyMetadata(0.0));

    public Color TraceColor
    {
        get => (Color)GetValue(TraceColorProperty);
        set => SetValue(TraceColorProperty, value);
    }

    public double NoiseIntensity
    {
        get => (double)GetValue(NoiseIntensityProperty);
        set => SetValue(NoiseIntensityProperty, value);
    }

    public AudioLoopbackService? AudioSource { get; set; }

    private readonly float[] _buffer = new float[128];
    private readonly Random _rng = new();
    private TimeSpan _lastRenderTime;
    private double _phase;

    public OscilloscopeCanvas()
    {
        Loaded += (_, _) =>
        {
            _lastRenderTime = TimeSpan.Zero;
            CompositionTarget.Rendering += OnRendering;
        };
        Unloaded += (_, _) => CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        var args = (RenderingEventArgs)e;
        if (args.RenderingTime == _lastRenderTime) return;

        double dt = (_lastRenderTime == TimeSpan.Zero)
            ? 0.016
            : Math.Clamp((args.RenderingTime - _lastRenderTime).TotalSeconds, 0.001, 0.05);
        _lastRenderTime = args.RenderingTime;

        _phase += dt * 3.4;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth;
        double h = ActualHeight;
        if (w <= 2 || h <= 2) return;

        double midY = h * 0.52;
        bool hasAudio = AudioSource?.CopySamples(_buffer) ?? false;

        // 柔和的粉色中线参考刻度
        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(42, TraceColor.R, TraceColor.G, TraceColor.B)), 1);
        gridPen.Freeze();
        dc.DrawLine(gridPen, new Point(0, midY), new Point(w, midY));

        // 示波器波形路径
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            for (int i = 0; i < _buffer.Length; i++)
            {
                double t = i / (double)(_buffer.Length - 1);
                double x = t * w;
                double y;

                if (hasAudio)
                {
                    double window = Math.Sin(t * Math.PI);
                    double amp = Math.Clamp(_buffer[i] * 2.3, -1.0, 1.0) * window;
                    y = midY - amp * (h * 0.40);
                }
                else
                {
                    double breath = Math.Sin(t * Math.PI * 3.0 + _phase) * Math.Sin(t * Math.PI);
                    y = midY + breath * (h * 0.12);
                }

                if (i == 0) ctx.BeginFigure(new Point(x, y), false, false);
                else ctx.LineTo(new Point(x, y), true, false);
            }
        }
        geo.Freeze();

        // 柔和草莓双层柔光描边
        var glowPen = new Pen(new SolidColorBrush(Color.FromArgb(65, TraceColor.R, TraceColor.G, TraceColor.B)), 5.5)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        var corePen = new Pen(new SolidColorBrush(TraceColor), 1.8)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        glowPen.Freeze();
        corePen.Freeze();

        dc.DrawGeometry(null, glowPen, geo);
        dc.DrawGeometry(null, corePen, geo);

        // 犯困/劝睡时的粉色复古雪花噪点
        double noise = Math.Clamp(NoiseIntensity, 0.0, 1.0);
        if (noise > 0.01)
        {
            int specks = (int)(noise * 55);
            var speckBrush = new SolidColorBrush(Color.FromArgb((byte)(noise * 120), TraceColor.R, TraceColor.G, TraceColor.B));
            speckBrush.Freeze();

            for (int i = 0; i < specks; i++)
            {
                double nx = _rng.NextDouble() * w;
                double ny = _rng.NextDouble() * h;
                double nw = _rng.NextDouble() < 0.2 ? _rng.Next(5, 18) : _rng.Next(2, 4);
                dc.DrawRectangle(speckBrush, null, new Rect(nx, ny, nw, 1.5));
            }
        }
    }
}