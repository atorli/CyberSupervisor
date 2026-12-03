using System;
using System.IO;
using System.Windows;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace CyberSupervisor;

public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly WinForms.ContextMenuStrip _menu;
    private readonly WinForms.ToolStripMenuItem _toggleVisibleItem;
    private readonly WinForms.ToolStripMenuItem _clickThroughItem;
    private readonly WinForms.ToolStripMenuItem _autoStartItem;
    private readonly Drawing.Icon _trayIcon;

    public TrayService(
        Func<bool> isWindowVisible,
        Action toggleVisible,
        Action toggleClickThrough,
        Action cyclePreviewMood,
        Action resetStreak,
        Action exitApp)
    {
        _trayIcon = LoadAvatarIcon();

        _menu = new WinForms.ContextMenuStrip();

        _toggleVisibleItem = new WinForms.ToolStripMenuItem("🙈 隐藏到托盘");
        _toggleVisibleItem.Click += (_, _) => toggleVisible();

        _clickThroughItem = new WinForms.ToolStripMenuItem("👻 幽灵穿透模式 (Ctrl+Alt+M)");
        _clickThroughItem.Click += (_, _) => toggleClickThrough();

        var previewItem = new WinForms.ToolStripMenuItem("⚡ 切换表情状态预览");
        previewItem.Click += (_, _) => cyclePreviewMood();

        var resetItem = new WinForms.ToolStripMenuItem("↺ 已休息 / 重置计时");
        resetItem.Click += (_, _) => resetStreak();

        _autoStartItem = new WinForms.ToolStripMenuItem("🚀 开机自动启动")
        {
            Checked = AutoStartService.IsEnabled()
        };
        _autoStartItem.Click += (_, _) =>
        {
            bool target = !_autoStartItem.Checked;
            if (AutoStartService.SetEnabled(target))
            {
                _autoStartItem.Checked = target;
                ShowTip(
                    target ? "开机自启已开启 🎀" : "开机自启已关闭",
                    target ? "以后每次开机，监督娘都会准时在右下角等你哦~" : "已从系统开机启动项中移除。");
            }
        };

        var exitItem = new WinForms.ToolStripMenuItem("🚪 退出摸鱼监督娘");
        exitItem.Click += (_, _) => exitApp();

        _menu.Items.AddRange(new WinForms.ToolStripItem[]
        {
            _toggleVisibleItem,
            _clickThroughItem,
            previewItem,
            resetItem,
            new WinForms.ToolStripSeparator(),
            _autoStartItem,
            new WinForms.ToolStripSeparator(),
            exitItem
        });

        // 每次右键展开前自动同步最新文案和自启状态
        _menu.Opening += (_, _) =>
        {
            _toggleVisibleItem.Text = isWindowVisible() ? "🙈 隐藏到托盘" : "🎀 显示监督娘";
            _autoStartItem.Checked = AutoStartService.IsEnabled();
        };

        _notifyIcon = new WinForms.NotifyIcon
        {
            Icon = _trayIcon,
            Text = "🎀 摸鱼监督娘（左键显隐 · 右键菜单）",
            ContextMenuStrip = _menu,
            Visible = true
        };

        // 左键单击托盘图标，丝滑切换显示/隐藏
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == WinForms.MouseButtons.Left)
                toggleVisible();
        };
    }

    /// <summary>同步菜单里“幽灵穿透”的勾选状态</summary>
    public void UpdateClickThroughState(bool isClickThrough)
    {
        _clickThroughItem.Checked = isClickThrough;
    }

    public void ShowTip(string title, string message)
    {
        StrawberryToastWindow.ShowToast(title, message, durationSeconds: 2.8);
    }

    private static Drawing.Icon LoadAvatarIcon()
    {
        try
        {
            // 1. 优先读内嵌 WPF Resource（开机自启时路径 100% 稳定）
            var res = Application.GetResourceStream(new Uri("pack://application:,,,/avatar.png"));
            if (res?.Stream is not null)
            {
                using (res.Stream)
                    return CreateIconFromStream(res.Stream);
            }

            // 2. 兜底读程序目录下的本地图片
            foreach (string name in new[] { "avatar_circle.png", "avatar.png" })
            {
                string path = Path.Combine(AppContext.BaseDirectory, name);
                if (File.Exists(path))
                {
                    using var fs = File.OpenRead(path);
                    return CreateIconFromStream(fs);
                }
            }
        }
        catch
        {
            // 回退默认图标
        }

        return (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
    }

    private static Drawing.Icon CreateIconFromStream(Stream stream)
    {
        using var src = new Drawing.Bitmap(stream);
        using var resized = new Drawing.Bitmap(32, 32);
        using (var g = Drawing.Graphics.FromImage(resized))
        {
            g.InterpolationMode = Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.HighQuality;
            g.DrawImage(src, 0, 0, 32, 32);
        }

        IntPtr hIcon = resized.GetHicon();
        try
        {
            using var temp = Drawing.Icon.FromHandle(hIcon);
            return (Drawing.Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }

    public void Dispose()
    {
        // 先藏图标再销毁，避免任务栏留下“幽灵残影”
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _trayIcon.Dispose();
    }
}