using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace CyberSupervisor;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x5142;

    private readonly SupervisorViewModel _vm = new();
    private readonly AudioLoopbackService _audio = new();
    private readonly TrayService _tray;

    private IntPtr _hwnd;
    private HwndSource? _hwndSource;
    private bool _hasShownHideTip;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        ScopeCanvas.AudioSource = _audio;

        _tray = new TrayService(
            isWindowVisible: () => IsVisible,
            toggleVisible: ToggleVisibility,
            toggleClickThrough: ToggleClickThrough,
            cyclePreviewMood: () => _vm.CyclePreviewMoodCommand.Execute(null),
            resetStreak: () => _vm.ResetStreakCommand.Execute(null),
            exitApp: ExitApplication);

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 18;
        Top = area.Bottom - Height - 18;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.SetClickThrough(_hwnd, false);

        NativeMethods.RegisterHotKey(
            _hwnd, HotkeyId,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT,
            NativeMethods.VK_M);

        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            ToggleClickThrough();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void ToggleClickThrough()
    {
        _vm.IsClickThrough = !_vm.IsClickThrough;
        if (_hwnd != IntPtr.Zero)
            NativeMethods.SetClickThrough(_hwnd, _vm.IsClickThrough);

        Opacity = _vm.IsClickThrough ? 0.78 : 1.0;
        _tray.UpdateClickThroughState(_vm.IsClickThrough);
    }

    private void ToggleVisibility()
    {
        if (IsVisible)
        {
            HideToTray();
        }
        else
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }
    }

    private void HideToTray()
    {
        Hide();
        if (!_hasShownHideTip)
        {
            _hasShownHideTip = true;
            _tray.ShowTip("小然躲进托盘啦 🎀", "左键点托盘小头像就能把我再叫出来，右键可以退出哦~");
        }
    }

    private void ExitApplication() => Close();

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        if (!_vm.IsClickThrough && e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    // 点右上角 × 先收进托盘，真正退出走托盘右键菜单
    private void OnCloseClick(object sender, RoutedEventArgs e) => HideToTray();

    protected override void OnClosed(EventArgs e)
    {
        _hwndSource?.RemoveHook(WndProc);
        if (_hwnd != IntPtr.Zero)
            NativeMethods.UnregisterHotKey(_hwnd, HotkeyId);

        _tray.Dispose();
        _audio.Dispose();
        _vm.Dispose();
        base.OnClosed(e);
    }
}