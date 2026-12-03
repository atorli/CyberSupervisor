using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CyberSupervisor;

public sealed class PixelCatSprite : FrameworkElement
{
    public static readonly DependencyProperty MoodProperty =
        DependencyProperty.Register(
            nameof(Mood),
            typeof(SupervisorMood),
            typeof(PixelCatSprite),
            new PropertyMetadata(SupervisorMood.Vibing, OnMoodChanged));

    public SupervisorMood Mood
    {
        get => (SupervisorMood)GetValue(MoodProperty);
        set => SetValue(MoodProperty, value);
    }

    private enum FrameId
    {
        IdleOpen,
        BlinkHalf,
        BlinkClosed,
        VibingHappy,
        YawnPrep,
        YawnWide,
        YawnPeak,
        Sleep1,
        Sleep2
    }

    private readonly record struct AnimStep(FrameId Frame, int DurationMs);

    private static readonly Dictionary<char, uint> Palette = new()
    {
        ['.'] = 0x00000000, // 透明
        ['O'] = 0xFF6B3E52, // 温柔可可莓果描边
        ['W'] = 0xFFFFFDFD, // 奶油白毛毛
        ['C'] = 0xFFFFD6E7, // 草莓奶昔浅粉阴影
        ['P'] = 0xFFFF85B3, // 樱花粉耳蜗 & 腮红
        ['E'] = 0xFF4A2538, // 亮晶晶深棕眼睛
        ['M'] = 0xFFFF4D88, // 张嘴打哈欠草莓内腔
        ['T'] = 0xFFFFB3CC, // 粉色小舌头
        ['B'] = 0xFF7DD3FC, // 困困小泪花 & 呼噜鼻涕泡
        ['Z'] = 0xFFFF5C93, // 飘浮小 Zzz
    };

    private static readonly Dictionary<FrameId, BitmapSource> Frames = BuildAllFrames();

    private readonly DispatcherTimer _timer = new();
    private readonly Random _rng = new();
    private readonly Queue<AnimStep> _queue = new();
    private FrameId _currentFrame = FrameId.IdleOpen;

    public PixelCatSprite()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        SnapsToDevicePixels = true;

