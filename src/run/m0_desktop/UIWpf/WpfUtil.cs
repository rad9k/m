using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using m0.Foundation;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Media3D;
using m0.UIWpf.Commands;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Controls;
using m0.Graph;
using m0.UIWpf.Visualisers;
using System.Windows.Shapes;
using System.Globalization;
using m0.UIWpf.Visualisers.Helper;
using m0.ZeroTypes;
using System.Windows.Threading;
using m0.ZeroTypes.UX;
using System.Windows.Forms;
using System.Windows.Interop;

namespace m0.UIWpf
{
    public class WpfUtil
    {
        public static FontWeight MetaWeight = FontWeights.Normal; // FontWeight.FromOpenTypeWeight(550);
        public static FontWeight BoldWeight = FontWeight.FromOpenTypeWeight(550);
        public static FontWeight ValueWeight = FontWeight.FromOpenTypeWeight(550); // FontWeights.Normal;

        public static double IconSize = 15;        

        public static void InitializeUIWpf()
        {
            Dnd.MinimumHorizontalDragDistance = SystemParameters.MinimumHorizontalDragDistance * 6;
            Dnd.MinimumVerticalDragDistance = SystemParameters.MinimumVerticalDragDistance * 6;
        }

        public static void DecorateWithCustomCursor(FrameworkElement e, System.Windows.Input.Cursor cursor)
        {
            e.Tag = cursor;

            e.MouseEnter += DecorateWithCustomCursor_MouseEnter;
            e.MouseLeave += DecorateWithCustomCursor_MouseLeave;
        }

        private static void DecorateWithCustomCursor_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            WpfUtil.SetCursor(System.Windows.Input.Cursors.Arrow);
        }

        private static void DecorateWithCustomCursor_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            FrameworkElement fe = (FrameworkElement)sender;

