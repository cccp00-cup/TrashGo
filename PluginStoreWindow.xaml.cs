using System;
using System.Windows;

namespace TrashGo
{
    public partial class PluginStoreWindow : Window
    {
        public PluginStoreWindow()
        {
            InitializeComponent();
        }

        private void PluginSearchButton_Click(object sender, RoutedEventArgs e)
        {
            string searchTerm = PluginSearchBox.Text.Trim();
            if (string.IsNullOrEmpty(searchTerm))
            {
                MessageBox.Show("请输入搜索关键词", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 模拟搜索功能
            MessageBox.Show($"正在搜索: {searchTerm}\n\n（实际使用时应连接到插件服务器进行搜索）", "搜索", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void InstallPluginButton_Click(object sender, RoutedEventArgs e)
        {
            // 获取按钮所在的Border
            var button = sender as System.Windows.Controls.Button;
            if (button != null)
            {
                var grid = button.Parent as System.Windows.Controls.Grid;
                if (grid != null)
                {
                    var stackPanel = grid.Children[1] as System.Windows.Controls.StackPanel;
                    if (stackPanel != null)
                    {
                        var pluginName = (stackPanel.Children[0] as System.Windows.Controls.TextBlock)?.Text ?? "未知插件";

                        var result = MessageBox.Show(
                            $"确定要安装插件 \"{pluginName}\" 吗？\n\n（实际使用时应下载并安装插件）",
                            "安装插件",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (result == MessageBoxResult.Yes)
                        {
                            MessageBox.Show($"插件 \"{pluginName}\" 安装成功！\n\n（实际使用时应执行安装逻辑）", "安装成功", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
        }
    }
}
