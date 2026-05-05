using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NekoMeter.Models;

namespace NekoMeter;

public partial class MainWindow : Window
{
    private static readonly Brush CoolBrush = CreateBrush(Color.FromRgb(110, 193, 255));
    private static readonly Brush WarmBrush = CreateBrush(Color.FromRgb(247, 193, 94));
    private static readonly Brush HotBrush = CreateBrush(Color.FromRgb(255, 122, 122));
    private static readonly Brush NeutralBrush = CreateBrush(Color.FromRgb(160, 171, 183));
    private static readonly Brush CoolBadgeBrush = CreateBrush(Color.FromArgb(70, 110, 193, 255));
    private static readonly Brush WarmBadgeBrush = CreateBrush(Color.FromArgb(90, 247, 193, 94));
    private static readonly Brush HotBadgeBrush = CreateBrush(Color.FromArgb(95, 255, 122, 122));
    private static readonly Brush NeutralBadgeBrush = CreateBrush(Color.FromArgb(50, 160, 171, 183));
    private static readonly Brush RootCoolBorderBrush = CreateBrush(Color.FromArgb(75, 110, 193, 255));
    private static readonly Brush RootWarmBorderBrush = CreateBrush(Color.FromArgb(90, 247, 193, 94));
    private static readonly Brush RootHotBorderBrush = CreateBrush(Color.FromArgb(110, 255, 122, 122));

    private bool _allowClose;
    private bool _userMovedWindow;

    public MainWindow()
    {
        InitializeComponent();
    }

    public void ApplyStatus(SystemStatus status)
    {
        CpuTextBlock.Text = status.CpuOverlayText;
        CpuBadgeText.Text = status.CpuUsagePercent is int cpuPercent ? $"{cpuPercent}%" : "--%";
        MemoryTextBlock.Text = status.MemoryOverlayText;
        MemoryBadgeText.Text = status.MemoryUsagePercent is int memoryPercent ? $"{memoryPercent}%" : "--%";

        ApplyMetricStyle(status.CpuUsagePercent, status.IsCpuWarm, status.IsCpuHot, CpuPanel, CpuBar, CpuBarScale, CpuBadge);
        ApplyMetricStyle(status.MemoryUsagePercent, status.IsMemoryWarm, status.IsMemoryHot, MemoryPanel, MemoryBar, MemoryBarScale, MemoryBadge);

        RootCard.BorderBrush = status.IsAnyHot
            ? RootHotBorderBrush
            : status.IsAnyWarm
                ? RootWarmBorderBrush
                : RootCoolBorderBrush;
    }

    public void PrepareForDisplay()
    {
        UpdateLayout();

        if (!_userMovedWindow)
        {
            PositionNearBottomRight();
            return;
        }

        ClampToWorkArea();
    }

    public void CloseForExit()
    {
        _allowClose = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void RootCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        try
        {
            DragMove();
            _userMovedWindow = true;
            ClampToWorkArea();
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void ApplyMetricStyle(
        int? percent,
        bool isWarm,
        bool isHot,
        Border panel,
        Border bar,
        ScaleTransform scaleTransform,
        Border badge)
    {
        var accentBrush = isHot
            ? HotBrush
            : isWarm
                ? WarmBrush
                : percent.HasValue
                    ? CoolBrush
                    : NeutralBrush;

        var badgeBrush = isHot
            ? HotBadgeBrush
            : isWarm
                ? WarmBadgeBrush
                : percent.HasValue
                    ? CoolBadgeBrush
                    : NeutralBadgeBrush;

        panel.BorderBrush = accentBrush;
        bar.Background = accentBrush;
        badge.Background = badgeBrush;
        scaleTransform.ScaleX = Math.Clamp((percent ?? 0) / 100d, 0d, 1d);
    }

    private void PositionNearBottomRight()
    {
        var workArea = SystemParameters.WorkArea;
        var width = ActualWidth > 0 ? ActualWidth : Width;
        var height = ActualHeight > 0 ? ActualHeight : Height;

        Left = workArea.Right - width - 18;
        Top = workArea.Bottom - height - 18;
    }

    private void ClampToWorkArea()
    {
        var workArea = SystemParameters.WorkArea;
        var width = ActualWidth > 0 ? ActualWidth : Width;
        var height = ActualHeight > 0 ? ActualHeight : Height;

        Left = Math.Clamp(Left, workArea.Left, workArea.Right - width);
        Top = Math.Clamp(Top, workArea.Top, workArea.Bottom - height);
    }

    private static Brush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