            if (fe.Tag is System.Windows.Input.Cursor)
                WpfUtil.SetCursor((System.Windows.Input.Cursor)fe.Tag);
        }

        public static Line CreateLine(double thickness, Brush stroke)
        {
            Line l = new Line();

            l.StrokeThickness = thickness;

            l.Stroke = stroke;

            return l;
        }

        public static FrameworkElement GetElementAtFromList_StartFromEnd(List<FrameworkElement> list, Point point)
        {
            for(int x=list.Count - 1; x >= 0; x--)
            {
                FrameworkElement e = list[x];

                if (Canvas.GetLeft(e) <= point.X &&
                    point.X <= (Canvas.GetLeft(e) + e.Width) &&
                    Canvas.GetTop(e) <= point.Y &&
                    point.Y <= (Canvas.GetTop(e) + e.Height))
                    return e;
            }                         

            return null;
        }

        public static FrameworkElement GetElementAtFromList(List<FrameworkElement> list, Point point)
        {
            foreach (FrameworkElement e in list)
                if (Canvas.GetLeft(e) <= point.X &&
                    point.X <= (Canvas.GetLeft(e) + e.Width) &&
                    Canvas.GetTop(e) <= point.Y &&
                    point.Y <= (Canvas.GetTop(e) + e.Height))
                    return e;

            return null;
        }

        public static List<FrameworkElement> GetElementsAtFromListByArea(List<FrameworkElement> list, double AreaLeft, double AreaTop, double AreaRight, double AreaDown)
        {
            List<FrameworkElement> match = new List<FrameworkElement>();

            foreach (FrameworkElement e in list)
            {
                if (e is ICentered && ((ICentered)e).IsCentered)
                {
                    ICentered i = (ICentered)e;

                    if (i.HorizontalCenter >= AreaLeft &&
                        AreaRight >= i.HorizontalCenter &&
                        i.VerticalCenter >= AreaTop &&
                        AreaDown >= i.VerticalCenter)
                            match.Add((FrameworkElement)i);
                }
                else
                {
                    if (Canvas.GetLeft(e) >= AreaLeft &&
                        AreaRight >= (Canvas.GetLeft(e) + e.Width) &&
                        Canvas.GetTop(e) >= AreaTop &&
                        AreaDown >= (Canvas.GetTop(e) + e.Height))
                        match.Add(e);
                }
            }

            return match;
        }

        public static List<FrameworkElement> GetElementsAtFromListByArea_OnlyHorizontal(List<FrameworkElement> list, double AreaLeft, double AreaTop, double AreaRight, double AreaDown)
        {
            List<FrameworkElement> match = new List<FrameworkElement>();

            foreach (FrameworkElement e in list)
            {
                if (e is ICentered && ((ICentered)e).IsCentered)
                {
                    ICentered i = (ICentered)e;

                    if (i.HorizontalCenter >= AreaLeft &&
                        AreaRight >= i.HorizontalCenter)
                        match.Add((FrameworkElement)i);
                }
                else
                {
                    if (Canvas.GetLeft(e) >= AreaLeft &&
                        AreaRight >= (Canvas.GetLeft(e) + e.Width))
                        match.Add(e);
                }
            }

            return match;
        }

        public static void SetCursorFromResource(string resourceName)
        {
            System.Windows.Resources.StreamResourceInfo info = System.Windows.Application.GetResourceStream(new Uri(resourceName, UriKind.Relative));


            Mouse.OverrideCursor = new System.Windows.Input.Cursor(info.Stream);
        }

        public static void SetCursor(System.Windows.Input.Cursor cursor)
        {
            Mouse.OverrideCursor = cursor;
        }

        public static System.Windows.Size MeasureTextBlock(TextBlock tb)
        {
            var formattedText = new FormattedText(
                tb.Text,
                CultureInfo.CurrentCulture,
                System.Windows.FlowDirection.LeftToRight,
                new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch),
                tb.FontSize,
                Brushes.Black,
                new NumberSubstitution(), TextFormattingMode.Display);

            return new System.Windows.Size(formattedText.Width, formattedText.Height);
        }

        public static System.Windows.Media.Color GetNegativeColor(System.Windows.Media.Color inColor)
        {
            System.Windows.Media.Color c = new System.Windows.Media.Color();

            c.A = inColor.A;

            c.R = (byte) (255 - inColor.R);
            c.G = (byte)(255 - inColor.G);
            c.B = (byte)(255 - inColor.B);

            return c;
        }

        public static System.Windows.Media.Color GetNegativeColorWhiteOrBlack(System.Windows.Media.Color inColor)
        {
            int sum = inColor.R + inColor.G + inColor.B;

            if (sum > (256 * 3.0) / 2.0)
                return Colors.Black;

            return Colors.White;            
        }

        public static void SetPosition(FrameworkElement e, double x, double y)
        {
            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);            
        }

        public static void SetPosition(FrameworkElement e, double x, double y, double width, double height)
        {
            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);

            e.Width = width;
            e.Height = height;
        }

        public static void SetPositionAbsolute(FrameworkElement e, double x1, double y1, double x2, double y2)
        {
            Canvas.SetLeft(e, x1);
            Canvas.SetTop(e, y1);

            e.Width = x2 - x1;
            e.Height = y2 - y1;
        }

        public static void SetLinePosition(Line e, double x1, double y1, double x2, double y2)
        {
            e.X1 = x1;
            e.Y1 = y1;

            e.X2 = x2;
            e.Y2 = y2;
        }

        public static Line DrawLine(System.Windows.Controls.Panel c, double x1, double y1, double x2, double y2, double thickness, Brush brush)
        {
            Line lr = new Line();

            WpfUtil.SetLinePosition(lr, x1, y1, x2, y2);

            lr.StrokeThickness = thickness;

            lr.Stroke = brush;

            c.Children.Add(lr);

            return lr;
        }

        public static Line DrawLine(System.Windows.Controls.Panel canvas, double X1, double Y1, double X2, double Y2, Brush brush)
        {
            Line l = new Line();

            l.StrokeThickness = 1;

            l.Stroke = brush;

            WpfUtil.SetLinePosition(l, X1, Y1, X2, Y2);

            canvas.Children.Add(l);

            return l;
        }

        public static void Print(Canvas canvas, string text, double x, double y, string fontName, double size, Brush brush)
        {
            System.Windows.Controls.Label l = new System.Windows.Controls.Label();

            l.Foreground = brush;

            l.Margin = new Thickness(0);

            l.Padding = new Thickness(0);

            l.VerticalAlignment = VerticalAlignment.Top;

            canvas.Children.Add(l);

            l.Content = text;

            SetPosition(l, x, y);

            l.FontSize = size;

            if (fontName != null)
                l.FontFamily = new FontFamily(fontName);
        }

        public static object FindResource(string name)
        {
            return m0Main.Instance.FindResource(name);
        }

        public static DependencyObject GetParentFormVisualiser(DependencyObject e)
        {
            if (e == null)
                return null;

            if (e is FormVisualiser)
                return e;

            return GetParentFormVisualiser(VisualTreeHelper.GetParent(e));
        }

        public static Brush GetBrushFromColorVertex(IVertex colorVertex)
        {
            return new SolidColorBrush(ColorHelper_desktop.GetColorFromColorVertex(colorVertex));
        }

        public static double GetHorizontalSizeOfCharacterString(int Characters)
        {
            return (Characters * 11) + 10;
        }

        public static bool IsMouseOverScrollbar(object sender, Point mousePosition)
        {
            if (sender is Visual)
            {
                HitTestResult hit = VisualTreeHelper.HitTest(sender as Visual, mousePosition);

                if (hit == null) return false;

                DependencyObject dObj = hit.VisualHit;
                while (dObj != null)
                {
                    if (dObj is System.Windows.Controls.Primitives.ScrollBar) return true;

                    if ((dObj is Visual) || (dObj is Visual3D)) dObj = VisualTreeHelper.GetParent(dObj);
                    else dObj = LogicalTreeHelper.GetParent(dObj);
                }
            }

            return false;
        }

        public static bool HasParentsGotContextMenu(FrameworkElement e)
        {
            if (e.ContextMenu != null)
                return true;

            DependencyObject Parent = VisualTreeHelper.GetParent(e);

            if (Parent == null)
                return false;
            else
                if (Parent is FrameworkElement)
                    return (HasParentsGotContextMenu((FrameworkElement)Parent));
                else
                    return false;
        }

        public static IVisualiser GetParentVisualiser(FrameworkElement e)
        {
            object Parent = VisualTreeHelper.GetParent(e);

            if (Parent == null)
                Parent = e.Parent;

            if (Parent == null)
                return null;

            if (Parent is IVisualiser)
                return (IVisualiser)Parent;

            if (Parent is FrameworkElement)
                return GetParentVisualiser((FrameworkElement)Parent);
           
            return null;
        } 

        public static T FindVisualChild<T>(DependencyObject current) where T : DependencyObject
        {
            if (current == null) return null;
            int childrenCount = VisualTreeHelper.GetChildrenCount(current);
            for (int i = 0; i < childrenCount; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(current, i);
                if (child is T) return (T)child;
                T result = FindVisualChild<T>(child);
                if (result != null) return result;
            }
            return null;
        }
                
        public static Point GetMousePosition()
        {
            Point p = new Point();

            p.X = Mouse.GetPosition(m0Main.Instance).X + m0Main.Instance.Left;
            p.Y = Mouse.GetPosition(m0Main.Instance).Y + m0Main.Instance.Top;

            return p;
        }

        public static Point GetMousePositionPhysicalPixels()
        {
            if (m0Main.Instance == null)
                return new Point();

            Point positionRelativeToMainWindow = Mouse.GetPosition(m0Main.Instance);
            return m0Main.Instance.PointToScreen(positionRelativeToMainWindow);
        }

        public static Point GetMousePositionDndPhysicalPixels(
            System.Windows.DragEventArgs e)
        {
            Point positionRelativeToMainWindow = e.GetPosition(m0Main.Instance);
            Point positionInPhysicalPixels =
                m0Main.Instance.PointToScreen(positionRelativeToMainWindow);

            return positionInPhysicalPixels;
        }

        public static System.Windows.Size GetWpfScreenSizeFromPoint(Point wpfPoint)
        {
            Rect workArea = GetWorkingAreaInDips(wpfPoint, m0Main.Instance);
            return new System.Windows.Size(workArea.Width, workArea.Height);
        }

        public static Rect GetWorkingAreaInDips(Window window)
        {
            if (window == null)
                return SystemParameters.WorkArea;

            IntPtr windowHandle = new WindowInteropHelper(window).Handle;
            Screen screen = windowHandle != IntPtr.Zero
                ? Screen.FromHandle(windowHandle)
                : Screen.PrimaryScreen;
            return ConvertWorkingAreaToDips(screen.WorkingArea, window);
        }

        public static Rect GetWindowBoundsInDips(Window window)
        {
            if (window == null)
                return Rect.Empty;

            IntPtr windowHandle = new WindowInteropHelper(window).Handle;
            if (windowHandle == IntPtr.Zero
                || !GetWindowRect(windowHandle, out NativeWindowRectangle rectangle))
            {
                return new Rect(
                    window.Left,
                    window.Top,
                    window.ActualWidth,
                    window.ActualHeight);
            }

            PresentationSource source = PresentationSource.FromVisual(window);
            if (source == null || source.CompositionTarget == null)
            {
                return new Rect(
                    window.Left,
                    window.Top,
                    window.ActualWidth,
                    window.ActualHeight);
            }

            Point topLeft = source.CompositionTarget.TransformFromDevice.Transform(
                new Point(rectangle.Left, rectangle.Top));
            Point bottomRight = source.CompositionTarget.TransformFromDevice.Transform(
                new Point(rectangle.Right, rectangle.Bottom));
            return new Rect(topLeft, bottomRight);
        }

        public static void ClampWindowToWorkingArea(Window window)
        {
            if (window == null || window.WindowState != WindowState.Normal)
                return;

            if (double.IsNaN(window.Left) || double.IsNaN(window.Top))
            {
                ScheduleWorkingAreaClamp(window);
                return;
            }

            double windowWidth = GetPlacementWidth(window);
            double windowHeight = GetPlacementHeight(window);
            if (windowWidth <= 0 || windowHeight <= 0)
            {
                ScheduleWorkingAreaClamp(window);
                return;
            }

            Rect virtualScreen = new Rect(
                SystemParameters.VirtualScreenLeft,
                SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth,
                SystemParameters.VirtualScreenHeight);
            Rect windowRectangle = new Rect(
                window.Left,
                window.Top,
                windowWidth,
                windowHeight);
            // Test probes sit far outside the desktop. Leave those windows alone.
            if (!windowRectangle.IntersectsWith(virtualScreen))
                return;

            Rect workArea = GetWorkingAreaInDips(window);
            double clampedLeft = ClampOriginToRange(
                window.Left,
                windowWidth,
                workArea.Left,
                workArea.Right);
            double clampedTop = ClampOriginToRange(
                window.Top,
                windowHeight,
                workArea.Top,
                workArea.Bottom);

            if (Math.Abs(clampedLeft - window.Left) > 0.1)
                window.Left = clampedLeft;
            if (Math.Abs(clampedTop - window.Top) > 0.1)
                window.Top = clampedTop;
        }

        public static void SetWindowPosition(Window window, Point position)
        {
            Rect workArea = GetWorkingAreaInDips(position, window);
            double windowWidth = GetPlacementWidth(window);
            double windowHeight = GetPlacementHeight(window);

            Point position_tobe = new Point(
                ClampOriginToRange(position.X, windowWidth, workArea.Left, workArea.Right),
                ClampOriginToRange(position.Y, windowHeight, workArea.Top, workArea.Bottom));

            m0.MinusZero.Instance.Log(
                1,
                "DialogPlace.SetWindowPosition",
                "input=" + position.X + "," + position.Y
                + " actualWidth=" + window.ActualWidth
                + " actualHeight=" + window.ActualHeight
                + " placementWidth=" + windowWidth
                + " placementHeight=" + windowHeight
                + " workArea=" + workArea.Left + "," + workArea.Top + "," + workArea.Right + "," + workArea.Bottom
                + " result=" + position_tobe.X + "," + position_tobe.Y);

            window.Left = position_tobe.X;
            window.Top = position_tobe.Y;
        }

        static Rect GetWorkingAreaInDips(Point wpfPoint, Visual dpiSource)
        {
            PresentationSource source = dpiSource != null
                ? PresentationSource.FromVisual(dpiSource)
                : null;
            if (source == null && m0Main.Instance != null)
                source = PresentationSource.FromVisual(m0Main.Instance);
            if (source == null || source.CompositionTarget == null)
                return SystemParameters.WorkArea;

            int physicalX = (int)(wpfPoint.X * source.CompositionTarget.TransformToDevice.M11);
            int physicalY = (int)(wpfPoint.Y * source.CompositionTarget.TransformToDevice.M22);
            Screen screen = Screen.FromPoint(new System.Drawing.Point(physicalX, physicalY));
            return ConvertWorkingAreaToDips(screen.WorkingArea, dpiSource);
        }

        static Rect ConvertWorkingAreaToDips(
            System.Drawing.Rectangle workingArea,
            Visual dpiSource)
        {
            PresentationSource source = dpiSource != null
                ? PresentationSource.FromVisual(dpiSource)
                : null;
            if (source == null && m0Main.Instance != null)
                source = PresentationSource.FromVisual(m0Main.Instance);
            if (source == null || source.CompositionTarget == null)
                return SystemParameters.WorkArea;

            Point topLeft = source.CompositionTarget.TransformFromDevice.Transform(
                new Point(workingArea.Left, workingArea.Top));
            Point bottomRight = source.CompositionTarget.TransformFromDevice.Transform(
                new Point(workingArea.Right, workingArea.Bottom));
            return new Rect(topLeft, bottomRight);
        }

        static double GetPlacementWidth(Window window)
        {
            double width = !double.IsNaN(window.Width) && window.Width > 0
                ? window.Width
                : window.ActualWidth;
            if (width <= 0)
                return 0;

            // TrackWindowSize writes the already scaled Width. Before that,
            // placement still has to reserve the size the window will occupy.
            if (!UiScale.GetTrackWindowSize(window))
                width *= UiScale.Instance.Scale;
            return width;
        }

        static double GetPlacementHeight(Window window)
        {
            double height = !double.IsNaN(window.Height) && window.Height > 0
                ? window.Height
                : window.ActualHeight;
            if (height <= 0)
                return 0;

            if (!UiScale.GetTrackWindowSize(window))
                height *= UiScale.Instance.Scale;
            return height;
        }

        static double ClampOriginToRange(
            double origin,
            double size,
            double rangeStart,
            double rangeEnd)
        {
            double rangeSize = rangeEnd - rangeStart;
            if (size >= rangeSize)
                return rangeStart;
            if (origin < rangeStart)
                return rangeStart;
            if (origin + size > rangeEnd)
                return rangeEnd - size;
            return origin;
        }

        static void ScheduleWorkingAreaClamp(Window window)
        {
            if (window.IsLoaded)
                return;

            window.Dispatcher.BeginInvoke(
                DispatcherPriority.Loaded,
                new Action(() => ClampWindowToWorkingArea(window)));
        }

        [StructLayout(LayoutKind.Sequential)]
        struct NativeWindowRectangle
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        const uint SetWindowPositionNoSize = 0x0001;
        const uint SetWindowPositionNoZOrder = 0x0004;
        const uint SetWindowPositionNoActivate = 0x0010;

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool GetWindowRect(
            IntPtr windowHandle,
            out NativeWindowRectangle rectangle);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(
            IntPtr windowHandle,
            IntPtr insertAfterWindowHandle,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        public static void SetWindowPositionNearPhysicalPoint(
            Window window,
            Point positionInPhysicalPixels)
        {
            IntPtr windowHandle = new WindowInteropHelper(window).Handle;
            if (windowHandle == IntPtr.Zero)
                return;

            if (!GetWindowRect(windowHandle, out NativeWindowRectangle windowRectangle))
                return;

            m0.MinusZero.Instance.Log(
                1,
                "DialogPlace.SetWindowPositionNearPhysicalPoint.Before",
                "input=" + positionInPhysicalPixels.X + "," + positionInPhysicalPixels.Y
                + " actualWidth=" + window.ActualWidth
                + " actualHeight=" + window.ActualHeight
                + " windowRect=" + windowRectangle.Left + "," + windowRectangle.Top + "," + windowRectangle.Right + "," + windowRectangle.Bottom);

            System.Drawing.Point anchorPoint =
                new System.Drawing.Point(
                    (int)Math.Round(positionInPhysicalPixels.X),
                    (int)Math.Round(positionInPhysicalPixels.Y));
            Screen screen = Screen.FromPoint(anchorPoint);
            System.Drawing.Rectangle workingArea = screen.WorkingArea;

            int windowWidth = windowRectangle.Right - windowRectangle.Left;
            int windowHeight = windowRectangle.Bottom - windowRectangle.Top;
            const int distanceFromDropPoint = 12;

            int targetX = anchorPoint.X + distanceFromDropPoint;
            if (targetX + windowWidth > workingArea.Right)
                targetX = anchorPoint.X - windowWidth - distanceFromDropPoint;

            int targetY = anchorPoint.Y + distanceFromDropPoint;
            if (targetY + windowHeight > workingArea.Bottom)
                targetY = anchorPoint.Y - windowHeight - distanceFromDropPoint;

            int maximumX = workingArea.Right - windowWidth;
            int maximumY = workingArea.Bottom - windowHeight;

            targetX = windowWidth <= workingArea.Width
                ? Math.Max(workingArea.Left, Math.Min(targetX, maximumX))
                : workingArea.Left;
            targetY = windowHeight <= workingArea.Height
                ? Math.Max(workingArea.Top, Math.Min(targetY, maximumY))
                : workingArea.Top;

            uint flags =
                SetWindowPositionNoSize |
                SetWindowPositionNoZOrder |
                SetWindowPositionNoActivate;
            if (!SetWindowPos(
                windowHandle,
                IntPtr.Zero,
                targetX,
                targetY,
                0,
                0,
                flags))
                return;

            if (!GetWindowRect(
                windowHandle,
                out NativeWindowRectangle positionedWindowRectangle))
                return;

            int positionedWindowWidth =
                positionedWindowRectangle.Right -
                positionedWindowRectangle.Left;
            int positionedWindowHeight =
                positionedWindowRectangle.Bottom -
                positionedWindowRectangle.Top;

            int correctedX = positionedWindowWidth <= workingArea.Width
                ? Math.Max(
                    workingArea.Left,
                    Math.Min(
                        positionedWindowRectangle.Left,
                        workingArea.Right - positionedWindowWidth))
                : workingArea.Left;
            int correctedY = positionedWindowHeight <= workingArea.Height
                ? Math.Max(
                    workingArea.Top,
                    Math.Min(
                        positionedWindowRectangle.Top,
                        workingArea.Bottom - positionedWindowHeight))
                : workingArea.Top;

            if (correctedX != positionedWindowRectangle.Left ||
                correctedY != positionedWindowRectangle.Top)
            {
                SetWindowPos(
                    windowHandle,
                    IntPtr.Zero,
                    correctedX,
                    correctedY,
                    0,
                    0,
                    flags);
            }

            // Width changes afterwards reposition from Left/Top.
            // Those stay unset when only the HWND is moved, and Windows
            // then puts the window at the default spot on the side of the screen.
            RememberWindowOriginInDips(window);

            if (GetWindowRect(windowHandle, out NativeWindowRectangle loggedWindowRectangle))
            {
                m0.MinusZero.Instance.Log(
                    1,
                    "DialogPlace.SetWindowPositionNearPhysicalPoint.After",
                    "workingArea=" + workingArea.Left + "," + workingArea.Top + "," + workingArea.Right + "," + workingArea.Bottom
                    + " windowRect=" + loggedWindowRectangle.Left + "," + loggedWindowRectangle.Top + "," + loggedWindowRectangle.Right + "," + loggedWindowRectangle.Bottom
                    + " left=" + window.Left
                    + " top=" + window.Top);
            }
        }

        static void RememberWindowOriginInDips(Window window)
        {
            IntPtr windowHandle = new WindowInteropHelper(window).Handle;
            if (windowHandle == IntPtr.Zero)
                return;
            if (!GetWindowRect(windowHandle, out NativeWindowRectangle rectangle))
                return;

            PresentationSource source = PresentationSource.FromVisual(window);
            if (source == null || source.CompositionTarget == null)
                return;

            Point origin = source.CompositionTarget.TransformFromDevice.Transform(
                new Point(rectangle.Left, rectangle.Top));
            window.Left = origin.X;
            window.Top = origin.Y;
        }
    }
}
