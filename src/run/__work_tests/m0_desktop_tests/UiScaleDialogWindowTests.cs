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
    public UiScaleDialogWindowTests(
        DesktopBootstrapFixture fixture)
    {
        _ = fixture;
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

    sealed class DialogWindowProbe : Window
    {
    }

    sealed class OverlayWindow : Window
    {
    }
}
