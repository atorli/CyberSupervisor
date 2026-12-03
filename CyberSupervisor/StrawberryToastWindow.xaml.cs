using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace CyberSupervisor;

public partial class StrawberryToastWindow : Window
{
    private static StrawberryToastWindow? _activeToast;

    private readonly DispatcherTimer _dismissTimer = new();
    private readonly Action? _onClick;
    private readonly TimeSpan _duration;

    private Storyboard? _showAnim;
    private Storyboard? _hideAnim;
    private Storyboard? _progressAnim;
    private DateTime _resumeTimestamp;
    private TimeSpan _remaining;
    private bool _isClosing;

    private StrawberryToastWindow(string title, string message, TimeSpan duration, Action? onClick)
    {
        InitializeComponent();

        TitleText.Text = title;
        MessageText.Text = message;
        _duration = duration;
        _remaining = duration;
        _onClick = onClick;

        _dismissTimer.Tick += (_, _) => BeginDismiss();
        Loaded += OnLoaded;
    }

    /// <summary>在屏幕右下角弹出草莓粉自定义提示气泡</summary>
    public static void ShowToast(string title, string message, double durationSeconds = 2.6, Action? onClick = null)
    {
        var app = Application.Current;
        if (app is null) return;

        void ShowCore()
        {
            // 若已有旧气泡正在显示，先立刻收掉，避免叠在一起
            if (_activeToast is { } oldToast)
            {
                _activeToast = null;
                oldToast.CloseImmediately();
            }

            var toast = new StrawberryToastWindow(title, message, TimeSpan.FromSeconds(durationSeconds), onClick);
            _activeToast = toast;
            toast.Show();
        }

        if (app.Dispatcher.CheckAccess())
            ShowCore();
        else
            app.Dispatcher.BeginInvoke(ShowCore);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // 藏出 Alt+Tab 列表，纯后台飘浮提示
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
        NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_TOOLWINDOW);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // 等 SizeToContent 算完真实高度后，再贴紧屏幕右下角
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 10;
        Top = area.Bottom - ActualHeight - 10;

        _showAnim = (Storyboard)Resources["ShowAnim"];
        _hideAnim = (Storyboard)Resources["HideAnim"];
        _progressAnim = (Storyboard)Resources["ProgressAnim"];

        if (_progressAnim.Children[0] is DoubleAnimation barAnim)
            barAnim.Duration = _duration;

        _showAnim.Begin(this);
        _progressAnim.Begin(this, isControllable: true);

        _resumeTimestamp = DateTime.UtcNow;
        _dismissTimer.Interval = _remaining;
        _dismissTimer.Start();
    }

    private void OnCardMouseEnter(object sender, MouseEventArgs e)
    {
        if (_isClosing) return;

        // 鼠标悬停时暂停倒计时与进度条
        _dismissTimer.Stop();
        var elapsed = DateTime.UtcNow - _resumeTimestamp;
        _remaining = _remaining > elapsed ? _remaining - elapsed : TimeSpan.FromMilliseconds(250);
        _progressAnim?.Pause(this);
    }

    private void OnCardMouseLeave(object sender, MouseEventArgs e)
    {
        if (_isClosing) return;

        _resumeTimestamp = DateTime.UtcNow;
        _dismissTimer.Interval = _remaining;
        _dismissTimer.Start();
        _progressAnim?.Resume(this);
    }

    private void OnCardClick(object sender, MouseButtonEventArgs e)
    {
        _onClick?.Invoke();
        BeginDismiss();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => BeginDismiss();

    private void BeginDismiss()
    {
        if (_isClosing) return;
        _isClosing = true;

        _dismissTimer.Stop();
        _progressAnim?.Stop(this);

        if (_hideAnim is null)
        {
            Close();
            return;
        }

        var anim = _hideAnim.Clone();
        anim.Completed += (_, _) => Close();
        anim.Begin(this);
    }

    private void CloseImmediately()
    {
        _isClosing = true;
        _dismissTimer.Stop();
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _dismissTimer.Stop();
        if (ReferenceEquals(_activeToast, this))
            _activeToast = null;
        base.OnClosed(e);
    }
}