using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Hardcodet.Wpf.TaskbarNotification;
using NekoMeter.Models;

namespace NekoMeter;

public partial class App : Application
{
    private DispatcherTimer? _refreshTimer;
    private TaskbarIcon? _notifyIcon;
    private SystemMonitorService? _monitorService;
    private MainWindow? _overlayWindow;
    private MenuItem? _showMenuItem;
    private MenuItem? _hideMenuItem;
    private bool _isShuttingDown;
    private bool _resourcesReleased;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _monitorService = new SystemMonitorService();
        _overlayWindow = new MainWindow();
        MainWindow = _overlayWindow;

        _notifyIcon = CreateNotifyIcon();

        _refreshTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _refreshTimer.Tick += RefreshTimer_Tick;
        _refreshTimer.Start();

        RefreshStatus();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ReleaseResources();
        base.OnExit(e);
    }

    private TaskbarIcon CreateNotifyIcon()
    {
        var menu = new ContextMenu();
        menu.Opened += (_, _) => UpdateMenuState();

        _showMenuItem = new MenuItem { Header = "表示" };
        _showMenuItem.Click += (_, _) => ShowOverlay();

        _hideMenuItem = new MenuItem { Header = "非表示" };
        _hideMenuItem.Click += (_, _) => HideOverlay();

        var exitMenuItem = new MenuItem { Header = "終了" };
        exitMenuItem.Click += (_, _) => ExitApplication();

        menu.Items.Add(_showMenuItem);
        menu.Items.Add(_hideMenuItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(exitMenuItem);

        return new TaskbarIcon
        {
            Visibility = Visibility.Visible,
            ContextMenu = menu,
            ToolTipText = "CPU: --%\nMEM: -- / -- GB --%",
            IconSource = CreateTrayIcon(SystemStatus.Create(null, null, null, null))
        };
    }

    private void RefreshTimer_Tick(object? sender, EventArgs e)
    {
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        var status = _monitorService?.GetCurrentStatus() ?? SystemStatus.Create(null, null, null, null);

        _overlayWindow?.ApplyStatus(status);

        if (_notifyIcon is not null)
        {
            _notifyIcon.ToolTipText = status.TrayToolTipText;
            _notifyIcon.IconSource = CreateTrayIcon(status);
        }
    }

    private void ShowOverlay()
    {
        if (_overlayWindow is null)
        {
            return;
        }

        if (!_overlayWindow.IsVisible)
        {
            _overlayWindow.Show();
        }

        _overlayWindow.PrepareForDisplay();
        _overlayWindow.Activate();
    }

    private void HideOverlay()
    {
        if (_overlayWindow?.IsVisible == true)
        {
            _overlayWindow.Hide();
        }
    }

    private void UpdateMenuState()
    {
        var isVisible = _overlayWindow?.IsVisible == true;

        if (_showMenuItem is not null)
        {
            _showMenuItem.IsEnabled = !isVisible;
        }

        if (_hideMenuItem is not null)
        {
            _hideMenuItem.IsEnabled = isVisible;
        }
    }

    private void ExitApplication()
    {
        if (_isShuttingDown)
        {
            return;
        }

        _isShuttingDown = true;
        ReleaseResources();

        if (_overlayWindow is not null)
        {
            _overlayWindow.CloseForExit();
            _overlayWindow = null;
        }

        Shutdown();
    }

    private void ReleaseResources()
    {
        if (_resourcesReleased)
        {
            return;
        }

        _resourcesReleased = true;

        if (_refreshTimer is not null)
        {
            _refreshTimer.Stop();
            _refreshTimer.Tick -= RefreshTimer_Tick;
            _refreshTimer = null;
        }

        if (_notifyIcon is not null)
        {
            _notifyIcon.Visibility = Visibility.Collapsed;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        _monitorService?.Dispose();
        _monitorService = null;
    }

    private static ImageSource CreateTrayIcon(SystemStatus status)
    {
        const int iconSize = 64;

        var frameColor = status.IsAnyHot
            ? Color.FromRgb(255, 122, 122)
            : status.IsAnyWarm
                ? Color.FromRgb(247, 193, 94)
                : Color.FromRgb(115, 220, 176);

        var cpuColor = status.IsCpuHot
            ? Color.FromRgb(255, 122, 122)
            : status.IsCpuWarm
                ? Color.FromRgb(247, 193, 94)
                : Color.FromRgb(110, 193, 255);

        var memoryColor = status.IsMemoryHot
            ? Color.FromRgb(255, 122, 122)
            : status.IsMemoryWarm
                ? Color.FromRgb(247, 193, 94)
                : Color.FromRgb(115, 220, 176);

        var visual = new DrawingVisual();
        using (var drawingContext = visual.RenderOpen())
        {
            var outlineBrush = new SolidColorBrush(frameColor);
            outlineBrush.Freeze();

            var fillBrush = new SolidColorBrush(Color.FromRgb(22, 28, 34));
            fillBrush.Freeze();

            var earFillBrush = new SolidColorBrush(Color.FromRgb(26, 34, 40));
            earFillBrush.Freeze();

            var outlinePen = new Pen(outlineBrush, 4);
            outlinePen.Freeze();

            drawingContext.DrawGeometry(
                earFillBrush,
                outlinePen,
                Geometry.Parse("M14,20 L24,6 L30,20 Z"));
            drawingContext.DrawGeometry(
                earFillBrush,
                outlinePen,
                Geometry.Parse("M34,20 L40,6 L50,20 Z"));
            drawingContext.DrawRoundedRectangle(fillBrush, outlinePen, new Rect(10, 16, 44, 36), 18, 18);

            drawingContext.DrawEllipse(Brushes.White, null, new Point(24, 31), 3, 3);
            drawingContext.DrawEllipse(Brushes.White, null, new Point(40, 31), 3, 3);
            drawingContext.DrawEllipse(outlineBrush, null, new Point(32, 38), 2.5, 2);
            drawingContext.DrawLine(outlinePen, new Point(28, 42), new Point(22, 45));
            drawingContext.DrawLine(outlinePen, new Point(36, 42), new Point(42, 45));

            DrawMeterBar(drawingContext, new Rect(16, 48, 32, 4), status.CpuUsagePercent, cpuColor);
            DrawMeterBar(drawingContext, new Rect(16, 55, 32, 4), status.MemoryUsagePercent, memoryColor);
        }

        var bitmap = new RenderTargetBitmap(iconSize, iconSize, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    private static void DrawMeterBar(DrawingContext drawingContext, Rect rect, int? percent, Color fillColor)
    {
        var trackBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
        trackBrush.Freeze();
        drawingContext.DrawRoundedRectangle(trackBrush, null, rect, 2, 2);

        if (percent is null or <= 0)
        {
            return;
        }

        var width = Math.Max(4, rect.Width * Math.Clamp(percent.Value, 0, 100) / 100d);
        var fillBrush = new SolidColorBrush(fillColor);
        fillBrush.Freeze();
        drawingContext.DrawRoundedRectangle(fillBrush, null, new Rect(rect.X, rect.Y, width, rect.Height), 2, 2);
    }
}
