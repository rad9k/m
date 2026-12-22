using m0.Foundation;
using m0.Graph;
using m0.Store;
using m0.Store.Json;
using m0.UIWpf;
using m0.UIWpf.Commands;
using m0.UIWpf.Dialog;
using m0.UIWpf.Visualisers;
using m0.UIWpf.Visualisers.Helper;
using m0.Util;
using m0.ZeroTypes;
using m0.ZeroTypes.UX;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Xceed.Wpf.AvalonDock.Controls;
using Xceed.Wpf.AvalonDock.Layout;

namespace m0
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class m0Main : Window, IUserInteraction
    {
        public bool HasBeenShown = false;

        public static m0Main Instance;

        public static TreeVisualiser mainTree;

        public static TreeVisualiser quickTree;

        private bool isQuickTreeAvailable;
        private bool startupTreeAnchorableVisibilityUpdateInProgress;
        private bool quickWasSelectedBeforeCollapse;

        private const double DefaultTreePaneWidth = 250;
        private const double MinimumTreePaneWidth = 180;
        private const double MaximumTreePaneWidth = 450;

        private double rememberedTreePaneWidth = DefaultTreePaneWidth;
        private bool rememberedTreePaneExpanded = true;
        private const double CollapsedTreePaneWidth = 1;
        private const double TreePaneAnimationDurationMilliseconds = 220;

        private DispatcherTimer treePaneAnimationTimer;
        private System.DateTime treePaneAnimationStartTime;
        private double treePaneAnimationStartWidth;
        private double treePaneAnimationTargetWidth;
        private bool treePaneAnimationExpanding;
        private bool treePaneAnimationInProgress;
        private bool useWindows10Frame;
        private bool useWindows11Frame;

        public PlatformTypeEnum GetPlatformType()
        {
            return PlatformTypeEnum.Desktop;
        }

        public m0Main()
        {
            Instance = this;

            InitializeComponent();
            ApplyWindowFrame();
            SourceInitialized += MainWindow_SourceInitialized;

            UiScaleCaption.Loaded += UiScaleCaption_Loaded;
            StateChanged += MainWindow_StateChanged;
            root.IsVisibleChanged += Root_IsVisibleChanged;
            this.Loaded += new RoutedEventHandler(m0Main_Loaded);            

            this_static = this;            
        }

        const int DwmWindowCornerPreference = 33;
        const int DwmCornerRound = 2;

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);

        void ApplyWindowFrame()
        {
            // A one-pixel glass edge keeps the DWM shadow when the caption is custom.
            // The gray outline stays on WindowOutline. DWMWA_BORDER_COLOR on that glass
            // edge makes Windows 11 drag this window as a black rectangle and then
            // leave every other window in the same drag mode.
            WindowChrome chrome = WindowChrome.GetWindowChrome(this);
            if (chrome != null)
                chrome.GlassFrameThickness = new Thickness(0, 0, 0, 1);

            WindowOutline.BorderThickness = new Thickness(1);

            if (Environment.OSVersion.Version.Build >= 22000)
            {
                useWindows11Frame = true;
                return;
            }

            useWindows10Frame = true;
        }

        void MainWindow_SourceInitialized(object sender, EventArgs e)
        {
            ApplyWindows11Corners();
        }

        void ApplyWindows11Corners()
        {
            if (!useWindows11Frame)
                return;

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
                return;

            int corner = DwmCornerRound;
            DwmSetWindowAttribute(hwnd, DwmWindowCornerPreference, ref corner, sizeof(int));
        }

        void UiScaleCaption_Loaded(object sender, RoutedEventArgs e)
        {
            MarkChromeHitTestVisible(UiScaleCaption);
        }

        void CaptionMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        void CaptionMaximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        void CaptionClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        void MainWindow_StateChanged(object sender, EventArgs e)
        {
            bool isMaximized = WindowState == WindowState.Maximized;
            MaximizeGlyph.Visibility = isMaximized ? Visibility.Collapsed : Visibility.Visible;
            RestoreGlyph.Visibility = isMaximized ? Visibility.Visible : Visibility.Collapsed;
            CaptionMaximizeButton.ToolTip = isMaximized ? "Przywróć" : "Maksymalizuj";

            if (useWindows10Frame || useWindows11Frame)
                WindowOutline.BorderThickness = new Thickness(isMaximized ? 0 : 1);

            if (useWindows11Frame && !isMaximized)
                ApplyWindows11Corners();
        }

        static void MarkChromeHitTestVisible(DependencyObject node)
        {
            IInputElement inputElement = node as IInputElement;
            if (inputElement != null)
                WindowChrome.SetIsHitTestVisibleInChrome(inputElement, true);

            int childCount = VisualTreeHelper.GetChildrenCount(node);
            for (int childIndex = 0; childIndex < childCount; childIndex++)
                MarkChromeHitTestVisible(VisualTreeHelper.GetChild(node, childIndex));
        }

        public void Init()
        {
            IVertex baseEdgeVertex = EdgeHelper.CreateTempEdgeVertex(null, null, MinusZero.Instance.Root);

            mainTree = new TreeVisualiser(baseEdgeVertex, null, false);

            mainTree.Background = (Brush)FindResource("0VeryLightGrayBrush");

            this.root.Content = mainTree;

            IVertex quickVertex = GraphUtil.GetQueryOutFirst(MinusZero.Instance.Root, null, "Quick");

            if (quickVertex == null)
            {
                TreePane.Children.Remove(quick);
                return;
            }

            IVertex quickBaseEdgeVertex = EdgeHelper.CreateTempEdgeVertex(null, null, quickVertex);

            quickTree = new TreeVisualiser(quickBaseEdgeVertex, null, false);
            quickTree.Background = (Brush)FindResource("0VeryLightGrayBrush");
            quick.Content = quickTree;
            isQuickTreeAvailable = true;
            root.IsSelected = true;
        }

        public static void UpdateStartupTrees()
        {
            if (mainTree != null)
                mainTree.BaseEdgeToUpdated();

            if (quickTree != null)
                quickTree.BaseEdgeToUpdated();
        }


        // !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

        // SYSTEM MENU BEG

        // !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

        #region Win32 API Stuff

        // Define the Win32 API methods we are going to use
        [DllImport("user32.dll")]
        private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

        [DllImport("user32.dll")]
        private static extern bool InsertMenu(IntPtr hMenu, Int32 wPosition, Int32 wFlags, Int32 wIDNewItem, string lpNewItem);

        [DllImport("user32.dll")]
        private static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr window, IntPtr parameters);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);

        const uint TrackPopupMenuReturnCommand = 0x0100;

        /// Define our Constants we will use
        public const Int32 WM_SYSCOMMAND = 0x112;
        public const Int32 MF_SEPARATOR = 0x800;
        public const Int32 MF_BYPOSITION = 0x400;
        public const Int32 MF_STRING = 0x0;

        #endregion

        // The constants we'll use to identify our custom system menu items
        public const Int32 _TransactionSysMenuID = 1000;
        public const Int32 _AboutSysMenuID = 1001;

        /// <summary>
        /// This is the Win32 Interop Handle for this Window
        /// </summary>
        public IntPtr Handle
        {
            get
            {
                return new WindowInteropHelper(this).Handle;
            }
        }

        void CaptionIcon_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            FrameworkElement icon = (FrameworkElement)sender;
            Point popupPoint = icon.PointToScreen(new Point(0, icon.ActualHeight));
            IntPtr windowHandle = Handle;

            SetForegroundWindow(windowHandle);
            IntPtr systemMenu = GetSystemMenu(windowHandle, false);
            int command = TrackPopupMenuEx(
                systemMenu,
                TrackPopupMenuReturnCommand,
                (int)Math.Round(popupPoint.X),
                (int)Math.Round(popupPoint.Y),
                windowHandle,
                IntPtr.Zero);

            if (command != 0)
                SendMessage(windowHandle, WM_SYSCOMMAND, new IntPtr(command), IntPtr.Zero);

            e.Handled = true;
        }

        private void m0Main_Loaded(object sender, RoutedEventArgs e)
        {
            /// Get the Handle for the Forms System Menu
            IntPtr systemMenuHandle = GetSystemMenu(this.Handle, false);            
            
            InsertMenu(systemMenuHandle, 0, MF_BYPOSITION, _TransactionSysMenuID, "Transactions");
            InsertMenu(systemMenuHandle, 1, MF_BYPOSITION, _AboutSysMenuID, "About");
            InsertMenu(systemMenuHandle, 2, MF_BYPOSITION | MF_SEPARATOR, 0, string.Empty); // <-- Add a menu seperator

            // Attach our WndProc handler to this Window
            HwndSource source = HwndSource.FromHwnd(this.Handle);
            source.AddHook(new HwndSourceHook(WndProc));

            RestoreTreePaneState();
            HasBeenShown = true;
            dockingManager.LayoutUpdated += DockingManager_LayoutUpdated;
            UiScale.WidenDockSplitters(dockingManager);
        }

        private void DockingManager_LayoutUpdated(object sender, EventArgs e)
        {
            // New document splits replace the grips. AvalonDock builds them gray.
            UiScale.WidenDockSplitters(dockingManager);
        }

        private void TreePaneToggle_Click(object sender, RoutedEventArgs e)
        {
            if (TreePaneToggle.IsChecked == true)
                ExpandTreePane();
            else
                CollapseTreePane();
        }

        private void CollapseTreePane()
        {
            RememberTreePaneWidth();
            StartTreePaneAnimation(false);
        }

        private void ExpandTreePane()
        {
            StartTreePaneAnimation(true);
        }

        private void SetStartupTreeAnchorablesVisible(bool isVisible)
        {
            startupTreeAnchorableVisibilityUpdateInProgress = true;

            if (isVisible)
            {
                if (isQuickTreeAvailable)
                    quick.Show();

                root.Show();

                if (isQuickTreeAvailable && quickWasSelectedBeforeCollapse)
                    quick.IsSelected = true;
            }
            else
            {
                if (isQuickTreeAvailable)
                    quickWasSelectedBeforeCollapse = quick.IsSelected;

                root.Hide();

                if (isQuickTreeAvailable)
                    quick.Hide();
            }

            startupTreeAnchorableVisibilityUpdateInProgress = false;
        }

        private void Root_IsVisibleChanged(object sender, EventArgs e)
        {
            if (treePaneAnimationInProgress || startupTreeAnchorableVisibilityUpdateInProgress)
                return;

            bool isExpanded = !root.IsHidden;

            if (!isExpanded)
                RememberTreePaneWidth();

            rememberedTreePaneExpanded = isExpanded;
            TreePaneToggle.IsChecked = isExpanded;
        }

        private void StartTreePaneAnimation(bool expand)
        {
            StopTreePaneAnimation();

            treePaneAnimationExpanding = expand;
            treePaneAnimationInProgress = true;
            treePaneAnimationStartTime = System.DateTime.UtcNow;
            treePaneAnimationStartWidth = GetCurrentTreePaneWidth();
            treePaneAnimationTargetWidth = expand
                ? ClampTreePaneWidth(rememberedTreePaneWidth)
                : CollapsedTreePaneWidth;

            if (expand)
            {
                SetStartupTreeAnchorablesVisible(true);

                if (treePaneAnimationStartWidth > treePaneAnimationTargetWidth)
                    treePaneAnimationStartWidth = CollapsedTreePaneWidth;
            }
            else if (treePaneAnimationStartWidth <= CollapsedTreePaneWidth)
            {
                FinishTreePaneAnimation();
                return;
            }

            treePaneAnimationTimer = new DispatcherTimer(
                System.TimeSpan.FromMilliseconds(16),
                DispatcherPriority.Render,
                TreePaneAnimationTimer_Tick,
                Dispatcher);
        }

        private void TreePaneAnimationTimer_Tick(object sender, EventArgs e)
        {
            double elapsed = (System.DateTime.UtcNow - treePaneAnimationStartTime).TotalMilliseconds;
            double progress = Math.Min(1, elapsed / TreePaneAnimationDurationMilliseconds);
            double easedProgress = progress * progress * (3 - (2 * progress));
            double width = treePaneAnimationStartWidth
                + ((treePaneAnimationTargetWidth - treePaneAnimationStartWidth) * easedProgress);

            SetTreePaneWidth(width);

            if (progress >= 1)
                FinishTreePaneAnimation();
        }

        private void FinishTreePaneAnimation()
        {
            StopTreePaneAnimation();
            SetTreePaneWidth(treePaneAnimationTargetWidth);

            if (treePaneAnimationExpanding)
            {
                rememberedTreePaneExpanded = true;
                TreePaneToggle.IsChecked = true;
            }
            else
            {
                // Keep the narrow handle outside AvalonDock, but remove the
                // anchorables after the width animation has visually completed.
                SetStartupTreeAnchorablesVisible(false);
                rememberedTreePaneExpanded = false;
                TreePaneToggle.IsChecked = false;
            }

            treePaneAnimationInProgress = false;
        }

        private void StopTreePaneAnimation()
        {
            if (treePaneAnimationTimer == null)
                return;

            treePaneAnimationTimer.Stop();
            treePaneAnimationTimer = null;
        }

        private double GetCurrentTreePaneWidth()
        {
            if (TreePane.DockWidth.IsAbsolute && TreePane.DockWidth.Value > 0)
                return TreePane.DockWidth.Value;

            return rememberedTreePaneWidth;
        }

        private void SetTreePaneWidth(double width)
        {
            TreePane.DockWidth = new GridLength(
                Math.Max(CollapsedTreePaneWidth, width),
                GridUnitType.Pixel);
        }

        private void RestoreTreePaneState()
        {
            if (rememberedTreePaneExpanded)
            {
                SetTreePaneWidth(ClampTreePaneWidth(rememberedTreePaneWidth));
                TreePaneToggle.IsChecked = true;
            }
            else
            {
                SetTreePaneWidth(CollapsedTreePaneWidth);
                TreePaneToggle.IsChecked = false;
                SetStartupTreeAnchorablesVisible(false);
            }
        }

        private void RememberTreePaneWidth()
        {
            if (!TreePane.DockWidth.IsAbsolute)
                return;

            double width = TreePane.DockWidth.Value;

            if (Double.IsNaN(width) || Double.IsInfinity(width) || width <= 0)
                return;

            rememberedTreePaneWidth = ClampTreePaneWidth(width);
        }

        private static double ClampTreePaneWidth(double width)
        {
            if (Double.IsNaN(width) || Double.IsInfinity(width))
                return DefaultTreePaneWidth;

            return Math.Max(MinimumTreePaneWidth, Math.Min(MaximumTreePaneWidth, width));
        }

        static m0Main this_static;

        private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // Check if a System Command has been executed
            if (msg == WM_SYSCOMMAND)
            {
                // Execute the appropriate code for the System Menu item that was clicked
                switch (wParam.ToInt32())
                {
                    case _TransactionSysMenuID:

                        m0.UIWpf.Forms.Transaction transaction = new UIWpf.Forms.Transaction(this_static);

                        handled = true;
                        break;
                    case _AboutSysMenuID:

                        m0.UIWpf.Forms.About about = new UIWpf.Forms.About(this_static);

                        handled = true;

                        break;
                }
            }

            return IntPtr.Zero;
        }

        // !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!

        // SYSTEM MENU END

        // !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
        

        public void ShowContent(object obj)
        {
            _ShowContent(obj);
        }

        int MaxTitleLength = 30;

        private const string EmptyWindowTitle = "[]";

        private string TrimTitle(string title)
        {
            string titleWithoutLineBreaks = title.Replace("\r", "").Replace("\n", "");

            return titleWithoutLineBreaks.Substring(0, Math.Min(titleWithoutLineBreaks.Length, MaxTitleLength));
        }

        private string TitleOrEmptyPlaceholder(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return EmptyWindowTitle;

            return TrimTitle(title);
        }

        protected LayoutAnchorable _ShowContent(object obj)
        {            
            LayoutAnchorable a = new LayoutAnchorable();

            a.CanClose = true;

            if (obj is IPlatformClass)
            {
                IPlatformClass pc=(IPlatformClass)obj;

                if (pc.Vertex == null)
                    return null;

                string title = null;

                if (pc is IUXVisualiser)
                {
                    if (pc.Vertex.Value != null &&
                        !GeneralUtil.CompareStrings(pc.Vertex.Value, ""))
                        title = pc.Vertex.Value.ToString();
                }
                else if (pc.Vertex.Get(false, @"BaseEdge:\To:")!=null&&pc.Vertex.Get(false, @"BaseEdge:\To:").Value != null&&(!GeneralUtil.CompareStrings(pc.Vertex.Get(false, @"BaseEdge:\To:").Value,"")))
                    title = pc.Vertex.Get(false, @"BaseEdge:\To:").Value.ToString();
                else if (pc.Vertex.Value != null)
                    title = pc.Vertex.Value.ToString();

                a.Title = TitleOrEmptyPlaceholder(title);

                PlatformClassSimpleWrapper pcsw = new PlatformClassSimpleWrapper();

                pcsw.SetContent(pc);

                a.Content = pcsw;

                a.IsVisibleChanged += pcsw.HideEventHandler;

                //a.Closing +=pcsw.ClosedEventHandler;
                a.Closed += pcsw.ClosedEventHandler;

                // not work - to focus
                //System.Windows.Input.Keyboard.Focus((IInputElement)pc);

                this.Pane.Children.Add(a);
                
                pcsw.IsIntialising = true;

                //try
                //{

                //if(a.ContentId != null) // need to find exception source
                    a.Hide(); // this works

                //}catch(Exception e)
                //{ } // sometimes it fails

                a.Show(); // for getting focus

                pcsw.IsIntialising = false;
            }else{
                a.Title = TitleOrEmptyPlaceholder(obj != null ? obj.ToString() : null); 
                a.Content = obj;

                this.Pane.Children.Add(a);

                a.Hide(); // this works
                a.Show(); // for getting focus
            }
            
            //a.AddToLayout(this.dockingManager, AnchorableShowStrategy.Most); 
            // maybe for later use

            return a;
        }

        public int DialogWindowDefaultWidth_Micro = 300;
        public int DialogWindowDefaultHeight_Micro = 210;

        public int DialogWindowDefaultWidth_Small=300;
        public int DialogWindowDefaultHeight_Small = 325;

        public int DialogWindowDefaultWidth_Medium = 300*2;
        public int DialogWindowDefaultHeight_Medium = (int)(325*1.5);

        public int DialogWindowDefaultWidth_Large = 750;
        public int DialogWindowDefaultHeight_Large = 550;

        public void ShowContentFloating(object obj, FloatingWindowSize size)
        {
            int width = 0, height = 0;

            switch (size)
            {
                case FloatingWindowSize.Micro:
                    width = DialogWindowDefaultWidth_Micro;
                    height = DialogWindowDefaultHeight_Micro;
                    break;

                case FloatingWindowSize.Small:
                    width = DialogWindowDefaultWidth_Small;
                    height = DialogWindowDefaultHeight_Small;
                    break;

                case FloatingWindowSize.Medium:
                    width = DialogWindowDefaultWidth_Medium;
                    height = DialogWindowDefaultHeight_Medium;
                    break;

                case FloatingWindowSize.Large:
                    width = DialogWindowDefaultWidth_Large;
                    height = DialogWindowDefaultHeight_Large;
                    break;
            }

            ShowContentFloating_withSize(obj, width, height);
        }

        public void ShowContentFloating_withSize(object obj, double DialogWindowWidth, double DialogWindowHeight){            
            LayoutAnchorable a=_ShowContent(obj);

            double scale = UiScale.Instance.Scale;
            double scaledDialogWidth = DialogWindowWidth * scale;
            double scaledDialogHeight = DialogWindowHeight * scale;
            Rect ownerBounds = GetOwnerBoundsForFloatingDialog();

            a.FloatingTop = ownerBounds.Top + (ownerBounds.Height / 2) - (Math.Min(ownerBounds.Height, scaledDialogHeight) / 2);
            a.FloatingLeft = ownerBounds.Left + (ownerBounds.Width / 2) - (Math.Min(ownerBounds.Width, scaledDialogWidth) / 2);

            a.FloatingWidth = DialogWindowWidth;
            a.FloatingHeight = DialogWindowHeight;

            Rect workArea = SystemParameters.WorkArea;
            MinusZero.Instance.Log(
                1,
                "DialogPlace.ShowContentFloating",
                "scale=" + scale
                + " state=" + WindowState
                + " left=" + Left
                + " top=" + Top
                + " width=" + Width
                + " height=" + Height
                + " actualWidth=" + ActualWidth
                + " actualHeight=" + ActualHeight
                + " ownerLeft=" + ownerBounds.Left
                + " ownerTop=" + ownerBounds.Top
                + " ownerWidth=" + ownerBounds.Width
                + " ownerHeight=" + ownerBounds.Height
                + " requestedWidth=" + DialogWindowWidth
                + " requestedHeight=" + DialogWindowHeight
                + " scaledWidth=" + scaledDialogWidth
                + " scaledHeight=" + scaledDialogHeight
                + " floatingLeft=" + a.FloatingLeft
                + " floatingTop=" + a.FloatingTop
                + " workArea=" + workArea.Left + "," + workArea.Top + "," + workArea.Width + "," + workArea.Height);

            a.Float();

            Dispatcher.BeginInvoke(
                DispatcherPriority.Loaded,
                new Action(() => LogFloatingDialogPlacement(a)));
        }

        Rect GetOwnerBoundsForFloatingDialog()
        {
            if (WindowState == WindowState.Maximized)
                return WpfUtil.GetWindowBoundsInDips(this);

            return new Rect(Left, Top, ActualWidth, ActualHeight);
        }

        static void LogFloatingDialogPlacement(LayoutAnchorable anchorable)
        {
            if (anchorable == null)
                return;

            LayoutAnchorableFloatingWindowControl floatingWindow = null;
            foreach (Window window in Application.Current.Windows)
            {
                LayoutAnchorableFloatingWindowControl candidate = window as LayoutAnchorableFloatingWindowControl;
                if (candidate == null)
                    continue;

                LayoutAnchorableFloatingWindow model = candidate.Model as LayoutAnchorableFloatingWindow;
                if (model == null)
                    continue;

                foreach (LayoutAnchorable child in model.Descendents().OfType<LayoutAnchorable>())
                {
                    if (ReferenceEquals(child, anchorable))
                    {
                        floatingWindow = candidate;
                        break;
                    }
                }

                if (floatingWindow != null)
                    break;
            }

            if (floatingWindow == null)
            {
                MinusZero.Instance.Log(1, "DialogPlace.FloatingWindow", "window=null");
                return;
            }

            Rect workArea = SystemParameters.WorkArea;
            MinusZero.Instance.Log(
                1,
                "DialogPlace.FloatingWindow",
                "left=" + floatingWindow.Left
                + " top=" + floatingWindow.Top
                + " width=" + floatingWindow.Width
                + " height=" + floatingWindow.Height
                + " actualWidth=" + floatingWindow.ActualWidth
                + " actualHeight=" + floatingWindow.ActualHeight
                + " workArea=" + workArea.Left + "," + workArea.Top + "," + workArea.Width + "," + workArea.Height);
        }

        public void CloseWindowByContent(object obj)
        {
            LayoutContent layoutContent = dockingManager.Layout.ActiveContent;

            layoutContent.Close();
        }

        public void InteractionOutput(string info)
        {
            m0.UIWpf.Dialog.InfoWindow i = new UIWpf.Dialog.InfoWindow();

            i.Text = info;

            i.ShowDialog();
        }

        public void InteractionOutputException(IVertex exception)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => InteractionOutputException(exception));
                return;
            }

            m0.UIWpf.Dialog.ExceptionInfoWindow i = new UIWpf.Dialog.ExceptionInfoWindow();

            if (IsLoaded)
                i.Owner = this;

            if (exception.Get(false, "Type:") != null)
                i.Type = exception.Get(false, "Type:").Value.ToString();

            if (exception.Get(false, "Where:")!=null)
                i.Where = exception.Get(false, "Where:").Value.ToString();

            if (exception.Get(false, "What:") != null)
                i.What = exception.Get(false, "What:").Value.ToString();            

            i.ShowDialog();
        }

        public Point? PositionForUserInteraction = null;

        public IVertex InteractionSelect(IVertex info, IList<IEdge> options, bool firstSelected)
        {
            SelectWindow d = new SelectWindow(info, options, firstSelected, PositionForUserInteraction);

            PositionForUserInteraction = null;

            return d.SelectedOption;
        }

        public IVertex InteractionSelectButton(IVertex info, IList<IEdge> options)
        {
            SelectWindowButton d = new SelectWindowButton(info, options, PositionForUserInteraction);

            PositionForUserInteraction = null;

            return d.SelectedOption;
        }

        public void EditEdge(IVertex baseVertex)
        {
            ShowContentFloating_withSize( new Edit(baseVertex), 500, 550);
        }

        public void OpenDefaultVisualiser(IVertex baseVertex, bool isFloating)
        {
            BaseCommands.OpenDefaultVisualiser(baseVertex, isFloating);
        }

        public void OpenVisualiser(IVertex baseVertex, IVertex inputVertex, bool isFloating)
        {
            BaseCommands.OpenVisualiser(baseVertex, inputVertex, isFloating);
        }

        public void OpenCodeVisualiser(IVertex baseVertex, bool isFloating)
        {
            IVertex codeVis = MinusZero.Instance.root.Get(false, @"System\Meta\Visualiser\Code");

            BaseCommands.OpenVisualiser(baseVertex, codeVis, true);
        }

        public void OpenFormVisualiser(IVertex baseVertex, bool isFloating)
        {
            BaseCommands.OpenFormVisualiser(baseVertex, isFloating);
        }

        public string InteractionInput(String question)
        {
            string answer = new StringQuestionWindow(question, PositionForUserInteraction).Answer;

            PositionForUserInteraction = null;

            return answer;
        }

        public void UserInteractionInitialize()
        {
            UIWpf.WpfUtil.InitializeUIWpf();
        }

        public void UserInteractionFinalize()
        {
            VisualisersList.RemoveAllVisualisers();
        }

        public bool TypedEdge_Get_Test(Type[] interfacesInToCreateType)
        {
            if (interfacesInToCreateType.Contains(typeof(IVisualiser)) && !interfacesInToCreateType.Contains(typeof(IUXVisualiser)))
                return true;
            else
                return false;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            RememberTreePaneWidth();
            m0.MinusZero.Instance.Dispose();
        }
    }
}