        _timer.Tick += OnAnimTick;
        Loaded += (_, _) => RestartMoodAnimation();
        Unloaded += (_, _) => _timer.Stop();
    }

    private static void OnMoodChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((PixelCatSprite)d).RestartMoodAnimation();
    }

    private void RestartMoodAnimation()
    {
        _timer.Stop();
        _queue.Clear();

        // 切换状态时立刻展示该状态最有代表性的第一帧，方便点击 ⚡ 预览
        switch (Mood)
        {
            case SupervisorMood.Vibing:
                _queue.Enqueue(new(FrameId.VibingHappy, 320));
                _queue.Enqueue(new(FrameId.IdleOpen, 900));
                break;

            case SupervisorMood.Yawning:
                EnqueueYawnSequence();
                break;

            case SupervisorMood.SleepPolice:
                EnqueueSleepCycle();
                break;
        }

        AdvanceStep();
    }

    private void OnAnimTick(object? sender, EventArgs e) => AdvanceStep();

    private void AdvanceStep()
    {
        if (_queue.Count == 0)
        {
            RefillQueueForCurrentMood();
        }

        var step = _queue.Dequeue();
        _currentFrame = step.Frame;
        InvalidateVisual();

        _timer.Interval = TimeSpan.FromMilliseconds(step.DurationMs);
        _timer.Start();
    }

    private void RefillQueueForCurrentMood()
    {
        switch (Mood)
        {
            case SupervisorMood.Vibing:
                // 随机发呆 1.8~3.6 秒后自然眨眼，偶尔开心眯眼小跳
                _queue.Enqueue(new(FrameId.IdleOpen, _rng.Next(1800, 3600)));
                if (_rng.NextDouble() < 0.28)
                {
                    _queue.Enqueue(new(FrameId.VibingHappy, 240));
                    _queue.Enqueue(new(FrameId.IdleOpen, 180));
                    _queue.Enqueue(new(FrameId.VibingHappy, 240));
                }
                else
                {
                    _queue.Enqueue(new(FrameId.BlinkHalf, 65));
                    _queue.Enqueue(new(FrameId.BlinkClosed, 110));
                    _queue.Enqueue(new(FrameId.BlinkHalf, 65));
                }
                break;

            case SupervisorMood.Yawning:
                // 困困眨眼一会儿，再张大嘴打个舒畅大哈欠
                _queue.Enqueue(new(FrameId.IdleOpen, _rng.Next(900, 1600)));
                _queue.Enqueue(new(FrameId.BlinkClosed, 160));
                _queue.Enqueue(new(FrameId.IdleOpen, 450));
                EnqueueYawnSequence();
                break;

            case SupervisorMood.SleepPolice:
                EnqueueSleepCycle();
                break;
        }
    }

    private void EnqueueYawnSequence()
    {
        _queue.Enqueue(new(FrameId.YawnPrep, 220));
        _queue.Enqueue(new(FrameId.YawnWide, 240));
        _queue.Enqueue(new(FrameId.YawnPeak, 680));
        _queue.Enqueue(new(FrameId.YawnWide, 220));
        _queue.Enqueue(new(FrameId.YawnPrep, 180));
        _queue.Enqueue(new(FrameId.BlinkClosed, 160));
    }

    private void EnqueueSleepCycle()
    {
        _queue.Enqueue(new(FrameId.Sleep1, 560));
        _queue.Enqueue(new(FrameId.Sleep2, 560));
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (!Frames.TryGetValue(_currentFrame, out var bmp)) return;

        // 按整数倍放大像素，保证格子横平竖直绝不发虚
        double maxSide = Math.Min(ActualWidth, ActualHeight);
        int scale = Math.Max(1, (int)(maxSide / 16));
        double drawSize = scale * 16;

        double x = Math.Floor((ActualWidth - drawSize) * 0.5);
        double y = Math.Floor((ActualHeight - drawSize) * 0.5);

        dc.DrawImage(bmp, new Rect(x, y, drawSize, drawSize));
    }

    private static Dictionary<FrameId, BitmapSource> BuildAllFrames() => new()
    {
        [FrameId.IdleOpen] = Bake(new[]
        {
            "................",
            "................",
            "..OO........OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWEEWWWWEEWWWO",
            "OWWWEEWWWWEEWWWO",
            "OWPPWWOWWOWWPPWO",
            "OWWWWWWOOWWWWWWO",
            ".OWWWWWWWWWWWWO.",
            "..OOWWWWWWWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO.."
        }),

        [FrameId.BlinkHalf] = Bake(new[]
        {
            "................",
            "................",
            "..OO........OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWWWWWWWWWWWWO",
            "OWWWEEWWWWEEWWWO",
            "OWPPWWOWWOWWPPWO",
            "OWWWWWWOOWWWWWWO",
            ".OWWWWWWWWWWWWO.",
            "..OOWWWWWWWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO.."
        }),

        [FrameId.BlinkClosed] = Bake(new[]
        {
            "................",
            "................",
            "..OO........OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWWWWWWWWWWWWO",
            "OWWEEEWWWWEEEWWO",
            "OWPPWWOWWOWWPPWO",
            "OWWWWWWOOWWWWWWO",
            ".OWWWWWWWWWWWWO.",
            "..OOWWWWWWWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO.."
        }),

        [FrameId.VibingHappy] = Bake(new[]
        {
            "................",
            "..OO........OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWEEWWWWEEWWWO",
            "OWWEWWEWWWEWWEWO",
            "OWPPWWOWWOWWPPWO",
            "OWWWWWWOOWWWWWWO",
            ".OWWWWWWWWWWWWO.",
            "..OOWWWWWWWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO..",
            "................"
        }),

        [FrameId.YawnPrep] = Bake(new[]
        {
            "................",
            "................",
            "..OO........OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWWWWWWWWWWWWO",
            "OWWBEEWWWWEEBWWO",
            "OWPPWWWOOWWWPPWO",
            "OWWWWWOMMOWWWWWO",
            ".OWWWWWOOWWWWWO.",
            "..OOWWWWWWWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO.."
        }),

        [FrameId.YawnWide] = Bake(new[]
        {
            "................",
            "..OO........OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWWWWWWWWWWWWO",
            "OWWBEEWWWWEEBWWO",
            "OWPPWWOOOOWWPPWO",
            "OWWWWOMMMMOWWWWO",
            ".OWWWOMTTMOWWWO.",
            "..OOWWOOOOWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO..",
            "................"
        }),

        [FrameId.YawnPeak] = Bake(new[]
        {
            "..OO........OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWEWWWWWWEWWWO",
            "OWWBWEWWWWEWBWWO",
            "OWPPWWOOOOWWPPWO",
            "OWWWWOMMMMOWWWWO",
            "OWWWWOMMMMOWWWWO",
            ".OWWWOMTTMOWWWO.",
            "..OOWWOOOOWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO..",
            "................"
        }),

        [FrameId.Sleep1] = Bake(new[]
        {
            "................",
            ".......ZZZ......",
            "..OO....Z...OO..",
            ".OWPO..ZZZ.OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWWWWWWWWWWWWO",
            "OWWEEEWWWWEEEWWO",
            "OWPPWWWWBWWWPPWO",
            "OWWWWWWOOWWWWWWO",
            ".OWWWWWWWWWWWWO.",
            "..OOWWWWWWWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO.."
        }),

        [FrameId.Sleep2] = Bake(new[]
        {
            "........ZZZ.....",
            ".........Z......",
            "..OO....ZZZ.OO..",
            ".OWPO......OPWO.",
            ".OWPWOOOOOOWPWO.",
            ".OWWWWWWWWWWWWO.",
            "OWWWWWWWWWWWWWWO",
            "OWWWWWWWWWWWWWWO",
            "OWWEEEWWWWEEEWWO",
            "OWPPWWWWBBWWPPWO",
            "OWWWWWWOBBWWWWWO",
            ".OWWWWWWWWWWWWO.",
            "..OOWWWWWWWWOO..",
            ".OWWOOCCCCOOWWO.",
            ".OWWWOCCCCOWWWO.",
            "..OOOOOOOOOOOO.."
        }),
    };

    private static BitmapSource Bake(string[] rows)
    {
        const int size = 16;
        byte[] pixels = new byte[size * size * 4];

        for (int y = 0; y < size && y < rows.Length; y++)
        {
            string row = rows[y];
            for (int x = 0; x < size && x < row.Length; x++)
            {
                if (!Palette.TryGetValue(row[x], out uint argb)) continue;

                int idx = (y * size + x) * 4;
                pixels[idx + 0] = (byte)(argb & 0xFF);         // B
                pixels[idx + 1] = (byte)((argb >> 8) & 0xFF);  // G
                pixels[idx + 2] = (byte)((argb >> 16) & 0xFF); // R
                pixels[idx + 3] = (byte)((argb >> 24) & 0xFF); // A
            }
        }

        var wb = new WriteableBitmap(size, size, 96, 96, PixelFormats.Bgra32, null);
        wb.WritePixels(new Int32Rect(0, 0, size, size), pixels, size * 4, 0);
        wb.Freeze();
        return wb;
    }
}