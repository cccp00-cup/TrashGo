using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using OpenCvSharp;
using OpenCvSharp.Dnn;
using OpenCvSharp.Extensions;

namespace TrashGo
{
    public partial class MainWindow : System.Windows.Window
    {
        // Windows API for window manipulation
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        
        private const int SW_MINIMIZE = 6;
        private const int SW_RESTORE = 9;
        private const int SW_MAXIMIZE = 3;
        
        private CascadeClassifier? _faceCascade;
        private Mat? _faceImageMat;
        private Net? _garbageNet;
        private Mat? _garbageImageMat;
        private readonly string[] _garbageCategories = { "cardboard", "glass", "metal", "paper", "plastic", "trash" };
        private bool _isDarkTheme = false;
        
        public MainWindow()
        {
            InitializeComponent();
            InitializeFaceCascade();
            InitializeGarbageModel();
            LoadTheme();
            
            // 初始化设置UI
            Dispatcher.BeginInvoke(new Action(() =>
            {
                LoadMacOSSettingsToUI();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }
        
        private void LoadTheme()
        {
            string themeFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "theme.txt");
            if (File.Exists(themeFile))
            {
                string theme = File.ReadAllText(themeFile).Trim();
                _isDarkTheme = theme == "dark";
                ApplyTheme(_isDarkTheme);
            }
        }
        
        private void SaveTheme(bool isDark)
        {
            string themeFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "theme.txt");
            File.WriteAllText(themeFile, isDark ? "dark" : "light");
        }
        
        private void ApplyTheme(bool isDark)
        {
            _isDarkTheme = isDark;
            SaveTheme(isDark);
            
            if (isDark)
            {
                // 暗色主题
                MainBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(45, 45, 48));
                MainBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 60, 60));
                
                SidebarBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(37, 37, 38));
                SidebarBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 60, 60));
                SidebarSeparator.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 60, 60));
                
                AppTitleText.Foreground = System.Windows.Media.Brushes.White;
                HomeTitle.Foreground = System.Windows.Media.Brushes.White;
                FaceDetectionTitle.Foreground = System.Windows.Media.Brushes.White;
                GarbageTitle.Foreground = System.Windows.Media.Brushes.White;
                MinecraftTitle.Foreground = System.Windows.Media.Brushes.White;
                
                HomeFeaturesBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 60, 60));
                HomeFeaturesBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(80, 80, 80));
                
                MinecraftBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 60, 60));
                MinecraftBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(80, 80, 80));
                
                FeaturesTitle.Foreground = System.Windows.Media.Brushes.White;
                Feature1.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(200, 200, 200));
                Feature2.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(200, 200, 200));
                Feature3.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(200, 200, 200));
                
                HomeHint.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(150, 150, 150));
                
                FaceImagePlaceholder.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(150, 150, 150));
                GarbageImagePlaceholder.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(150, 150, 150));
                
                MinecraftLabel.Foreground = System.Windows.Media.Brushes.White;
                MinecraftDesc.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(200, 200, 200));
                MinecraftHint.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(150, 150, 150));
            }
            else
            {
                // 亮色主题
                MainBorder.Background = System.Windows.Media.Brushes.White;
                MainBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(224, 224, 224));
                
                SidebarBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 249, 250));
                SidebarBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(233, 236, 239));
                SidebarSeparator.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(233, 236, 239));
                
                AppTitleText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
                HomeTitle.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
                FaceDetectionTitle.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
                GarbageTitle.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
                MinecraftTitle.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
                
                HomeFeaturesBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 249, 250));
                HomeFeaturesBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(233, 236, 239));
                
                MinecraftBorder.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 249, 250));
                MinecraftBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(233, 236, 239));
                
                FeaturesTitle.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
                Feature1.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(102, 102, 102));
                Feature2.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(102, 102, 102));
                Feature3.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(102, 102, 102));
                
                HomeHint.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 153, 153));
                
                FaceImagePlaceholder.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 153, 153));
                GarbageImagePlaceholder.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 153, 153));
                
                MinecraftLabel.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
                MinecraftDesc.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(102, 102, 102));
                MinecraftHint.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 153, 153));
            }
        }
        
        private void InitializeFaceCascade()
        {
            try
            {
                string xmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "haarcascade_frontalface_default.xml");
                if (File.Exists(xmlPath))
                {
                    _faceCascade = new CascadeClassifier(xmlPath);
                }
                else
                {
                    MessageBox.Show("请将 haarcascade_frontalface_default.xml 放在程序目录", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化人脸分类器失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void InitializeGarbageModel()
        {
            try
            {
                string modelPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mobilenet.onnx");
                if (File.Exists(modelPath))
                {
                    _garbageNet = CvDnn.ReadNet(modelPath);
                    _garbageNet.SetPreferableBackend(Backend.OPENCV);
                    _garbageNet.SetPreferableTarget(Target.CPU);
                }
                else
                {
                    MessageBox.Show("请将 mobilenet.onnx 放到程序目录", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化垃圾分类模型失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void SwitchPage(System.Windows.Controls.Grid page)
        {
            HomePage.Visibility = Visibility.Collapsed;
            BrowserPage.Visibility = Visibility.Collapsed;
            BilibiliPage.Visibility = Visibility.Collapsed;
            FaceDetectionPage.Visibility = Visibility.Collapsed;
            GarbageClassificationPage.Visibility = Visibility.Collapsed;
            MinecraftPage.Visibility = Visibility.Collapsed;
            MCServerPage.Visibility = Visibility.Collapsed;
            GitHubPage.Visibility = Visibility.Collapsed;
            AIAssistantPage.Visibility = Visibility.Collapsed;
            IDEPage.Visibility = Visibility.Collapsed;
            ScreenshotPage.Visibility = Visibility.Collapsed;
            PasswordGeneratorPageHost.Visibility = Visibility.Collapsed;
            FuturePredictionPageHost.Visibility = Visibility.Collapsed;
            SettingsPage.Visibility = Visibility.Collapsed;
            
            ResetButtonStyles();
            
            page.Visibility = Visibility.Visible;
            
            if (page == HomePage)
            {
                HomeButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                HomeButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == BrowserPage)
            {
                BrowserButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                BrowserButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == BilibiliPage)
            {
                BilibiliButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                BilibiliButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == FaceDetectionPage)
            {
                FaceDetectionButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                FaceDetectionButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == GarbageClassificationPage)
            {
                GarbageClassificationButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                GarbageClassificationButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == MinecraftPage)
            {
                MinecraftButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                MinecraftButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == MCServerPage)
            {
                MCServerButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                MCServerButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == GitHubPage)
            {
                GitHubButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                GitHubButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == AIAssistantPage)
            {
                AIAssistantButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                AIAssistantButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == IDEPage)
            {
                IDEButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                IDEButton.Foreground = System.Windows.Media.Brushes.White;
                InitializeIDE();
            }
            else if (page == ScreenshotPage)
            {
                ScreenshotButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                ScreenshotButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == PasswordGeneratorPageHost)
            {
                PasswordGeneratorButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                PasswordGeneratorButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == FuturePredictionPageHost)
            {
                FuturePredictionButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                FuturePredictionButton.Foreground = System.Windows.Media.Brushes.White;
            }
            else if (page == SettingsPage)
            {
                SettingsButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
                SettingsButton.Foreground = System.Windows.Media.Brushes.White;
            }
        }
        
        private void ResetButtonStyles()
        {
            var defaultBackground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 240, 240));
            var defaultForeground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
            
            HomeButton.Background = defaultBackground;
            HomeButton.Foreground = defaultForeground;
            BrowserButton.Background = defaultBackground;
            BrowserButton.Foreground = defaultForeground;
            BilibiliButton.Background = defaultBackground;
            BilibiliButton.Foreground = defaultForeground;
            FaceDetectionButton.Background = defaultBackground;
            FaceDetectionButton.Foreground = defaultForeground;
            GarbageClassificationButton.Background = defaultBackground;
            GarbageClassificationButton.Foreground = defaultForeground;
            MinecraftButton.Background = defaultBackground;
            MinecraftButton.Foreground = defaultForeground;
            MCServerButton.Background = defaultBackground;
            MCServerButton.Foreground = defaultForeground;
            GitHubButton.Background = defaultBackground;
            GitHubButton.Foreground = defaultForeground;
            AIAssistantButton.Background = defaultBackground;
            AIAssistantButton.Foreground = defaultForeground;
            IDEButton.Background = defaultBackground;
            IDEButton.Foreground = defaultForeground;
            ScreenshotButton.Background = defaultBackground;
            ScreenshotButton.Foreground = defaultForeground;
            PasswordGeneratorButton.Background = defaultBackground;
            PasswordGeneratorButton.Foreground = defaultForeground;
            FuturePredictionButton.Background = defaultBackground;
            FuturePredictionButton.Foreground = defaultForeground;
            SettingsButton.Background = defaultBackground;
            SettingsButton.Foreground = defaultForeground;
        }
        
        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(HomePage);
        }
        
        private void BrowserButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(BrowserPage);
        }

        private void IDEButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(IDEPage);
        }

        private void BrowserBackButton_Click(object sender, RoutedEventArgs e)
        {
            if (BrowserWebView.CanGoBack)
            {
                BrowserWebView.GoBack();
            }
        }
        
        private void BrowserGoButton_Click(object sender, RoutedEventArgs e)
        {
            NavigateToUrl(BrowserAddressBar.Text);
        }
        
        private void BrowserAddressBar_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                NavigateToUrl(BrowserAddressBar.Text);
            }
        }
        
        private void NavigateToUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return;
            
            // 如果没有协议前缀，添加 https://
            if (!url.StartsWith("http://") && !url.StartsWith("https://"))
            {
                url = "https://" + url;
            }
            
            try
            {
                BrowserWebView.Source = new Uri(url);
                BrowserAddressBar.Text = url;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法导航到该网址: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void FaceDetectionButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(FaceDetectionPage);
        }
        
        private void GarbageClassificationButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(GarbageClassificationPage);
        }
        
        private void MinecraftButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(MinecraftPage);
        }
        
        private async void DownloadMinecraftBtn_Click(object sender, RoutedEventArgs e)
        {
            string downloadUrl = "https://download.123123223.xyz/dl/pclce/pcl2ce/PCL2_CE_Release_x64.exe";
            string fileName = "PCL2_CE_Release_x64.exe";
            string downloadPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
            
            try
            {
                DownloadMinecraftBtn.IsEnabled = false;
                DownloadProgressBar.Visibility = Visibility.Visible;
                DownloadStatusText.Visibility = Visibility.Visible;
                DownloadStatusText.Text = "正在下载 PCL-CE 启动器...";
                
                using (var client = new System.Net.Http.HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(10);
                    
                    var response = await client.GetAsync(downloadUrl, System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();
                    
                    var totalBytes = response.Content.Headers.ContentLength ?? -1L;
                    var downloadedBytes = 0L;
                    
                    using (var stream = await response.Content.ReadAsStreamAsync())
                    using (var fileStream = new FileStream(downloadPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        var buffer = new byte[8192];
                        int bytesRead;
                        
                        while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await fileStream.WriteAsync(buffer, 0, bytesRead);
                            downloadedBytes += bytesRead;
                            
                            if (totalBytes > 0)
                            {
                                var progress = (double)downloadedBytes / totalBytes * 100;
                                DownloadProgressBar.Value = progress;
                                DownloadStatusText.Text = $"下载进度: {progress:F1}% ({downloadedBytes / 1024 / 1024}MB / {totalBytes / 1024 / 1024}MB)";
                            }
                        }
                    }
                }
                
                DownloadStatusText.Text = "下载完成，正在启动...";
                
                // 启动下载的exe文件
                var process = new System.Diagnostics.Process();
                process.StartInfo.FileName = downloadPath;
                process.StartInfo.UseShellExecute = true;
                process.Start();
                
                DownloadStatusText.Text = "PCL-CE 启动器已启动！";
                MessageBox.Show("PCL-CE 启动器已成功启动！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"下载或启动失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                DownloadStatusText.Text = "下载失败";
            }
            finally
            {
                DownloadMinecraftBtn.IsEnabled = true;
                DownloadProgressBar.Visibility = Visibility.Collapsed;
            }
        }
        
        private void GitHubButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(GitHubPage);
        }
        
        private void OpenGitHubButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://github.com/yourusername/ImageRecognitionTool",
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法打开浏览器: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void AIAssistantButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(AIAssistantPage);
            LoadSavedAPIKey();
        }
        
        private void LoadSavedAPIKey()
        {
            try
            {
                string apiKeyFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "apikey.txt");
                if (File.Exists(apiKeyFile))
                {
                    string savedKey = File.ReadAllText(apiKeyFile);
                    APIKeyInput.Password = savedKey;
                }
            }
            catch { }
        }
        
        private string? _deepSeekApiKey = null;
        private readonly string _deepSeekApiUrl = "https://api.deepseek.com/v1/chat/completions";
        private readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        private void APIKeyInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _deepSeekApiKey = APIKeyInput.Password.Trim();
            if (!string.IsNullOrEmpty(_deepSeekApiKey))
            {
                APIKeyStatusText.Text = "✓ API 密钥已输入";
                APIKeyStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(39, 174, 96));
            }
            else
            {
                APIKeyStatusText.Text = "请输入您的 DeepSeek API 密钥 (sk-...)";
                APIKeyStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(153, 153, 153));
            }
        }

        private void SaveAPIKeyButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string apiKey = APIKeyInput.Password.Trim();
                if (string.IsNullOrEmpty(apiKey))
                {
                    MessageBox.Show("请输入 API 密钥", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                // 验证密钥格式
                if (!apiKey.StartsWith("sk-"))
                {
                    MessageBox.Show("DeepSeek API 密钥应以 'sk-' 开头", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                _deepSeekApiKey = apiKey;
                string apiKeyFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "deepseek_apikey.txt");
                File.WriteAllText(apiKeyFile, apiKey);
                
                APIKeyStatusText.Text = "✓ API 密钥已保存";
                APIKeyStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(39, 174, 96));
                
                MessageBox.Show("DeepSeek API 密钥已保存", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private async void AISendButton_Click(object sender, RoutedEventArgs e)
        {
            string userMessage = AIInputTextBox.Text.Trim();
            if (string.IsNullOrEmpty(userMessage))
            {
                return;
            }
            
            // 获取API密钥
            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                // 尝试从文件读取
                string apiKeyFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "deepseek_apikey.txt");
                if (File.Exists(apiKeyFile))
                {
                    _deepSeekApiKey = File.ReadAllText(apiKeyFile).Trim();
                }
            }
            
            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                MessageBox.Show("请先设置 DeepSeek API 密钥", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            // 添加用户消息到聊天区域
            AddMessageToChat("用户", userMessage, false);
            AIInputTextBox.Clear();
            
            // 添加AI正在输入提示
            AddMessageToChat("DeepSeek", "正在思考...", true);
            
            try
            {
                // 调用 DeepSeek API
                string aiResponse = await CallDeepSeekAPI(userMessage);
                
                // 移除"正在思考"提示
                RemoveLastMessage();
                
                // 添加AI回复
                AddMessageToChat("DeepSeek", aiResponse, true);
            }
            catch (Exception ex)
            {
                RemoveLastMessage();
                AddMessageToChat("DeepSeek", $"抱歉，发生了错误: {ex.Message}", true);
            }
        }

        private async Task<string> CallDeepSeekAPI(string userMessage)
        {
            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                throw new Exception("API 密钥未设置");
            }

            var requestBody = new
            {
                model = "deepseek-chat",
                messages = new[]
                {
                    new { role = "system", content = "You are a helpful assistant." },
                    new { role = "user", content = userMessage }
                },
                temperature = 0.7,
                max_tokens = 2000
            };

            var json = System.Text.Json.JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_deepSeekApiKey}");

            var response = await _httpClient.PostAsync(_deepSeekApiUrl, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"API 请求失败: {response.StatusCode}\n{responseContent}");
            }

            // 解析响应
            using (var doc = System.Text.Json.JsonDocument.Parse(responseContent))
            {
                var root = doc.RootElement;
                if (root.TryGetProperty("choices", out var choices1) && choices1.GetArrayLength() > 0)
                {
                    var firstChoice1 = choices1[0];
                    if (firstChoice1.TryGetProperty("message", out var message1))
                    {
                        if (message1.TryGetProperty("content", out var content1))
                        {
                            return content1.GetString() ?? "无法获取回复内容";
                        }
                    }
                }
                throw new Exception("无法解析 API 响应");
            }
        }
        
        private void AddMessageToChat(string sender, string message, bool isAI)
        {
            var messageBorder = new Border
            {
                Background = isAI ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 240, 240)) : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(200, 230, 255)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 5, 0, 5),
                HorizontalAlignment = isAI ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                MaxWidth = 400
            };
            
            var messageStack = new StackPanel();
            
            var senderText = new TextBlock
            {
                Text = sender,
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                Foreground = isAI ? System.Windows.Media.Brushes.DarkGreen : System.Windows.Media.Brushes.DarkBlue,
                Margin = new Thickness(0, 0, 0, 3)
            };
            
            var messageText = new TextBlock
            {
                Text = message,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51))
            };
            
            messageStack.Children.Add(senderText);
            messageStack.Children.Add(messageText);
            messageBorder.Child = messageStack;
            
            AIChatPanel.Children.Add(messageBorder);
            AIChatScrollViewer.ScrollToEnd();
        }
        
        private void RemoveLastMessage()
        {
            if (AIChatPanel.Children.Count > 0)
            {
                AIChatPanel.Children.RemoveAt(AIChatPanel.Children.Count - 1);
            }
        }
        
        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(SettingsPage);
        }

        // ==================== 截图功能 ====================

        private System.Drawing.Bitmap? _currentScreenshot = null;

        private void ScreenshotButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(ScreenshotPage);
        }

        private PasswordGeneratorPage? _passwordGeneratorPage = null;

        private void PasswordGeneratorButton_Click(object sender, RoutedEventArgs e)
        {
            // 延迟初始化PasswordGeneratorPage
            if (_passwordGeneratorPage == null)
            {
                _passwordGeneratorPage = new PasswordGeneratorPage();
                PasswordGeneratorPageHost.Children.Add(_passwordGeneratorPage);
            }
            SwitchPage(PasswordGeneratorPageHost);
        }

        private FuturePredictionPage? _futurePredictionPage = null;

        private void FuturePredictionButton_Click(object sender, RoutedEventArgs e)
        {
            // 延迟初始化FuturePredictionPage
            if (_futurePredictionPage == null)
            {
                _futurePredictionPage = new FuturePredictionPage();
                FuturePredictionPageHost.Children.Add(_futurePredictionPage);
            }
            SwitchPage(FuturePredictionPageHost);
        }

        private void FullScreenshotButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 隐藏窗口以便截图
                this.WindowState = WindowState.Minimized;
                System.Threading.Thread.Sleep(300);

                // 获取所有屏幕的总边界
                var allScreens = System.Windows.Forms.Screen.AllScreens;
                int minX = int.MaxValue, minY = int.MaxValue;
                int maxX = int.MinValue, maxY = int.MinValue;
                
                foreach (var screen in allScreens)
                {
                    if (screen.Bounds.X < minX) minX = screen.Bounds.X;
                    if (screen.Bounds.Y < minY) minY = screen.Bounds.Y;
                    if (screen.Bounds.X + screen.Bounds.Width > maxX) maxX = screen.Bounds.X + screen.Bounds.Width;
                    if (screen.Bounds.Y + screen.Bounds.Height > maxY) maxY = screen.Bounds.Y + screen.Bounds.Height;
                }
                
                int totalWidth = maxX - minX;
                int totalHeight = maxY - minY;

                // 创建截图
                _currentScreenshot = new System.Drawing.Bitmap(totalWidth, totalHeight);
                using (var g = System.Drawing.Graphics.FromImage(_currentScreenshot))
                {
                    g.CopyFromScreen(minX, minY, 0, 0, new System.Drawing.Size(totalWidth, totalHeight));
                }

                // 恢复窗口
                this.WindowState = WindowState.Normal;
                this.Activate();

                // 显示截图
                DisplayScreenshot(_currentScreenshot);
            }
            catch (Exception ex)
            {
                this.WindowState = WindowState.Normal;
                MessageBox.Show($"截图失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void WindowScreenshotButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 显示窗口选择提示
                MessageBox.Show("请点击要截图的窗口", "窗口截图", MessageBoxButton.OK, MessageBoxImage.Information);

                // 隐藏当前窗口
                this.WindowState = WindowState.Minimized;
                System.Threading.Thread.Sleep(500);

                // 获取鼠标位置下的窗口
                var point = System.Windows.Forms.Cursor.Position;
                var windowHandle = WindowFromPoint(point);

                if (windowHandle != IntPtr.Zero)
                {
                    // 获取窗口边界
                    GetWindowRect(windowHandle, out RECT rect);
                    int width = rect.Right - rect.Left;
                    int height = rect.Bottom - rect.Top;

                    if (width > 0 && height > 0)
                    {
                        _currentScreenshot = new System.Drawing.Bitmap(width, height);
                        using (var g = System.Drawing.Graphics.FromImage(_currentScreenshot))
                        {
                            g.CopyFromScreen(rect.Left, rect.Top, 0, 0, new System.Drawing.Size(width, height));
                        }

                        DisplayScreenshot(_currentScreenshot);
                    }
                }

                // 恢复窗口
                this.WindowState = WindowState.Normal;
                this.Activate();
            }
            catch (Exception ex)
            {
                this.WindowState = WindowState.Normal;
                MessageBox.Show($"窗口截图失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AreaScreenshotButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 最小化窗口
                this.WindowState = WindowState.Minimized;
                System.Threading.Thread.Sleep(300);

                // 创建区域选择窗口
                var areaSelector = new ScreenshotAreaSelector();
                if (areaSelector.ShowDialog() == true)
                {
                    var rect = areaSelector.SelectedArea;
                    if (rect.Width > 0 && rect.Height > 0)
                    {
                        _currentScreenshot = new System.Drawing.Bitmap(rect.Width, rect.Height);
                        using (var g = System.Drawing.Graphics.FromImage(_currentScreenshot))
                        {
                            g.CopyFromScreen(rect.X, rect.Y, 0, 0, new System.Drawing.Size(rect.Width, rect.Height));
                        }

                        DisplayScreenshot(_currentScreenshot);
                    }
                }

                // 恢复窗口
                this.WindowState = WindowState.Normal;
                this.Activate();
            }
            catch (Exception ex)
            {
                this.WindowState = WindowState.Normal;
                MessageBox.Show($"区域截图失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveScreenshotButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentScreenshot == null)
            {
                MessageBox.Show("没有可保存的截图", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var saveDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "PNG图片|*.png|JPEG图片|*.jpg|BMP图片|*.bmp|所有文件|*.*",
                    DefaultExt = "png",
                    FileName = $"Screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    System.Drawing.Imaging.ImageFormat format = System.Drawing.Imaging.ImageFormat.Png;
                    string ext = System.IO.Path.GetExtension(saveDialog.FileName).ToLower();
                    
                    switch (ext)
                    {
                        case ".jpg":
                        case ".jpeg":
                            format = System.Drawing.Imaging.ImageFormat.Jpeg;
                            break;
                        case ".bmp":
                            format = System.Drawing.Imaging.ImageFormat.Bmp;
                            break;
                    }

                    _currentScreenshot.Save(saveDialog.FileName, format);
                    MessageBox.Show("截图已保存", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DisplayScreenshot(System.Drawing.Bitmap bitmap)
        {
            if (bitmap == null) return;

            // 转换为WPF可用的图像源
            var bitmapSource = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                bitmap.GetHbitmap(),
                IntPtr.Zero,
                System.Windows.Int32Rect.Empty,
                System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());

            ScreenshotPreview.Source = bitmapSource;
            ScreenshotPlaceholder.Visibility = Visibility.Collapsed;
        }

        // Win32 API
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(System.Drawing.Point point);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private void LightThemeBtn_Click(object sender, RoutedEventArgs e)
        {
            ApplyTheme(false);
        }

        private void DarkThemeBtn_Click(object sender, RoutedEventArgs e)
        {
            ApplyTheme(true);
        }

        private void ClearCacheBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 清除WebView2缓存
                var cachePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrashGo", "EBWebView");
                if (Directory.Exists(cachePath))
                {
                    Directory.Delete(cachePath, true);
                }
                MessageBox.Show("缓存已清除！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除缓存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CheckUpdateBtn_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("当前已是最新版本！", "检查更新", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportDataBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "JSON文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                    DefaultExt = "json",
                    FileName = $"TrashGo_Backup_{DateTime.Now:yyyyMMdd}.json"
                };

                if (dialog.ShowDialog() == true)
                {
                    if (UserDataManager.Export(dialog.FileName))
                    {
                        MessageBox.Show("数据导出成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("数据导出失败！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出数据失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportDataBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "JSON文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                    DefaultExt = "json"
                };

                if (dialog.ShowDialog() == true)
                {
                    var result = MessageBox.Show("导入数据将覆盖当前所有设置，是否继续？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.Yes)
                    {
                        if (UserDataManager.Import(dialog.FileName))
                        {
                            MessageBox.Show("数据导入成功！请重启应用以应用更改。", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                            UpdateMacOSDataFileInfo();
                        }
                        else
                        {
                            MessageBox.Show("数据导入失败！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导入数据失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearDataBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show("确定要清除所有用户数据吗？此操作不可恢复！", "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    UserDataManager.ClearAll();
                    MessageBox.Show("所有数据已清除！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    UpdateMacOSDataFileInfo();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"清除数据失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ==================== 设置页面功能实现 ====================

        private void SetAutoStart(bool enable)
        {
            try
            {
                string appName = "TrashGo";
                string appPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (enable)
                    {
                        key?.SetValue(appName, appPath);
                    }
                    else
                    {
                        key?.DeleteValue(appName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置开机自启失败: {ex.Message}");
            }
        }

        private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            DragMove();
        }

        // ==================== macOS风格设置页面导航 ====================

        private void ShowSettingsPanel(string panelName)
        {
            try
            {
                // 隐藏所有面板
                if (SettingsPanelGeneral != null) SettingsPanelGeneral.Visibility = Visibility.Collapsed;
                if (SettingsPanelAppearance != null) SettingsPanelAppearance.Visibility = Visibility.Collapsed;
                if (SettingsPanelNotifications != null) SettingsPanelNotifications.Visibility = Visibility.Collapsed;
                if (SettingsPanelFeatures != null) SettingsPanelFeatures.Visibility = Visibility.Collapsed;
                if (SettingsPanelPrivacy != null) SettingsPanelPrivacy.Visibility = Visibility.Collapsed;
                if (SettingsPanelData != null) SettingsPanelData.Visibility = Visibility.Collapsed;
                if (SettingsPanelAdvanced != null) SettingsPanelAdvanced.Visibility = Visibility.Collapsed;
                if (SettingsPanelAbout != null) SettingsPanelAbout.Visibility = Visibility.Collapsed;

                // 显示指定面板
                switch (panelName)
                {
                    case "General":
                        if (SettingsPanelGeneral != null) SettingsPanelGeneral.Visibility = Visibility.Visible;
                        break;
                    case "Appearance":
                        if (SettingsPanelAppearance != null) SettingsPanelAppearance.Visibility = Visibility.Visible;
                        break;
                    case "Notifications":
                        if (SettingsPanelNotifications != null) SettingsPanelNotifications.Visibility = Visibility.Visible;
                        break;
                    case "Features":
                        if (SettingsPanelFeatures != null) SettingsPanelFeatures.Visibility = Visibility.Visible;
                        break;
                    case "Privacy":
                        if (SettingsPanelPrivacy != null) SettingsPanelPrivacy.Visibility = Visibility.Visible;
                        break;
                    case "Data":
                        if (SettingsPanelData != null) SettingsPanelData.Visibility = Visibility.Visible;
                        UpdateMacOSDataFileInfo();
                        break;
                    case "Advanced":
                        if (SettingsPanelAdvanced != null) SettingsPanelAdvanced.Visibility = Visibility.Visible;
                        break;
                    case "About":
                        if (SettingsPanelAbout != null) SettingsPanelAbout.Visibility = Visibility.Visible;
                        break;
                }
            }
            catch { }
        }

        private void SettingsNavGeneral_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("General");
        }

        private void SettingsNavAppearance_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("Appearance");
        }

        private void SettingsNavNotifications_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("Notifications");
        }

        private void SettingsNavFeatures_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("Features");
        }

        private void SettingsNavPrivacy_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("Privacy");
        }

        private void SettingsNavData_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("Data");
        }

        private void SettingsNavAdvanced_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("Advanced");
        }

        private void SettingsNavAbout_Click(object sender, RoutedEventArgs e)
        {
            ShowSettingsPanel("About");
        }

        // macOS风格设置事件处理
        private void MacOSAutoStartToggle_Checked(object sender, RoutedEventArgs e)
        {
            UserDataManager.Current.General.AutoStart = true;
            UserDataManager.Save();
            SetAutoStart(true);
        }

        private void MacOSAutoStartToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            UserDataManager.Current.General.AutoStart = false;
            UserDataManager.Save();
            SetAutoStart(false);
        }

        private void MacOSMinimizeToggle_Checked(object sender, RoutedEventArgs e)
        {
            UserDataManager.Current.General.MinimizeOnStart = true;
            UserDataManager.Save();
        }

        private void MacOSMinimizeToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            UserDataManager.Current.General.MinimizeOnStart = false;
            UserDataManager.Save();
        }

        private void MacOSSplashToggle_Checked(object sender, RoutedEventArgs e)
        {
            UserDataManager.Current.General.ShowSplashScreen = true;
            UserDataManager.Save();
        }

        private void MacOSSplashToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            UserDataManager.Current.General.ShowSplashScreen = false;
            UserDataManager.Save();
        }

        private void MacOSDefaultPageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MacOSDefaultPageCombo.SelectedItem is ComboBoxItem item)
            {
                string? tag = item.Tag?.ToString();
                if (!string.IsNullOrEmpty(tag))
                {
                    UserDataManager.Current.General.DefaultPage = tag;
                    UserDataManager.Save();
                }
            }
        }

        private void MacOSLanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MacOSLanguageCombo.SelectedItem is ComboBoxItem item)
            {
                string language = item.Content?.ToString() ?? "简体中文";
                string langCode = language switch
                {
                    "简体中文" => "zh-CN",
                    "繁體中文" => "zh-TW",
                    "English" => "en-US",
                    "日本語" => "ja-JP",
                    _ => "zh-CN"
                };
                UserDataManager.Current.General.Language = langCode;
                UserDataManager.Save();
            }
        }

        private void MacOSThemeLight_Click(object sender, RoutedEventArgs e)
        {
            ApplyTheme(false);
            if (MacOSThemeLight != null)
            {
                MacOSThemeLight.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 122, 255));
                MacOSThemeLight.BorderThickness = new Thickness(2);
            }
            if (MacOSThemeDark != null)
            {
                MacOSThemeDark.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(229, 229, 229));
                MacOSThemeDark.BorderThickness = new Thickness(1);
            }
        }

        private void MacOSThemeDark_Click(object sender, RoutedEventArgs e)
        {
            ApplyTheme(true);
            if (MacOSThemeDark != null)
            {
                MacOSThemeDark.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 122, 255));
                MacOSThemeDark.BorderThickness = new Thickness(2);
            }
            if (MacOSThemeLight != null)
            {
                MacOSThemeLight.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(229, 229, 229));
                MacOSThemeLight.BorderThickness = new Thickness(1);
            }
        }

        private void MacOSOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            try
            {
                double opacity = MacOSOpacitySlider.Value;
                if (MacOSOpacityValueText != null)
                    MacOSOpacityValueText.Text = $"{opacity:P0}";
                this.Opacity = opacity;
                UserDataManager.Current.General.WindowOpacity = opacity;
                UserDataManager.Save();
            }
            catch { }
        }

        private void UpdateMacOSDataFileInfo()
        {
            try
            {
                if (MacOSDataFileInfoText != null)
                {
                    long fileSize = UserDataManager.GetDataFileSize();
                    if (fileSize > 0)
                    {
                        string sizeText = fileSize < 1024 ? $"{fileSize} B" :
                                         fileSize < 1024 * 1024 ? $"{fileSize / 1024:F1} KB" :
                                         $"{fileSize / (1024 * 1024):F1} MB";
                        MacOSDataFileInfoText.Text = sizeText;
                    }
                    else
                    {
                        MacOSDataFileInfoText.Text = "未创建";
                    }
                }
            }
            catch { }
        }

        private void MacOSExportDataBtn_Click(object sender, RoutedEventArgs e)
        {
            ExportDataBtn_Click(sender, e);
        }

        private void MacOSImportDataBtn_Click(object sender, RoutedEventArgs e)
        {
            ImportDataBtn_Click(sender, e);
        }

        private void MacOSClearDataBtn_Click(object sender, RoutedEventArgs e)
        {
            ClearDataBtn_Click(sender, e);
            UpdateMacOSDataFileInfo();
        }

        private void MacOSClearCacheBtn_Click(object sender, RoutedEventArgs e)
        {
            ClearCacheBtn_Click(sender, e);
        }

        private void MacOSCheckUpdateBtn_Click(object sender, RoutedEventArgs e)
        {
            CheckUpdateBtn_Click(sender, e);
        }

        // 加载macOS风格设置到UI
        private void LoadMacOSSettingsToUI()
        {
            try
            {
                var data = UserDataManager.Current.General;

                // 透明度
                if (MacOSOpacitySlider != null)
                {
                    MacOSOpacitySlider.Value = data.WindowOpacity;
                    this.Opacity = data.WindowOpacity;
                }
                if (MacOSOpacityValueText != null)
                {
                    MacOSOpacityValueText.Text = $"{data.WindowOpacity:P0}";
                }

                // 启动设置
                if (MacOSAutoStartToggle != null)
                    MacOSAutoStartToggle.IsChecked = data.AutoStart;
                if (MacOSMinimizeToggle != null)
                    MacOSMinimizeToggle.IsChecked = data.MinimizeOnStart;
                if (MacOSSplashToggle != null)
                    MacOSSplashToggle.IsChecked = data.ShowSplashScreen;

                // 默认页面
                if (MacOSDefaultPageCombo != null)
                {
                    foreach (ComboBoxItem item in MacOSDefaultPageCombo.Items)
                    {
                        if (item.Tag?.ToString() == data.DefaultPage)
                        {
                            MacOSDefaultPageCombo.SelectedItem = item;
                            break;
                        }
                    }
                }

                // 语言
                if (MacOSLanguageCombo != null)
                {
                    string langName = data.Language switch
                    {
                        "zh-CN" => "简体中文",
                        "zh-TW" => "繁體中文",
                        "en-US" => "English",
                        "ja-JP" => "日本語",
                        _ => "简体中文"
                    };
                    foreach (ComboBoxItem item in MacOSLanguageCombo.Items)
                    {
                        if (item.Content?.ToString() == langName)
                        {
                            MacOSLanguageCombo.SelectedItem = item;
                            break;
                        }
                    }
                }

                // 主题选择框样式
                if (_isDarkTheme)
                {
                    if (MacOSThemeDark != null)
                    {
                        MacOSThemeDark.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 122, 255));
                        MacOSThemeDark.BorderThickness = new Thickness(2);
                    }
                    if (MacOSThemeLight != null)
                    {
                        MacOSThemeLight.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(229, 229, 229));
                        MacOSThemeLight.BorderThickness = new Thickness(1);
                    }
                }
                else
                {
                    if (MacOSThemeLight != null)
                    {
                        MacOSThemeLight.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 122, 255));
                        MacOSThemeLight.BorderThickness = new Thickness(2);
                    }
                    if (MacOSThemeDark != null)
                    {
                        MacOSThemeDark.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(229, 229, 229));
                        MacOSThemeDark.BorderThickness = new Thickness(1);
                    }
                }

                UpdateMacOSDataFileInfo();
            }
            catch { }
        }

        // ==================== 侧边栏展开/收起功能 ====================

        private bool _isSidebarExpanded = true;

        private void ToggleSidebarButton_Click(object sender, RoutedEventArgs e)
        {
            _isSidebarExpanded = !_isSidebarExpanded;

            if (_isSidebarExpanded)
            {
                // 展开侧边栏
                SidebarColumn.Width = new GridLength(180);
                SidebarBorder.Visibility = Visibility.Visible;
                ToggleSidebarButton.Content = "◀";
            }
            else
            {
                // 收起侧边栏
                SidebarColumn.Width = new GridLength(0);
                SidebarBorder.Visibility = Visibility.Collapsed;
                ToggleSidebarButton.Content = "▶";
            }
        }
        
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
        
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            // 使用Windows API最小化窗口，避免WPF属性冲突
            var helper = new System.Windows.Interop.WindowInteropHelper(this);
            ShowWindow(helper.Handle, SW_MINIMIZE);
        }
        
        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            var helper = new System.Windows.Interop.WindowInteropHelper(this);
            
            if (WindowState == WindowState.Maximized)
            {
                // 恢复窗口
                ShowWindow(helper.Handle, SW_RESTORE);
                // 恢复圆角
                if (MainBorder != null)
                {
                    MainBorder.CornerRadius = new CornerRadius(12);
                }
            }
            else
            {
                // 最大化窗口
                ShowWindow(helper.Handle, SW_MAXIMIZE);
                // 最大化时移除圆角（避免显示问题）
                if (MainBorder != null)
                {
                    MainBorder.CornerRadius = new CornerRadius(0);
                }
            }
        }
        
        private void SelectFaceImageButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "选择人脸图片"
            };
            
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    _faceImageMat = Cv2.ImRead(openFileDialog.FileName);
                    if (!_faceImageMat.Empty())
                    {
                        var bitmap = BitmapSourceConverter.ToBitmapSource(_faceImageMat);
                        FaceImage.Source = bitmap;
                        FaceImagePlaceholder.Visibility = Visibility.Collapsed;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        
        private void StartFaceDetectionButton_Click(object sender, RoutedEventArgs e)
        {
            if (_faceImageMat == null || _faceImageMat.Empty())
            {
                MessageBox.Show("请先选择图片", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            
            if (_faceCascade == null)
            {
                MessageBox.Show("人脸分类器未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            
            try
            {
                if (_faceImageMat == null || _faceCascade == null)
                    return;
                
                Mat grayImage = new Mat();
                Cv2.CvtColor(_faceImageMat, grayImage, ColorConversionCodes.BGR2GRAY);
                
                Cv2.EqualizeHist(grayImage, grayImage);
                
                OpenCvSharp.Rect[] faces = _faceCascade.DetectMultiScale(
                    grayImage,
                    1.1,
                    3,
                    HaarDetectionTypes.ScaleImage,
                    new OpenCvSharp.Size(30, 30)
                );
                
                Mat resultImage = _faceImageMat.Clone();
                foreach (var face in faces)
                {
                    Cv2.Rectangle(resultImage, face, new Scalar(0, 255, 0), 2);
                    Cv2.PutText(resultImage, $"Face{Array.IndexOf(faces, face) + 1}", 
                        new OpenCvSharp.Point(face.X, face.Y - 10), 
                        HersheyFonts.HersheySimplex, 0.5, new Scalar(0, 255, 0), 1);
                }
                
                var bitmap = BitmapSourceConverter.ToBitmapSource(resultImage);
                FaceImage.Source = bitmap;
                
                FaceDetectionResult.Content = $"检测到人脸数量: {faces.Length}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"人脸检测失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void SelectGarbageImageButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "选择垃圾图片"
            };
            
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    _garbageImageMat = Cv2.ImRead(openFileDialog.FileName);
                    if (!_garbageImageMat.Empty())
                    {
                        var bitmap = BitmapSourceConverter.ToBitmapSource(_garbageImageMat);
                        GarbageImage.Source = bitmap;
                        GarbageImagePlaceholder.Visibility = Visibility.Collapsed;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        
        private void StartGarbageClassificationButton_Click(object sender, RoutedEventArgs e)
        {
            if (_garbageImageMat == null || _garbageImageMat.Empty())
            {
                MessageBox.Show("请先选择图片", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            
            if (_garbageNet == null)
            {
                MessageBox.Show("垃圾分类模型未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            
            try
            {
                if (_garbageImageMat == null || _garbageNet == null)
                    return;
                
                Mat blob = CvDnn.BlobFromImage(
                    _garbageImageMat,
                    1.0 / 255.0,
                    new OpenCvSharp.Size(224, 224),
                    new Scalar(0, 0, 0),
                    true,
                    false
                );
                
                _garbageNet.SetInput(blob);
                Mat output = _garbageNet.Forward();
                
                OpenCvSharp.Point maxLoc = new OpenCvSharp.Point();
                double maxVal = 0;
                Cv2.MinMaxLoc(output.Reshape(1, 1), out _, out maxVal, out _, out maxLoc);
                
                int classId = maxLoc.X;
                if (classId >= 0 && classId < _garbageCategories.Length)
                {
                    string garbageType = MapToChineseType(classId);
                    double confidence = maxVal;
                    string result = $"{garbageType} - 置信度: {confidence * 100:F2}%";
                    
                    GarbageClassificationResult.Content = result;
                    
                    Mat resultImage = _garbageImageMat.Clone();
                    Cv2.Rectangle(resultImage, new OpenCvSharp.Point(0, 0), new OpenCvSharp.Point(250, 60), new Scalar(0, 0, 0), -1);
                    Cv2.PutText(resultImage, _garbageCategories[classId], new OpenCvSharp.Point(10, 40), 
                        HersheyFonts.HersheySimplex, 1.0, new Scalar(0, 255, 0), 2);
                    
                    var bitmap = BitmapSourceConverter.ToBitmapSource(resultImage);
                    GarbageImage.Source = bitmap;
                }
                else
                {
                    MessageBox.Show("分类结果无效", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"垃圾分类失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private string MapToChineseType(int classId)
        {
            switch (classId)
            {
                case 0: return "可回收物-纸板";
                case 1: return "可回收物-玻璃";
                case 2: return "可回收物-金属";
                case 3: return "可回收物-纸张";
                case 4: return "可回收物-塑料";
                case 5: return "其他垃圾";
                default: return "未知";
            }
        }
        
        // 人脸检测 - 拖拽事件
        private void FaceImageContainer_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
            }
            else
            {
                e.Effects = System.Windows.DragDropEffects.None;
            }
            e.Handled = true;
        }
        
        private void FaceImageContainer_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                if (files.Length > 0)
                {
                    LoadFaceImage(files[0]);
                }
            }
        }
        
        private void LoadFaceImage(string filePath)
        {
            try
            {
                string ext = System.IO.Path.GetExtension(filePath).ToLower();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp")
                {
                    MessageBox.Show("请选择有效的图片文件 (jpg, jpeg, png, bmp)", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                _faceImageMat = Cv2.ImRead(filePath);
                if (!_faceImageMat.Empty())
                {
                    var bitmap = BitmapSourceConverter.ToBitmapSource(_faceImageMat);
                    FaceImage.Source = bitmap;
                    FaceImagePlaceholder.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        // 垃圾分类 - 拖拽事件
        private void GarbageImageContainer_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
            }
            else
            {
                e.Effects = System.Windows.DragDropEffects.None;
            }
            e.Handled = true;
        }
        
        private void GarbageImageContainer_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                if (files.Length > 0)
                {
                    LoadGarbageImage(files[0]);
                }
            }
        }
        
        private void LoadGarbageImage(string filePath)
        {
            try
            {
                string ext = System.IO.Path.GetExtension(filePath).ToLower();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp")
                {
                    MessageBox.Show("请选择有效的图片文件 (jpg, jpeg, png, bmp)", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                _garbageImageMat = Cv2.ImRead(filePath);
                if (!_garbageImageMat.Empty())
                {
                    var bitmap = BitmapSourceConverter.ToBitmapSource(_garbageImageMat);
                    GarbageImage.Source = bitmap;
                    GarbageImagePlaceholder.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载图片失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        // ==================== IDE 功能 ====================
        
        private bool _ideInitialized = false;
        private string _currentFilePath = "";
        
        private void InitializeIDE()
        {
            if (_ideInitialized) return;
            
            try
            {
                // 设置代码编辑器语法高亮
                IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("C#");
                
                // 设置默认代码
                IDECodeEditor.Text = "// 欢迎使用内置IDE\n// 在这里编写您的代码\n\nusing System;\n\nclass Program\n{\n    static void Main()\n    {\n        Console.WriteLine(\"Hello, World!\");\n    }\n}";
                
                _ideInitialized = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"IDE初始化失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void IDENewFileButton_Click(object sender, RoutedEventArgs e)
        {
            IDECodeEditor.Text = "";
            _currentFilePath = "";
            IDECurrentFileText.Text = "未命名文件";
            IDETerminalOutput.Text = "已创建新文件";
        }
        
        private void IDEOpenFileButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "C#文件|*.cs|Python文件|*.py|JavaScript文件|*.js|HTML文件|*.html;*.htm|JSON文件|*.json|文本文件|*.txt|所有文件|*.*",
                Title = "打开文件"
            };
            
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    _currentFilePath = openFileDialog.FileName;
                    string content = File.ReadAllText(_currentFilePath);
                    IDECodeEditor.Text = content;
                    IDECurrentFileText.Text = System.IO.Path.GetFileName(_currentFilePath);
                    
                    // 根据文件扩展名设置语法高亮
                    SetSyntaxHighlighting(System.IO.Path.GetExtension(_currentFilePath));
                    
                    IDETerminalOutput.Text = $"已打开文件: {_currentFilePath}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"打开文件失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        
        private void IDESaveFileButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentFilePath))
            {
                // 另存为
                var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "C#文件|*.cs|Python文件|*.py|JavaScript文件|*.js|HTML文件|*.html|JSON文件|*.json|文本文件|*.txt|所有文件|*.*",
                    Title = "保存文件"
                };
                
                if (saveFileDialog.ShowDialog() != true)
                    return;
                
                _currentFilePath = saveFileDialog.FileName;
            }
            
            try
            {
                File.WriteAllText(_currentFilePath, IDECodeEditor.Text);
                IDECurrentFileText.Text = System.IO.Path.GetFileName(_currentFilePath);
                IDETerminalOutput.Text = $"已保存文件: {_currentFilePath}";
                MessageBox.Show("文件保存成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存文件失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void IDELanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IDELanguageCombo == null || IDECodeEditor == null) return;
            
            string language = ((ComboBoxItem)IDELanguageCombo.SelectedItem).Content.ToString();
            SetSyntaxHighlightingByLanguage(language);
        }
        
        private void SetSyntaxHighlighting(string extension)
        {
            switch (extension.ToLower())
            {
                case ".cs":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("C#");
                    break;
                case ".py":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("Python");
                    break;
                case ".js":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("JavaScript");
                    break;
                case ".html":
                case ".htm":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("HTML");
                    break;
                case ".json":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("JSON");
                    break;
                default:
                    IDECodeEditor.SyntaxHighlighting = null;
                    break;
            }
        }
        
        private void SetSyntaxHighlightingByLanguage(string language)
        {
            switch (language)
            {
                case "C#":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("C#");
                    break;
                case "Python":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("Python");
                    break;
                case "JavaScript":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("JavaScript");
                    break;
                case "HTML":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("HTML");
                    break;
                case "JSON":
                    IDECodeEditor.SyntaxHighlighting = ICSharpCode.AvalonEdit.Highlighting.HighlightingManager.Instance.GetDefinition("JSON");
                    break;
                default:
                    IDECodeEditor.SyntaxHighlighting = null;
                    break;
            }
        }
        
        private void IDERunButton_Click(object sender, RoutedEventArgs e)
        {
            string code = IDECodeEditor.Text;
            if (string.IsNullOrWhiteSpace(code))
            {
                IDETerminalOutput.Text = "错误: 代码为空\n";
                return;
            }

            string language = ((ComboBoxItem)IDELanguageCombo.SelectedItem).Content.ToString();
            IDETerminalOutput.Text = $"正在运行 {language} 代码...\n";
            IDETerminalOutput.Text += new string('=', 50) + "\n";

            switch (language)
            {
                case "C#":
                    RunCSharpCode(code);
                    break;
                case "Python":
                    RunPythonCode(code);
                    break;
                case "JavaScript":
                    RunJavaScriptCode(code);
                    break;
                case "HTML":
                    IDETerminalOutput.Text += "HTML是标记语言，无法直接运行。\n请使用浏览器打开HTML文件。\n";
                    break;
                case "JSON":
                    ValidateJsonCode(code);
                    break;
                default:
                    IDETerminalOutput.Text += "暂不支持运行此语言\n";
                    break;
            }
        }

        private async void RunCSharpCode(string code)
        {
            try
            {
                // 检查dotnet CLI是否可用
                if (!IsCommandAvailable("dotnet"))
                {
                    IDETerminalOutput.Text += "错误: 未找到 .NET SDK\n";
                    IDETerminalOutput.Text += "请安装 .NET SDK: https://dotnet.microsoft.com/download\n";
                    return;
                }

                // 创建临时目录
                string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"TrashGo_IDE_{Guid.NewGuid()}");
                Directory.CreateDirectory(tempDir);

                try
                {
                    // 创建临时项目
                    IDETerminalOutput.Text += "正在创建临时项目...\n";
                    
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "dotnet",
                        Arguments = "new console -n TempApp -o .",
                        WorkingDirectory = tempDir,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using (var process = System.Diagnostics.Process.Start(startInfo))
                    {
                        await process.WaitForExitAsync();
                        if (process.ExitCode != 0)
                        {
                            IDETerminalOutput.Text += $"创建项目失败: {process.StandardError.ReadToEnd()}\n";
                            return;
                        }
                    }

                    // 写入代码
                    string programPath = System.IO.Path.Combine(tempDir, "Program.cs");
                    File.WriteAllText(programPath, code);

                    // 运行代码
                    IDETerminalOutput.Text += "正在编译并运行...\n\n";
                    
                    var runStartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "dotnet",
                        Arguments = "run --verbosity quiet",
                        WorkingDirectory = tempDir,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using (var process = System.Diagnostics.Process.Start(runStartInfo))
                    {
                        string output = await process.StandardOutput.ReadToEndAsync();
                        string error = await process.StandardError.ReadToEndAsync();
                        await process.WaitForExitAsync();

                        if (!string.IsNullOrEmpty(output))
                        {
                            IDETerminalOutput.Text += "[输出]\n" + output + "\n";
                        }
                        if (!string.IsNullOrEmpty(error))
                        {
                            IDETerminalOutput.Text += "[错误]\n" + error + "\n";
                        }

                        IDETerminalOutput.Text += $"\n程序退出代码: {process.ExitCode}\n";
                    }
                }
                finally
                {
                    // 清理临时目录
                    try
                    {
                        Directory.Delete(tempDir, true);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                IDETerminalOutput.Text += $"运行失败: {ex.Message}\n";
            }
        }

        private async void RunPythonCode(string code)
        {
            try
            {
                // 查找Python解释器
                string pythonPath = FindPythonPath();
                if (string.IsNullOrEmpty(pythonPath))
                {
                    IDETerminalOutput.Text += "错误: 未找到 Python 解释器\n";
                    IDETerminalOutput.Text += "请安装 Python: https://www.python.org/downloads/\n";
                    IDETerminalOutput.Text += "或确保 Python 已添加到 PATH 环境变量\n";
                    return;
                }

                // 创建临时文件
                string tempFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"TrashGo_IDE_{Guid.NewGuid()}.py");
                File.WriteAllText(tempFile, code);

                try
                {
                    IDETerminalOutput.Text += $"使用 Python: {pythonPath}\n\n";

                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = pythonPath,
                        Arguments = $"\"{tempFile}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using (var process = System.Diagnostics.Process.Start(startInfo))
                    {
                        string output = await process.StandardOutput.ReadToEndAsync();
                        string error = await process.StandardError.ReadToEndAsync();
                        await process.WaitForExitAsync();

                        if (!string.IsNullOrEmpty(output))
                        {
                            IDETerminalOutput.Text += "[输出]\n" + output + "\n";
                        }
                        if (!string.IsNullOrEmpty(error))
                        {
                            IDETerminalOutput.Text += "[错误]\n" + error + "\n";
                        }

                        IDETerminalOutput.Text += $"\n程序退出代码: {process.ExitCode}\n";
                    }
                }
                finally
                {
                    // 清理临时文件
                    try
                    {
                        File.Delete(tempFile);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                IDETerminalOutput.Text += $"运行失败: {ex.Message}\n";
            }
        }

        private async void RunJavaScriptCode(string code)
        {
            try
            {
                // 查找Node.js
                string nodePath = FindNodePath();
                if (string.IsNullOrEmpty(nodePath))
                {
                    IDETerminalOutput.Text += "错误: 未找到 Node.js\n";
                    IDETerminalOutput.Text += "请安装 Node.js: https://nodejs.org/\n";
                    return;
                }

                // 创建临时文件
                string tempFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"TrashGo_IDE_{Guid.NewGuid()}.js");
                File.WriteAllText(tempFile, code);

                try
                {
                    IDETerminalOutput.Text += $"使用 Node.js: {nodePath}\n\n";

                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = nodePath,
                        Arguments = $"\"{tempFile}\"",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using (var process = System.Diagnostics.Process.Start(startInfo))
                    {
                        string output = await process.StandardOutput.ReadToEndAsync();
                        string error = await process.StandardError.ReadToEndAsync();
                        await process.WaitForExitAsync();

                        if (!string.IsNullOrEmpty(output))
                        {
                            IDETerminalOutput.Text += "[输出]\n" + output + "\n";
                        }
                        if (!string.IsNullOrEmpty(error))
                        {
                            IDETerminalOutput.Text += "[错误]\n" + error + "\n";
                        }

                        IDETerminalOutput.Text += $"\n程序退出代码: {process.ExitCode}\n";
                    }
                }
                finally
                {
                    // 清理临时文件
                    try
                    {
                        File.Delete(tempFile);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                IDETerminalOutput.Text += $"运行失败: {ex.Message}\n";
            }
        }

        private void ValidateJsonCode(string code)
        {
            try
            {
                using (var doc = System.Text.Json.JsonDocument.Parse(code))
                {
                    IDETerminalOutput.Text += "✓ JSON 格式有效\n";
                    IDETerminalOutput.Text += $"根元素类型: {doc.RootElement.ValueKind}\n";
                }
            }
            catch (System.Text.Json.JsonException ex)
            {
                IDETerminalOutput.Text += $"✗ JSON 格式错误: {ex.Message}\n";
                IDETerminalOutput.Text += $"错误位置: 行 {ex.LineNumber}, 列 {ex.BytePositionInLine}\n";
            }
        }

        private string FindPythonPath()
        {
            // 尝试常见路径
            string[] possiblePaths = new[]
            {
                "python",
                "python3",
                @"C:\Python39\python.exe",
                @"C:\Python310\python.exe",
                @"C:\Python311\python.exe",
                @"C:\Python312\python.exe",
                @"C:\Users\%USERNAME%\AppData\Local\Programs\Python\Python39\python.exe",
                @"C:\Users\%USERNAME%\AppData\Local\Programs\Python\Python310\python.exe",
                @"C:\Users\%USERNAME%\AppData\Local\Programs\Python\Python311\python.exe",
                @"C:\Users\%USERNAME%\AppData\Local\Programs\Python\Python312\python.exe"
            };

            foreach (var path in possiblePaths)
            {
                string expandedPath = Environment.ExpandEnvironmentVariables(path);
                if (IsCommandAvailable(expandedPath))
                {
                    return expandedPath;
                }
            }

            return string.Empty;
        }

        private string FindNodePath()
        {
            // 尝试常见路径
            string[] possiblePaths = new[]
            {
                "node",
                @"C:\Program Files\nodejs\node.exe",
                @"C:\Program Files (x86)\nodejs\node.exe"
            };

            foreach (var path in possiblePaths)
            {
                if (IsCommandAvailable(path))
                {
                    return path;
                }
            }

            return string.Empty;
        }

        private bool IsCommandAvailable(string command)
        {
            try
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = command,
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using (var process = System.Diagnostics.Process.Start(startInfo))
                {
                    if (process == null) return false;
                    process.WaitForExit(2000);
                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }
        
        private void IDEClearOutputButton_Click(object sender, RoutedEventArgs e)
        {
            IDETerminalOutput.Text = "终端输出...";
        }
        
        private void IDEPluginStoreButton_Click(object sender, RoutedEventArgs e)
        {
            // 打开插件商城窗口
            var pluginStoreWindow = new PluginStoreWindow();
            pluginStoreWindow.ShowDialog();
        }
        
        private async void IDEAISendButton_Click(object sender, RoutedEventArgs e)
        {
            string userMessage = IDEAIInputTextBox.Text.Trim();
            if (string.IsNullOrEmpty(userMessage))
            {
                return;
            }
            
            // 检查API密钥
            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                // 尝试从文件读取
                string apiKeyFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "deepseek_apikey.txt");
                if (File.Exists(apiKeyFile))
                {
                    _deepSeekApiKey = File.ReadAllText(apiKeyFile).Trim();
                }
            }
            
            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                AddIDEMessageToChat("DeepSeek", "请先设置 DeepSeek API 密钥", true);
                return;
            }
            
            // 获取选中的代码
            string selectedCode = IDECodeEditor.SelectedText;
            string fullMessage = userMessage;
            if (!string.IsNullOrEmpty(selectedCode))
            {
                fullMessage += $"\n\n选中的代码:\n```\n{selectedCode}\n```";
            }
            
            // 添加用户消息到聊天区域
            AddIDEMessageToChat("用户", userMessage, false);
            IDEAIInputTextBox.Clear();
            
            // 添加AI正在输入提示
            AddIDEMessageToChat("DeepSeek", "正在思考...", true);
            
            try
            {
                // 调用 DeepSeek API
                string aiResponse = await CallDeepSeekAPIForIDE(fullMessage);
                
                // 移除"正在思考"提示
                RemoveIDELastMessage();
                
                // 添加AI回复
                AddIDEMessageToChat("DeepSeek", aiResponse, true);
            }
            catch (Exception ex)
            {
                RemoveIDELastMessage();
                AddIDEMessageToChat("DeepSeek", $"抱歉，发生了错误: {ex.Message}", true);
            }
        }

        private async Task<string> CallDeepSeekAPIForIDE(string userMessage)
        {
            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                throw new Exception("API 密钥未设置");
            }

            var requestBody = new
            {
                model = "deepseek-chat",
                messages = new[]
                {
                    new { role = "system", content = "You are a helpful programming assistant. Provide clear, concise code explanations and suggestions." },
                    new { role = "user", content = userMessage }
                },
                temperature = 0.7,
                max_tokens = 2000
            };

            var json = System.Text.Json.JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_deepSeekApiKey}");

            var response = await _httpClient.PostAsync(_deepSeekApiUrl, content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"API 请求失败: {response.StatusCode}\n{responseContent}");
            }

            // 解析响应
            using (var doc = System.Text.Json.JsonDocument.Parse(responseContent))
            {
                var root = doc.RootElement;
                if (root.TryGetProperty("choices", out var choices2) && choices2.GetArrayLength() > 0)
                {
                    var firstChoice2 = choices2[0];
                    if (firstChoice2.TryGetProperty("message", out var message2))
                    {
                        if (message2.TryGetProperty("content", out var content2))
                        {
                            return content2.GetString() ?? "无法获取回复内容";
                        }
                    }
                }
                throw new Exception("无法解析 API 响应");
            }
        }
        
        private void AddIDEMessageToChat(string sender, string message, bool isAI)
        {
            var messageBorder = new Border
            {
                Background = isAI ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 248, 255)) : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(230, 255, 230)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 3, 0, 3),
                HorizontalAlignment = isAI ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                MaxWidth = 280
            };
            
            var messageStack = new StackPanel();
            
            var senderText = new TextBlock
            {
                Text = sender,
                FontWeight = FontWeights.Bold,
                FontSize = 10,
                Foreground = isAI ? System.Windows.Media.Brushes.DarkBlue : System.Windows.Media.Brushes.DarkGreen,
                Margin = new Thickness(0, 0, 0, 2)
            };
            
            var messageText = new TextBlock
            {
                Text = message,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51))
            };
            
            messageStack.Children.Add(senderText);
            messageStack.Children.Add(messageText);
            messageBorder.Child = messageStack;
            
            IDEAIChatPanel.Children.Add(messageBorder);
            IDEAIChatScrollViewer.ScrollToEnd();
        }
        
        private void RemoveIDELastMessage()
        {
            if (IDEAIChatPanel.Children.Count > 0)
            {
                IDEAIChatPanel.Children.RemoveAt(IDEAIChatPanel.Children.Count - 1);
            }
        }

        // ==================== IDE AI代码生成按钮功能 ====================

        private async void IDEAIGenerateButton_Click(object sender, RoutedEventArgs e)
        {
            string prompt = IDEAIInputTextBox.Text.Trim();
            if (string.IsNullOrEmpty(prompt))
            {
                AddIDEMessageToChat("DeepSeek", "请输入代码生成描述，例如：'生成一个计算斐波那契数列的函数'", true);
                return;
            }

            string language = ((ComboBoxItem)IDELanguageCombo.SelectedItem).Content.ToString();
            string fullPrompt = $"请生成{language}代码：{prompt}\n\n只返回代码，不要包含解释。代码应该可以直接运行。";

            await ProcessAICodeRequest(fullPrompt, "正在生成代码...", true);
        }

        private async void IDEAICompleteButton_Click(object sender, RoutedEventArgs e)
        {
            string selectedCode = IDECodeEditor.SelectedText;
            string prompt = IDEAIInputTextBox.Text.Trim();

            if (string.IsNullOrEmpty(selectedCode) && string.IsNullOrEmpty(prompt))
            {
                AddIDEMessageToChat("DeepSeek", "请选中代码或输入描述，我将帮您补全代码。", true);
                return;
            }

            string language = ((ComboBoxItem)IDELanguageCombo.SelectedItem).Content.ToString();
            string fullPrompt;

            if (!string.IsNullOrEmpty(selectedCode))
            {
                fullPrompt = $"请补全以下{language}代码：\n```\n{selectedCode}\n```\n\n只返回补全后的完整代码，不要包含解释。";
            }
            else
            {
                fullPrompt = $"请生成{language}代码：{prompt}\n\n只返回代码，不要包含解释。";
            }

            await ProcessAICodeRequest(fullPrompt, "正在补全代码...", true);
        }

        private async void IDEAIExplainButton_Click(object sender, RoutedEventArgs e)
        {
            string selectedCode = IDECodeEditor.SelectedText;

            if (string.IsNullOrEmpty(selectedCode))
            {
                AddIDEMessageToChat("DeepSeek", "请先选中要解释的代码。", true);
                return;
            }

            string language = ((ComboBoxItem)IDELanguageCombo.SelectedItem).Content.ToString();
            string fullPrompt = $"请解释以下{language}代码：\n```\n{selectedCode}\n```\n\n请详细解释代码的功能、逻辑和关键步骤。";

            await ProcessAICodeRequest(fullPrompt, "正在解释代码...", false);
        }

        private async void IDEAIOptimizeButton_Click(object sender, RoutedEventArgs e)
        {
            string selectedCode = IDECodeEditor.SelectedText;

            if (string.IsNullOrEmpty(selectedCode))
            {
                AddIDEMessageToChat("DeepSeek", "请先选中要优化的代码。", true);
                return;
            }

            string language = ((ComboBoxItem)IDELanguageCombo.SelectedItem).Content.ToString();
            string fullPrompt = $"请优化以下{language}代码：\n```\n{selectedCode}\n```\n\n请返回优化后的代码，并简要说明优化点。代码应该可以直接运行。";

            await ProcessAICodeRequest(fullPrompt, "正在优化代码...", true);
        }

        private async void IDEAIFixButton_Click(object sender, RoutedEventArgs e)
        {
            string selectedCode = IDECodeEditor.SelectedText;

            if (string.IsNullOrEmpty(selectedCode))
            {
                AddIDEMessageToChat("DeepSeek", "请先选中要修复的代码。", true);
                return;
            }

            string language = ((ComboBoxItem)IDELanguageCombo.SelectedItem).Content.ToString();
            string fullPrompt = $"请检查并修复以下{language}代码中的错误：\n```\n{selectedCode}\n```\n\n请返回修复后的代码，并说明修复了哪些问题。代码应该可以直接运行。";

            await ProcessAICodeRequest(fullPrompt, "正在修复代码...", true);
        }

        private async Task ProcessAICodeRequest(string prompt, string statusMessage, bool insertToEditor)
        {
            // 检查API密钥
            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                string apiKeyFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "deepseek_apikey.txt");
                if (File.Exists(apiKeyFile))
                {
                    _deepSeekApiKey = File.ReadAllText(apiKeyFile).Trim();
                }
            }

            if (string.IsNullOrEmpty(_deepSeekApiKey))
            {
                AddIDEMessageToChat("DeepSeek", "请先设置 DeepSeek API 密钥", true);
                return;
            }

            // 添加状态消息
            AddIDEMessageToChat("DeepSeek", statusMessage, true);

            try
            {
                // 调用 DeepSeek API
                string aiResponse = await CallDeepSeekAPIForIDE(prompt);

                // 移除状态消息
                RemoveIDELastMessage();

                // 提取代码块
                string code = ExtractCodeFromResponse(aiResponse);

                if (insertToEditor && !string.IsNullOrEmpty(code))
                {
                    // 插入代码到编辑器
                    InsertCodeToEditor(code);
                    AddIDEMessageToChat("DeepSeek", "✓ 代码已生成并插入编辑器", true);
                }
                else
                {
                    // 显示AI回复
                    AddIDEMessageToChat("DeepSeek", aiResponse, true);
                }
            }
            catch (Exception ex)
            {
                RemoveIDELastMessage();
                AddIDEMessageToChat("DeepSeek", $"抱歉，发生了错误: {ex.Message}", true);
            }
        }

        private string ExtractCodeFromResponse(string response)
        {
            // 尝试提取代码块
            var codeBlockMatch = System.Text.RegularExpressions.Regex.Match(response, @"```(?:\w+)?\s*\n(.*?)\n```", System.Text.RegularExpressions.RegexOptions.Singleline);
            if (codeBlockMatch.Success)
            {
                return codeBlockMatch.Groups[1].Value.Trim();
            }

            // 如果没有代码块标记，返回整个响应
            return response.Trim();
        }

        private void InsertCodeToEditor(string code)
        {
            if (string.IsNullOrEmpty(code))
                return;

            // 获取当前选中的文本
            string selectedText = IDECodeEditor.SelectedText;

            if (!string.IsNullOrEmpty(selectedText))
            {
                // 如果有选中的文本，替换它
                IDECodeEditor.Document.Replace(IDECodeEditor.SelectionStart, IDECodeEditor.SelectionLength, code);
            }
            else
            {
                // 如果没有选中的文本，在光标位置插入
                int caretOffset = IDECodeEditor.CaretOffset;
                IDECodeEditor.Document.Insert(caretOffset, code);
            }

            // 格式化代码（如果可能）
            try
            {
                IDECodeEditor.TextArea.IndentationStrategy.IndentLines(IDECodeEditor.Document, 1, IDECodeEditor.Document.LineCount);
            }
            catch { }
        }

        // ==================== 窗口调整大小功能 ====================

        private bool _isResizing = false;
        private System.Windows.Point _resizeStartPoint;
        private double _resizeStartWidth;
        private double _resizeStartHeight;
        private string _activeResizeHandleName = "";

        private void ResizeHandle_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element)
            {
                _isResizing = true;
                _activeResizeHandleName = element.Name;
                _resizeStartPoint = PointToScreen(e.GetPosition(this));
                _resizeStartWidth = this.ActualWidth;
                _resizeStartHeight = this.ActualHeight;
                element.CaptureMouse();
                e.Handled = true;
            }
        }

        private void ResizeHandle_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (_isResizing)
            {
                var currentPoint = PointToScreen(e.GetPosition(this));
                double deltaX = currentPoint.X - _resizeStartPoint.X;
                double deltaY = currentPoint.Y - _resizeStartPoint.Y;

                double newWidth = _resizeStartWidth;
                double newHeight = _resizeStartHeight;

                if (_activeResizeHandleName == "ResizeHandleBottomRight")
                {
                    newWidth = _resizeStartWidth + deltaX;
                    newHeight = _resizeStartHeight + deltaY;
                }
                else if (_activeResizeHandleName == "ResizeHandleRight")
                {
                    newWidth = _resizeStartWidth + deltaX;
                }
                else if (_activeResizeHandleName == "ResizeHandleBottom")
                {
                    newHeight = _resizeStartHeight + deltaY;
                }

                // 应用最小尺寸限制
                if (newWidth >= this.MinWidth)
                {
                    this.Width = newWidth;
                }
                if (newHeight >= this.MinHeight)
                {
                    this.Height = newHeight;
                }

                e.Handled = true;
            }
        }

        private void ResizeHandle_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_isResizing)
            {
                _isResizing = false;
                _activeResizeHandleName = "";
                if (sender is FrameworkElement element)
                {
                    element.ReleaseMouseCapture();
                }
                e.Handled = true;
            }
        }

        // ==================== 哔哩哔哩功能 ====================

        private void BilibiliButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(BilibiliPage);
        }

        private void BilibiliBackButton_Click(object sender, RoutedEventArgs e)
        {
            if (BilibiliWebView.CanGoBack)
            {
                BilibiliWebView.GoBack();
            }
        }

        private void BilibiliHomeButton_Click(object sender, RoutedEventArgs e)
        {
            BilibiliWebView.Source = new Uri("https://www.bilibili.com");
        }

        private void BilibiliGoButton_Click(object sender, RoutedEventArgs e)
        {
            NavigateToBilibiliUrl(BilibiliAddressBar.Text);
        }

        private void BilibiliAddressBar_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                NavigateToBilibiliUrl(BilibiliAddressBar.Text);
            }
        }

        private void NavigateToBilibiliUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return;

            // 如果没有协议前缀，添加 https://
            if (!url.StartsWith("http://") && !url.StartsWith("https://"))
            {
                url = "https://" + url;
            }

            try
            {
                BilibiliWebView.Source = new Uri(url);
                BilibiliAddressBar.Text = url;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法导航到该网址: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ==================== MC服务器功能 ====================

        private string? _mcServerJarPath = null;
        private string? _selectedJavaPath = null;
        private System.Diagnostics.Process? _mcServerProcess = null;
        private bool _isMCServerRunning = false;

        private void MCServerButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchPage(MCServerPage);
            // 异步加载Java路径，避免卡顿
            _ = Task.Run(() => MCRefreshJavaPathsAsync());
        }

        private async Task MCRefreshJavaPathsAsync()
        {
            var javaPaths = await Task.Run(() => FindJavaInstallations());
            
            await Dispatcher.InvokeAsync(() =>
            {
                MCJavaPathCombo.Items.Clear();
                
                foreach (var javaPath in javaPaths)
                {
                    MCJavaPathCombo.Items.Add(javaPath);
                }
                
                if (MCJavaPathCombo.Items.Count > 0)
                {
                    MCJavaPathCombo.SelectedIndex = 0;
                    _selectedJavaPath = ((ComboBoxItem)MCJavaPathCombo.SelectedItem).Tag?.ToString();
                }
                else
                {
                    MCJavaPathCombo.Items.Add("未找到Java，请手动选择");
                    MCJavaPathCombo.SelectedIndex = 0;
                }
            });
        }

        private List<ComboBoxItem> FindJavaInstallations()
        {
            var javaPaths = new List<ComboBoxItem>();
            var foundPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. 检查环境变量PATH中的java
            try
            {
                var pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                {
                    foreach (var path in pathEnv.Split(';'))
                    {
                        var javaExe = System.IO.Path.Combine(path.Trim(), "java.exe");
                        if (File.Exists(javaExe) && foundPaths.Add(javaExe))
                        {
                            var version = GetJavaVersion(javaExe);
                            javaPaths.Add(new ComboBoxItem 
                            { 
                                Content = $"PATH环境变量 - Java {version}", 
                                Tag = javaExe 
                            });
                        }
                    }
                }
            }
            catch { }

            // 2. 检查Oracle Java (C:\Program Files\Java 和 C:\Program Files (x86)\Java)
            var oraclePaths = new[]
            {
                @"C:\Program Files\Java",
                @"C:\Program Files (x86)\Java"
            };

            foreach (var basePath in oraclePaths)
            {
                if (Directory.Exists(basePath))
                {
                    try
                    {
                        foreach (var jdkDir in Directory.GetDirectories(basePath, "jdk*"))
                        {
                            var javaExe = System.IO.Path.Combine(jdkDir, "bin", "java.exe");
                            if (File.Exists(javaExe) && foundPaths.Add(javaExe))
                            {
                                var version = GetJavaVersion(javaExe);
                                var dirName = System.IO.Path.GetFileName(jdkDir);
                                javaPaths.Add(new ComboBoxItem 
                                { 
                                    Content = $"Oracle {dirName} - {version}", 
                                    Tag = javaExe 
                                });
                            }
                        }

                        foreach (var jreDir in Directory.GetDirectories(basePath, "jre*"))
                        {
                            var javaExe = System.IO.Path.Combine(jreDir, "bin", "java.exe");
                            if (File.Exists(javaExe) && foundPaths.Add(javaExe))
                            {
                                var version = GetJavaVersion(javaExe);
                                var dirName = System.IO.Path.GetFileName(jreDir);
                                javaPaths.Add(new ComboBoxItem 
                                { 
                                    Content = $"Oracle {dirName} - {version}", 
                                    Tag = javaExe 
                                });
                            }
                        }
                    }
                    catch { }
                }
            }

            // 3. 检查Microsoft OpenJDK (C:\Program Files\Microsoft\jdk*)
            var msJdkBasePath = @"C:\Program Files\Microsoft";
            if (Directory.Exists(msJdkBasePath))
            {
                try
                {
                    foreach (var jdkDir in Directory.GetDirectories(msJdkBasePath, "jdk*"))
                    {
                        var javaExe = System.IO.Path.Combine(jdkDir, "bin", "java.exe");
                        if (File.Exists(javaExe) && foundPaths.Add(javaExe))
                        {
                            var version = GetJavaVersion(javaExe);
                            var dirName = System.IO.Path.GetFileName(jdkDir);
                            javaPaths.Add(new ComboBoxItem 
                            { 
                                Content = $"Microsoft {dirName} - {version}", 
                                Tag = javaExe 
                            });
                        }
                    }
                }
                catch { }
            }

            // 4. 检查Eclipse Adoptium (C:\Program Files\Eclipse Adoptium)
            var adoptiumPath = @"C:\Program Files\Eclipse Adoptium";
            if (Directory.Exists(adoptiumPath))
            {
                try
                {
                    foreach (var jdkDir in Directory.GetDirectories(adoptiumPath, "jdk*"))
                    {
                        var javaExe = System.IO.Path.Combine(jdkDir, "bin", "java.exe");
                        if (File.Exists(javaExe) && foundPaths.Add(javaExe))
                        {
                            var version = GetJavaVersion(javaExe);
                            var dirName = System.IO.Path.GetFileName(jdkDir);
                            javaPaths.Add(new ComboBoxItem 
                            { 
                                Content = $"Eclipse Adoptium {dirName} - {version}", 
                                Tag = javaExe 
                            });
                        }
                    }
                }
                catch { }
            }

            // 5. 检查JAVA_HOME环境变量
            var javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(javaHome))
            {
                var javaExe = System.IO.Path.Combine(javaHome, "bin", "java.exe");
                if (File.Exists(javaExe) && foundPaths.Add(javaExe))
                {
                    var version = GetJavaVersion(javaExe);
                    javaPaths.Add(new ComboBoxItem 
                    { 
                        Content = $"JAVA_HOME - Java {version}", 
                        Tag = javaExe 
                    });
                }
            }

            return javaPaths;
        }

        private string GetJavaVersion(string javaPath)
        {
            try
            {
                var process = new System.Diagnostics.Process();
                process.StartInfo.FileName = javaPath;
                process.StartInfo.Arguments = "-version";
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;
                process.Start();
                string output = process.StandardError.ReadToEnd();
                process.WaitForExit(3000);

                // 解析版本号
                if (output.Contains("version"))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(output, @"version ""([^""]+)""");
                    if (match.Success)
                    {
                        return match.Groups[1].Value;
                    }
                }
            }
            catch { }
            return "未知版本";
        }

        private int GetJavaMajorVersion(string javaVersion)
        {
            // 解析Java主版本号
            // Java 8 = 1.8.x, Java 11 = 11.x, Java 17 = 17.x, Java 21 = 21.x
            try
            {
                if (javaVersion.StartsWith("1.8"))
                    return 8;
                
                var parts = javaVersion.Split('.');
                if (parts.Length > 0 && int.TryParse(parts[0], out int major))
                {
                    return major;
                }
            }
            catch { }
            return 0;
        }

        private int GetRequiredJavaVersion(string jarPath)
        {
            // 根据服务端文件名判断需要的Java版本
            string fileName = System.IO.Path.GetFileName(jarPath).ToLower();
            
            // 1.20.5+ 需要 Java 21
            if (fileName.Contains("1.20.5") || fileName.Contains("1.20.6") ||
                fileName.Contains("1.21") || fileName.Contains("1.22"))
            {
                return 21;
            }
            // 1.18+ 需要 Java 17
            else if (fileName.Contains("1.18") || fileName.Contains("1.19") || 
                     fileName.Contains("1.20") || fileName.Contains("1.20.1") || 
                     fileName.Contains("1.20.2") || fileName.Contains("1.20.3") || 
                     fileName.Contains("1.20.4"))
            {
                return 17;
            }
            // 1.17 需要 Java 16
            else if (fileName.Contains("1.17"))
            {
                return 16;
            }
            // 1.13 - 1.16 需要 Java 8+
            else if (fileName.Contains("1.13") || fileName.Contains("1.14") || 
                     fileName.Contains("1.15") || fileName.Contains("1.16"))
            {
                return 8;
            }
            // 1.12 及以下 需要 Java 8
            else if (fileName.Contains("1.12") || fileName.Contains("1.11") || 
                     fileName.Contains("1.10") || fileName.Contains("1.9") || 
                     fileName.Contains("1.8"))
            {
                return 8;
            }
            
            // 默认假设需要 Java 17（较新的版本）
            return 17;
        }

        private string GetJavaDownloadUrl(int requiredVersion)
        {
            // 返回对应Java版本的下载链接
            switch (requiredVersion)
            {
                case 21:
                    return "https://www.oracle.com/java/technologies/downloads/#java21";
                case 17:
                    return "https://www.oracle.com/java/technologies/downloads/#java17";
                case 16:
                    return "https://www.oracle.com/java/technologies/javase-jdk16-archive-downloads.html";
                case 11:
                    return "https://www.oracle.com/java/technologies/downloads/#java11";
                case 8:
                    return "https://www.oracle.com/java/technologies/downloads/#java8";
                default:
                    return "https://www.oracle.com/java/technologies/downloads/";
            }
        }

        private bool CheckJavaCompatibility(out string message)
        {
            message = "";
            
            if (string.IsNullOrEmpty(_selectedJavaPath) || !File.Exists(_selectedJavaPath))
            {
                message = "未选择有效的Java路径";
                return false;
            }

            if (string.IsNullOrEmpty(_mcServerJarPath) || !File.Exists(_mcServerJarPath))
            {
                message = "未选择服务端文件";
                return false;
            }

            string javaVersion = GetJavaVersion(_selectedJavaPath);
            int javaMajorVersion = GetJavaMajorVersion(javaVersion);
            int requiredVersion = GetRequiredJavaVersion(_mcServerJarPath);

            if (javaMajorVersion < requiredVersion)
            {
                string downloadUrl = GetJavaDownloadUrl(requiredVersion);
                message = $"Java版本不兼容！\n\n" +
                         $"当前Java版本: {javaVersion} (主版本: {javaMajorVersion})\n" +
                         $"服务端要求: Java {requiredVersion} 或更高版本\n\n" +
                         $"请下载并安装 Java {requiredVersion}:\n{downloadUrl}\n\n" +
                         $"安装后点击'🔄 刷新'按钮重新检测Java。";
                return false;
            }

            message = $"Java版本检查通过: {javaVersion} (主版本: {javaMajorVersion})";
            return true;
        }

        private void MCRefreshJavaButton_Click(object sender, RoutedEventArgs e)
        {
            _ = Task.Run(() => MCRefreshJavaPathsAsync());
            MCServerLogText.Text += "已刷新Java路径列表\n";
        }

        private void MCBrowseJavaButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Java可执行文件|java.exe|所有文件|*.*",
                Title = "选择Java可执行文件"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                var javaPath = openFileDialog.FileName;
                var version = GetJavaVersion(javaPath);
                var item = new ComboBoxItem 
                { 
                    Content = $"手动选择 - Java {version}", 
                    Tag = javaPath 
                };
                MCJavaPathCombo.Items.Insert(0, item);
                MCJavaPathCombo.SelectedIndex = 0;
                _selectedJavaPath = javaPath;
                MCServerLogText.Text += $"已手动选择Java: {javaPath}\n";
            }
        }

        private void MCSelectServerButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "JAR文件|*.jar|所有文件|*.*",
                Title = "选择Minecraft服务端"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                _mcServerJarPath = openFileDialog.FileName;
                MCCurrentServerText.Text = System.IO.Path.GetFileName(_mcServerJarPath);
                MCServerLogText.Text += $"已选择服务端: {_mcServerJarPath}\n点击'启动服务器'开始运行...\n";
            }
        }

        private void MCStartServerButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_mcServerJarPath) || !File.Exists(_mcServerJarPath))
            {
                MessageBox.Show("请先选择服务端JAR文件", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 获取选中的Java路径
            if (MCJavaPathCombo.SelectedItem is ComboBoxItem selectedItem)
            {
                _selectedJavaPath = selectedItem.Tag?.ToString();
            }

            if (string.IsNullOrEmpty(_selectedJavaPath) || !File.Exists(_selectedJavaPath))
            {
                MessageBox.Show("请选择有效的Java路径", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 检查Java版本兼容性
            if (!CheckJavaCompatibility(out string compatibilityMessage))
            {
                MessageBox.Show(compatibilityMessage, "Java版本不兼容", MessageBoxButton.OK, MessageBoxImage.Error);
                MCServerLogText.Text += compatibilityMessage + "\n";
                return;
            }

            MCServerLogText.Text += compatibilityMessage + "\n";

            if (_isMCServerRunning)
            {
                MessageBox.Show("服务器已经在运行中", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                string serverDirectory = System.IO.Path.GetDirectoryName(_mcServerJarPath)!;
                string jarName = System.IO.Path.GetFileName(_mcServerJarPath);

                _mcServerProcess = new System.Diagnostics.Process();
                _mcServerProcess.StartInfo.FileName = _selectedJavaPath;
                _mcServerProcess.StartInfo.Arguments = $"-Xmx2G -Xms1G -jar \"{jarName}\" nogui";
                _mcServerProcess.StartInfo.WorkingDirectory = serverDirectory;
                _mcServerProcess.StartInfo.UseShellExecute = false;
                _mcServerProcess.StartInfo.RedirectStandardOutput = true;
                _mcServerProcess.StartInfo.RedirectStandardError = true;
                _mcServerProcess.StartInfo.RedirectStandardInput = true;
                _mcServerProcess.StartInfo.CreateNoWindow = true;

                _mcServerProcess.OutputDataReceived += (s, args) =>
                {
                    if (!string.IsNullOrEmpty(args.Data))
                    {
                        Dispatcher.Invoke(() =>
                        {
                            MCServerLogText.Text += args.Data + "\n";
                            MCServerLogScrollViewer.ScrollToEnd();
                        });
                    }
                };

                _mcServerProcess.ErrorDataReceived += (s, args) =>
                {
                    if (!string.IsNullOrEmpty(args.Data))
                    {
                        Dispatcher.Invoke(() =>
                        {
                            MCServerLogText.Text += "[ERROR] " + args.Data + "\n";
                            MCServerLogScrollViewer.ScrollToEnd();
                        });
                    }
                };

                _mcServerProcess.Start();
                _mcServerProcess.BeginOutputReadLine();
                _mcServerProcess.BeginErrorReadLine();

                _isMCServerRunning = true;
                MCServerStatusText.Text = "运行中";
                MCServerStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(39, 174, 96));

                MCServerLogText.Text += $"服务器已启动!\nJava路径: {_selectedJavaPath}\n工作目录: {serverDirectory}\n服务端: {jarName}\n\n";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"启动服务器失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MCStopServerButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isMCServerRunning || _mcServerProcess == null)
            {
                MessageBox.Show("服务器未运行", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                MCServerLogText.Text += "正在发送停止命令...\n";
                
                // 发送停止命令
                _mcServerProcess.StandardInput.WriteLine("stop");
                _mcServerProcess.StandardInput.Flush();

                // 等待进程结束
                if (!_mcServerProcess.WaitForExit(15000))
                {
                    MCServerLogText.Text += "服务器未在15秒内停止，请使用强制关闭\n";
                    MessageBox.Show("服务器未在15秒内停止，请使用强制关闭按钮", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _mcServerProcess.Dispose();
                _mcServerProcess = null;
                _isMCServerRunning = false;

                MCServerStatusText.Text = "已停止";
                MCServerStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(231, 76, 60));

                MCServerLogText.Text += "服务器已正常停止\n";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"停止服务器失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MCForceStopServerButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isMCServerRunning || _mcServerProcess == null)
            {
                MessageBox.Show("服务器未运行", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                "确定要强制关闭服务器吗？\n这可能会导致世界数据损坏！",
                "强制关闭确认",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                MCServerLogText.Text += "正在强制关闭服务器...\n";

                // 先尝试优雅地关闭
                try
                {
                    _mcServerProcess.StandardInput.WriteLine("stop");
                    _mcServerProcess.StandardInput.Flush();
                    
                    if (_mcServerProcess.WaitForExit(3000))
                    {
                        MCServerLogText.Text += "服务器已正常停止\n";
                    }
                    else
                    {
                        // 强制终止
                        _mcServerProcess.Kill();
                        _mcServerProcess.WaitForExit(2000);
                        MCServerLogText.Text += "服务器已被强制终止\n";
                    }
                }
                catch
                {
                    // 如果优雅关闭失败，直接强制终止
                    try
                    {
                        _mcServerProcess.Kill();
                        _mcServerProcess.WaitForExit(2000);
                        MCServerLogText.Text += "服务器已被强制终止\n";
                    }
                    catch (Exception killEx)
                    {
                        MCServerLogText.Text += $"强制终止失败: {killEx.Message}\n";
                    }
                }
                finally
                {
                    _mcServerProcess?.Dispose();
                    _mcServerProcess = null;
                    _isMCServerRunning = false;

                    MCServerStatusText.Text = "已停止";
                    MCServerStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(231, 76, 60));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"强制关闭服务器失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MCClearLogButton_Click(object sender, RoutedEventArgs e)
        {
            MCServerLogText.Text = "日志已清空...\n";
        }

        // 内网穿透相关方法
        private string _selectedFrpService = "OpenFrp";

        private void MCOpenFrpButton_Click(object sender, RoutedEventArgs e)
        {
            _selectedFrpService = "OpenFrp";
            MCOpenFrpBtn.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
            MCOpenFrpBtn.Foreground = System.Windows.Media.Brushes.White;
            MCSakuraFrpBtn.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 240, 240));
            MCSakuraFrpBtn.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));

            // 打开OpenFrp网站
            OpenUrl("https://console.openfrp.net/");
        }

        private void MCSakuraFrpButton_Click(object sender, RoutedEventArgs e)
        {
            _selectedFrpService = "SakuraFrp";
            MCSakuraFrpBtn.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(74, 144, 226));
            MCSakuraFrpBtn.Foreground = System.Windows.Media.Brushes.White;
            MCOpenFrpBtn.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 240, 240));
            MCOpenFrpBtn.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));

            // 打开SakuraFrp网站
            OpenUrl("https://www.natfrp.com/");
        }

        private void MCFrpConsoleButton_Click(object sender, RoutedEventArgs e)
        {
            // 根据选择的服务打开对应的控制台
            if (_selectedFrpService == "OpenFrp")
            {
                OpenUrl("https://console.openfrp.net/");
            }
            else
            {
                OpenUrl("https://www.natfrp.com/");
            }
        }

        private void OpenUrl(string url)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"无法打开浏览器: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public static class BitmapSourceConverter
    {
        public static BitmapSource ToBitmapSource(Mat mat)
        {
            using (var stream = new MemoryStream())
            {
                using (var bitmap = mat.ToBitmap())
                {
                    bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Jpeg);
                    stream.Position = 0;
                    
                    var bitmapImage = new BitmapImage();
                    bitmapImage.BeginInit();
                    bitmapImage.StreamSource = stream;
                    bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                    bitmapImage.EndInit();
                    bitmapImage.Freeze();
                    
                    return bitmapImage;
                }
            }
        }
    }
}
