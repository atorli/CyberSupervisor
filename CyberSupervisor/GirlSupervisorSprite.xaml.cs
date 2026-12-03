using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace CyberSupervisor;

public partial class GirlSupervisorSprite : UserControl
{
    public static readonly DependencyProperty MoodProperty =
        DependencyProperty.Register(
            nameof(Mood),
            typeof(SupervisorMood),
            typeof(GirlSupervisorSprite),
            new PropertyMetadata(SupervisorMood.Vibing, OnMoodChanged));

    public SupervisorMood Mood
    {
        get => (SupervisorMood)GetValue(MoodProperty);
        set => SetValue(MoodProperty, value);
    }

    private readonly DispatcherTimer _cycleTimer = new();
    private readonly DispatcherTimer _holdTimer = new();
    private readonly Random _rng = new();

    private Storyboard? _floatStoryboard;
    private Storyboard? _sleepStoryboard;
    private bool _isLoaded;

    public GirlSupervisorSprite()
    {
        InitializeComponent();

        _cycleTimer.Tick += OnCycleTick;
        _holdTimer.Tick += OnHoldEndTick;

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            _floatStoryboard = (Storyboard)Resources["FloatingParticles"];
            _sleepStoryboard = (Storyboard)Resources["SleepEffectsStoryboard"];
            ApplyMoodState(Mood);
        };

        Unloaded += (_, _) =>
        {
            _isLoaded = false;
            StopTimersAndEffects();
        };
    }

    private static void OnMoodChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GirlSupervisorSprite sprite && sprite._isLoaded)
        {
            sprite.ApplyMoodState((SupervisorMood)e.NewValue);
        }
    }

    private void ApplyMoodState(SupervisorMood mood)
    {
        StopTimersAndEffects();

        // 重置所有覆盖层
        BlinkEyesOverlay.Visibility = Visibility.Collapsed;
        YawnFaceOverlay.Visibility = Visibility.Collapsed;
        NightTint.Visibility = Visibility.Collapsed;
        VibingParticles.Visibility = Visibility.Collapsed;
        YawningParticles.Visibility = Visibility.Collapsed;
        SleepParticles.Visibility = Visibility.Collapsed;
        BlushOverlay.Opacity = 0.35;

        // 重置身体变换动画
        BodyScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        BodyScale.ScaleX = 1.0;
        BodyScale.ScaleY = 1.0;
        BodyRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        BodyRotate.Angle = 0;
        BodyTrans.BeginAnimation(TranslateTransform.YProperty, null);
        BodyTrans.Y = 0;

        switch (mood)
        {
            case SupervisorMood.Vibing:
                VibingParticles.Visibility = Visibility.Visible;
                _floatStoryboard?.Begin(this, true);

                // 轻快柔和的小弹跳
                var bounceAnim = new DoubleAnimation
                {
                    From = 1.0,
                    To = 1.035,
                    Duration = TimeSpan.FromSeconds(0.52),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                BodyScale.BeginAnimation(ScaleTransform.ScaleYProperty, bounceAnim);

                ScheduleNextCycle(1200, 2600);
                break;

            case SupervisorMood.Yawning:
                YawningParticles.Visibility = Visibility.Visible;
                BlushOverlay.Opacity = 0.65;

                // 困倦左右微晃
                var swayAnim = new DoubleAnimation
                {
                    From = -2.8,
                    To = 2.8,
                    Duration = TimeSpan.FromSeconds(1.7),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                BodyRotate.BeginAnimation(RotateTransform.AngleProperty, swayAnim);

                // 切进来立刻打一个哈欠，方便点 ⚡ 预览！
                TriggerYawn();
                break;

            case SupervisorMood.SleepPolice:
                SleepParticles.Visibility = Visibility.Visible;
                NightTint.Visibility = Visibility.Visible;
                BlinkEyesOverlay.Visibility = Visibility.Visible;
                BlushOverlay.Opacity = 0.50;

                _sleepStoryboard?.Begin(this, true);

                // 沉睡慢呼吸
                var sleepBreath = new DoubleAnimation
                {
                    From = 1.0,
                    To = 0.965,
                    Duration = TimeSpan.FromSeconds(1.35),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                BodyScale.BeginAnimation(ScaleTransform.ScaleYProperty, sleepBreath);
                break;
        }
    }

    private void OnCycleTick(object? sender, EventArgs e)
    {
        _cycleTimer.Stop();

        if (Mood == SupervisorMood.Vibing)
        {
            // 自然眨眼 130ms
            BlinkEyesOverlay.Visibility = Visibility.Visible;
            _holdTimer.Interval = TimeSpan.FromMilliseconds(130);
            _holdTimer.Start();
        }
        else if (Mood == SupervisorMood.Yawning)
        {
            TriggerYawn();
        }
    }

    private void TriggerYawn()
    {
        BlinkEyesOverlay.Visibility = Visibility.Collapsed;
        YawnFaceOverlay.Visibility = Visibility.Visible;

        // 打哈欠持续 1.15 秒后恢复睁眼
        _holdTimer.Interval = TimeSpan.FromMilliseconds(1150);
        _holdTimer.Start();
    }

    private void OnHoldEndTick(object? sender, EventArgs e)
    {
        _holdTimer.Stop();

        if (Mood == SupervisorMood.Vibing)
        {
            BlinkEyesOverlay.Visibility = Visibility.Collapsed;
            ScheduleNextCycle(1800, 3800);
        }
        else if (Mood == SupervisorMood.Yawning)
        {
            YawnFaceOverlay.Visibility = Visibility.Collapsed;
            ScheduleNextCycle(1600, 3000);
        }
    }

    private void ScheduleNextCycle(int minMs, int maxMs)
    {
        _cycleTimer.Interval = TimeSpan.FromMilliseconds(_rng.Next(minMs, maxMs));
        _cycleTimer.Start();
    }

    private void StopTimersAndEffects()
    {
        _cycleTimer.Stop();
        _holdTimer.Stop();
        _floatStoryboard?.Stop(this);
        _sleepStoryboard?.Stop(this);
    }
}