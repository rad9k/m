using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using m0.UIWpf;

namespace m0_desktop_tests;

[Collection(DesktopGraphCollection.Name)]
public sealed class UiScaleDialogWindowTests
{
    static Window? lifetimeWindow;

    public UiScaleDialogWindowTests(
        DesktopBootstrapFixture fixture)
    {
        _ = fixture;
        StaTestHost.Run(EnsureLifetimeWindow);
    }

    static void EnsureLifetimeWindow()
    {
        if (lifetimeWindow != null)
            return;

        lifetimeWindow = new Window
        {
            Width = 1,
            Height = 1,
            Left = -20000,
            Top = -20000,
            ShowInTaskbar = false,
            ShowActivated = false,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            Content = new Grid()
        };
        lifetimeWindow.Show();
        PumpDispatcher();
    }

    [Fact]
    public void DerivedDialogWindowAndPopupFollowInterfaceScale()
    {
        StaTestHost.Run(
            () =>
            {
                double previousScale = UiScale.Instance.Scale;
                Window dialog = null;
                Window optedOut = null;
                Window overlay = null;
                Window splitterPreview = null;
                Window popupHost = null;
                Window menuHost = null;
                ContextMenu menu = null;
                Popup popup = null;

                try
                {
                    UiScale.Instance.Scale = 1.5;

                    dialog = ShowProbe(
                        new DialogWindowProbe(),
                        300,
                        200);
                    AssertScale(
                        dialog,
                        1.5,
                        450,
                        300);

                    UiScale.Instance.Scale = 1.25;
                    PumpDispatcher();
                    AssertScale(
                        dialog,
                        1.25,
                        375,
                        250);

                    dialog.Width = 500;
                    PumpDispatcher();
                    UiScale.Instance.Scale = 1.5;
                    PumpDispatcher();
                    Assert.Equal(600, dialog.Width, 1);

                    optedOut = ShowProbe(
                        new DialogWindowProbe
                        {
                            Style = new Style(typeof(Window))
                        },
                        300,
                        200);
                    Assert.True(
                        IsUnscaled(
                            ((FrameworkElement)optedOut.Content).LayoutTransform));
                    Assert.Equal(300, optedOut.Width, 1);

                    overlay = ShowProbe(
                        new OverlayWindow(),
                        300,
                        200);
                    Assert.True(
                        IsUnscaled(
                            ((FrameworkElement)overlay.Content).LayoutTransform));
                    Assert.Equal(300, overlay.Width, 1);

                    splitterPreview = new Window
                    {
                        WindowStyle = WindowStyle.None,
                        AllowsTransparency = true,
                        Background = Brushes.Transparent,
                        ShowInTaskbar = false,
                        ResizeMode = ResizeMode.NoResize,
                        ShowActivated = false,
                        Width = 8,
                        Height = 100,
                        Content = new Canvas(),
                        WindowStartupLocation = WindowStartupLocation.Manual,
                        Left = -20000,
                        Top = -20000
                    };
                    splitterPreview.Show();
                    PumpDispatcher();
                    Assert.Equal(8, splitterPreview.Width, 1);
                    Assert.True(
                        IsUnscaled(
                            ((FrameworkElement)splitterPreview.Content).LayoutTransform));

                    popupHost = ShowProbe(
                        new DialogWindowProbe(),
                        200,
                        200);
                    var popupChild = new Border
                    {
                        Width = 40,
                        Height = 20,
                        Background = Brushes.White
                    };
                    popup = new Popup
                    {
                        PlacementTarget = popupHost,
                        Placement = PlacementMode.Relative,
                        Child = popupChild
                    };
                    ((Grid)popupHost.Content).Children.Add(popup);
                    popup.IsOpen = true;
                    PumpDispatcher();

                    ScaleTransform popupTransform =
                        popupChild.LayoutTransform as ScaleTransform;
                    Assert.NotNull(popupTransform);
                    Assert.Equal(1.5, popupTransform.ScaleX, 2);
                    Assert.Equal(1.5, popupTransform.ScaleY, 2);

                    menuHost = ShowProbe(
                        new DialogWindowProbe(),
                        200,
                        200);
                    menu = new ContextMenu();
                    menu.Items.Add(new MenuItem { Header = "Probe" });
                    menuHost.ContextMenu = menu;
                    menu.IsOpen = true;
                    PumpDispatcher();
                    ScaleTransform menuTransform =
                        menu.LayoutTransform as ScaleTransform;
                    Assert.NotNull(menuTransform);
                    Assert.Equal(1.5, menuTransform.ScaleX, 2);
                }
                finally
                {
                    if (menu != null)
                        menu.IsOpen = false;
                    if (popup != null)
                        popup.IsOpen = false;
                    Close(menuHost);
                    Close(splitterPreview);
                    Close(popupHost);
                    Close(overlay);
                    Close(optedOut);
                    Close(dialog);
                    UiScale.Instance.Scale = previousScale;
                }
            });
    }

