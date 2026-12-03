using System;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CyberSupervisor;

public enum SupervisorMood
{
    Vibing,      // 元气陪伴态
    Yawning,     // 哈欠预警态（该喝水啦）
    SleepPolice  // 深夜/过劳强力劝睡态
}

public partial class SupervisorViewModel : ObservableObject, IDisposable
{
    private readonly DispatcherTimer _timer;
    private int _activeSeconds;
    private bool _manualPreview;

    private const int YawnThresholdSec = 45 * 60;
    private const int PoliceThresholdSec = 75 * 60;
    private const double IdleResetSec = 5 * 60;

    [ObservableProperty] private SupervisorMood _mood = SupervisorMood.Vibing;
    [ObservableProperty] private string _statusText = "小猫伴奏中 · 安心敲代码吧 ♪";
    [ObservableProperty] private string _streakDisplay = "00:00";
    [ObservableProperty] private double _noiseIntensity = 0.0;
    [ObservableProperty] private bool _isClickThrough;

    public SupervisorViewModel()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTick;
        _timer.Start();
        ApplyMoodPresentation(Mood);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        double idle = NativeMethods.GetIdleSeconds();
        if (idle >= IdleResetSec)
            _activeSeconds = 0;
        else if (idle < 30)
            _activeSeconds++;

        StreakDisplay = TimeSpan.FromSeconds(_activeSeconds).ToString(@"mm\:ss");

        if (_manualPreview) return;

        var now = DateTime.Now;
        bool isLateNight = now.Hour >= 23 && now.Minute >= 30 || now.Hour < 5;

        SupervisorMood next = (isLateNight || _activeSeconds >= PoliceThresholdSec)
            ? SupervisorMood.SleepPolice
            : _activeSeconds >= YawnThresholdSec
                ? SupervisorMood.Yawning
                : SupervisorMood.Vibing;

        if (next != Mood)
        {
            Mood = next;
            ApplyMoodPresentation(next);
        }
    }

    [RelayCommand]
    private void CyclePreviewMood()
    {
        _manualPreview = true;
        Mood = Mood switch
        {
            SupervisorMood.Vibing => SupervisorMood.Yawning,
            SupervisorMood.Yawning => SupervisorMood.SleepPolice,
            _ => SupervisorMood.Vibing
        };
        ApplyMoodPresentation(Mood);
    }

    [RelayCommand]
    private void ResetStreak()
    {
        _manualPreview = false;
        _activeSeconds = 0;
        Mood = SupervisorMood.Vibing;
        ApplyMoodPresentation(Mood);
    }

    private void ApplyMoodPresentation(SupervisorMood mood)
    {
        switch (mood)
        {
            case SupervisorMood.Vibing:
                StatusText = "小猫伴奏中 · 安心敲代码吧 ♪";
                NoiseIntensity = 0.0;
                break;

            case SupervisorMood.Yawning:
                StatusText = "哈欠~ 喝口温水眨眨眼呀 ♡";
                NoiseIntensity = 0.25;
                break;

            case SupervisorMood.SleepPolice:
                StatusText = "Zzz 伸个懒腰，准备睡觉啦！";
                NoiseIntensity = 0.75;
                break;
        }
    }

    public void Dispose() => _timer.Stop();
}