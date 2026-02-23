using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TrashGo
{
    public partial class ScreenshotAreaSelector : Window
    {
        private System.Windows.Point _startPoint;
        private bool _isSelecting = false;

        public System.Drawing.Rectangle SelectedArea { get; private set; }

        public ScreenshotAreaSelector()
        {
            InitializeComponent();
            this.KeyDown += ScreenshotAreaSelector_KeyDown;
            this.MouseLeftButtonDown += ScreenshotAreaSelector_MouseLeftButtonDown;
            this.MouseMove += ScreenshotAreaSelector_MouseMove;
            this.MouseLeftButtonUp += ScreenshotAreaSelector_MouseLeftButtonUp;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // 使用屏幕尺寸设置窗口大小，而不是 WindowState="Maximized"
            // 避免 AllowsTransparency 与 WindowState 冲突
            this.Left = SystemParameters.VirtualScreenLeft;
            this.Top = SystemParameters.VirtualScreenTop;
            this.Width = SystemParameters.VirtualScreenWidth;
            this.Height = SystemParameters.VirtualScreenHeight;
        }

        private void ScreenshotAreaSelector_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                this.DialogResult = false;
                this.Close();
            }
        }

        private void ScreenshotAreaSelector_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _startPoint = e.GetPosition(SelectionCanvas);
            _isSelecting = true;

            SelectionRectangle.Width = 0;
            SelectionRectangle.Height = 0;
            Canvas.SetLeft(SelectionRectangle, _startPoint.X);
            Canvas.SetTop(SelectionRectangle, _startPoint.Y);
            SelectionRectangle.Visibility = Visibility.Visible;

            this.CaptureMouse();
        }

        private void ScreenshotAreaSelector_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isSelecting) return;

            var currentPoint = e.GetPosition(SelectionCanvas);

            double x = Math.Min(_startPoint.X, currentPoint.X);
            double y = Math.Min(_startPoint.Y, currentPoint.Y);
            double width = Math.Abs(currentPoint.X - _startPoint.X);
            double height = Math.Abs(currentPoint.Y - _startPoint.Y);

            Canvas.SetLeft(SelectionRectangle, x);
            Canvas.SetTop(SelectionRectangle, y);
            SelectionRectangle.Width = width;
            SelectionRectangle.Height = height;

            // 更新提示文字显示尺寸
            InstructionText.Text = $"尺寸: {(int)width} x {(int)height} - 松开鼠标完成截图，按ESC取消";
        }

        private void ScreenshotAreaSelector_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isSelecting) return;

            _isSelecting = false;
            this.ReleaseMouseCapture();

            var endPoint = e.GetPosition(SelectionCanvas);

            int x = (int)Math.Min(_startPoint.X, endPoint.X);
            int y = (int)Math.Min(_startPoint.Y, endPoint.Y);
            int width = (int)Math.Abs(endPoint.X - _startPoint.X);
            int height = (int)Math.Abs(endPoint.Y - _startPoint.Y);

            if (width > 10 && height > 10)
            {
                // 转换为屏幕坐标
                var screenPoint = this.PointToScreen(new System.Windows.Point(x, y));
                SelectedArea = new System.Drawing.Rectangle((int)screenPoint.X, (int)screenPoint.Y, width, height);
                this.DialogResult = true;
            }
            else
            {
                this.DialogResult = false;
            }

            this.Close();
        }
    }
}
