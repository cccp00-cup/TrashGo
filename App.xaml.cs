using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Globalization;
using System.Threading;

namespace TrashGo
{
    public partial class App : Application
    {
        private SplashScreen? _splashScreen;
        private MainWindow? _mainWindow;
        private static Mutex? _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            // 单实例检查 - 使用Mutex确保只有一个应用程序实例运行
            const string mutexName = "TrashGo_SingleInstance_Mutex";
            _mutex = new Mutex(true, mutexName, out bool createdNew);
            
            if (!createdNew)
            {
                // 如果Mutex已存在，说明已有实例在运行
                MessageBox.Show("TrashGo 已经在运行中！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                _mutex = null;
                Shutdown();
                return;
            }

            // 在初始化WPF之前设置环境变量，修复字体缓存问题
            Environment.SetEnvironmentVariable("DOTNET_SYSTEM_GLOBALIZATION_INVARIANT", "0");

            // 设置当前线程的文化信息
            Thread.CurrentThread.CurrentCulture = new CultureInfo("zh-CN");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("zh-CN");

            base.OnStartup(e);

            // 加载用户数据
            UserDataManager.Load();

            // 设置应用程序在最后一个窗口关闭时才退出
            this.ShutdownMode = ShutdownMode.OnMainWindowClose;
            
            // Log startup
            File.AppendAllText("app.log", $"[{DateTime.Now}] Application starting...{Environment.NewLine}");
            
            // Setup global exception handling
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var exception = args.ExceptionObject as Exception;
                File.AppendAllText("app.log", $"[{DateTime.Now}] Unhandled Exception: {exception?.Message}{Environment.NewLine}{exception?.StackTrace}{Environment.NewLine}");
                MessageBox.Show($"Fatal Error: {exception?.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            };
            
            DispatcherUnhandledException += (sender, args) =>
            {
                File.AppendAllText("app.log", $"[{DateTime.Now}] Dispatcher Exception: {args.Exception.Message}{Environment.NewLine}{args.Exception.StackTrace}{Environment.NewLine}");
                MessageBox.Show($"Error: {args.Exception.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };
            
            try
            {
                // 先显示启动画面
                _splashScreen = new SplashScreen();
                _splashScreen.Show();
                File.AppendAllText("app.log", $"[{DateTime.Now}] SplashScreen shown{Environment.NewLine}");
                
                // 强制渲染启动画面
                _splashScreen.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                
                // 使用DispatcherTimer在UI线程上延迟执行
                var timer = new DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(10);
                timer.Tick += (sender, args) =>
                {
                    timer.Stop();
                    
                    // 创建并显示主窗口
                    _mainWindow = new MainWindow();
                    this.MainWindow = _mainWindow;
                    
                    // 先显示主窗口
                    _mainWindow.Show();
                    _mainWindow.Activate();
                    File.AppendAllText("app.log", $"[{DateTime.Now}] MainWindow shown{Environment.NewLine}");
                    
                    // 再关闭启动画面
                    _splashScreen?.Close();
                    _splashScreen = null;
                    File.AppendAllText("app.log", $"[{DateTime.Now}] SplashScreen closed{Environment.NewLine}");
                };
                timer.Start();
            }
            catch (Exception ex)
            {
                File.AppendAllText("app.log", $"[{DateTime.Now}] Error: {ex.Message}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}");
                // 如果启动画面失败，直接显示主窗口
                _mainWindow = new MainWindow();
                this.MainWindow = _mainWindow;
                _mainWindow.Show();
            }
        }
    }
}