    static Window ShowProbe(
        Window window,
        double width,
        double height)
    {
        window.Width = width;
        window.Height = height;
        window.Content = new Grid();
        window.ShowActivated = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -20000;
        window.Top = -20000;
        window.Show();
        PumpDispatcher();
        return window;
    }

    static void AssertScale(
        Window window,
        double scale,
        double width,
        double height)
    {
        ScaleTransform transform =
            ((FrameworkElement)window.Content).LayoutTransform as ScaleTransform;
        Assert.NotNull(transform);
        Assert.Equal(scale, transform.ScaleX, 2);
        Assert.Equal(scale, transform.ScaleY, 2);
        Assert.Equal(width, window.Width, 1);
        Assert.Equal(height, window.Height, 1);
    }

    static void PumpDispatcher()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    static bool IsUnscaled(Transform transform)
    {
        return transform == null || transform == Transform.Identity;
    }

    static void Close(Window window)
    {
        if (window == null)
            return;

        window.Close();
    }

    [Fact]
    public void ScaledDialogWindowStaysInsideWorkingArea()
    {
        StaTestHost.Run(
            () =>
            {
                double previousScale = UiScale.Instance.Scale;
                Window dialog = null;

                try
                {
                    UiScale.Instance.Scale = 1.5;

                    Rect workArea = SystemParameters.WorkArea;
                    dialog = new DialogWindowProbe
                    {
                        Width = 300,
                        Height = 200,
                        Content = new Grid(),
                        ShowActivated = false,
                        WindowStartupLocation = WindowStartupLocation.Manual,
                        Left = workArea.Right - 300,
                        Top = workArea.Bottom - 200
                    };
                    dialog.Show();
                    PumpDispatcher();
                    PumpDispatcher();

                    Assert.Equal(450, dialog.Width, 0);
                    Assert.Equal(300, dialog.Height, 0);
                    AssertWindowInsideWorkArea(
                        dialog,
                        WpfUtil.GetWorkingAreaInDips(dialog));

                    UiScale.Instance.Scale = 1.75;
                    PumpDispatcher();
                    PumpDispatcher();

                    Assert.Equal(525, dialog.Width, 0);
                    Assert.Equal(350, dialog.Height, 0);
                    AssertWindowInsideWorkArea(
                        dialog,
                        WpfUtil.GetWorkingAreaInDips(dialog));
                }
                finally
                {
                    Close(dialog);
                    UiScale.Instance.Scale = previousScale;
                }
            });
    }

    static void AssertWindowInsideWorkArea(
        Window window,
        Rect workArea)
    {
        Assert.True(
            window.Left >= workArea.Left - 1,
            "left=" + window.Left + " workAreaLeft=" + workArea.Left);
        Assert.True(
            window.Top >= workArea.Top - 1,
            "top=" + window.Top + " workAreaTop=" + workArea.Top);
        Assert.True(
            window.Left + window.Width <= workArea.Right + 1,
            "right=" + (window.Left + window.Width) + " workAreaRight=" + workArea.Right);
        Assert.True(
            window.Top + window.Height <= workArea.Bottom + 1,
            "bottom=" + (window.Top + window.Height) + " workAreaBottom=" + workArea.Bottom);
    }

    sealed class DialogWindowProbe : Window
    {
    }

    sealed class OverlayWindow : Window
    {
    }
}
