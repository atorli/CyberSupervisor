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
    private IntPtr _hwnd;
    private HwndSource? _hwndSource;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        ScopeCanvas.AudioSource = _audio;

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // 自动乖乖蹲到屏幕右下角
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 18;
        Top = area.Bottom - Height - 18;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.SetClickThrough(_hwnd, false);

        // 注册全局快捷键 Ctrl + Alt + M 切换鼠标穿透
        NativeMethods.RegisterHotKey(_hwnd, HotkeyId, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, NativeMethods.VK_M);
        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            _vm.IsClickThrough = !_vm.IsClickThrough;
            NativeMethods.SetClickThrough(_hwnd, _vm.IsClickThrough);
            Opacity = _vm.IsClickThrough ? 0.78 : 1.0;
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        if (!_vm.IsClickThrough && e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        _hwndSource?.RemoveHook(WndProc);
        if (_hwnd != IntPtr.Zero)
            NativeMethods.UnregisterHotKey(_hwnd, HotkeyId);

        _audio.Dispose();
        _vm.Dispose();
        base.OnClosed(e);
    }
}