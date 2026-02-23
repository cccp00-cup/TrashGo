using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TrashGo
{
    public partial class PasswordGeneratorPage : UserControl
    {
        private List<string> _passwordHistory = new List<string>();
        private const int MaxHistoryCount = 10;
        private bool _isInitialized = false;

        public PasswordGeneratorPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_isInitialized) return;
            
            try
            {
                // 安全地初始化UI状态
                SafeInitializeControls();
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化密码生成器时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SafeInitializeControls()
        {
            // 安全设置密码模式
            if (PasswordModeCombo != null && PasswordModeCombo.Items.Count > 0)
            {
                PasswordModeCombo.SelectedIndex = 0;
            }
        }

        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!_isInitialized)
                {
                    MessageBox.Show("页面尚未完全初始化，请稍后再试。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var mode = GetSelectedPasswordMode();
                int length = GetPasswordLength();
                
                bool includeUpper = IncludeUppercaseCheck?.IsChecked ?? false;
                bool includeLower = IncludeLowercaseCheck?.IsChecked ?? false;
                bool includeDigits = IncludeDigitsCheck?.IsChecked ?? false;
                bool includeSpecial = IncludeSpecialCheck?.IsChecked ?? false;
                bool excludeAmbiguous = ExcludeAmbiguousCheck?.IsChecked ?? false;

                string password = PasswordGenerator.GeneratePassword(
                    mode, length, includeUpper, includeLower, includeDigits, includeSpecial, excludeAmbiguous
                );

                if (GeneratedPasswordTextBox != null)
                {
                    GeneratedPasswordTextBox.Text = password;
                }
                
                AddToHistory(password);
                AnalyzePasswordStrength(password);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"生成密码时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CopyPasswordButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (GeneratedPasswordTextBox != null)
                {
                    string password = GeneratedPasswordTextBox.Text;
                    if (!string.IsNullOrEmpty(password) && password != "点击生成按钮创建密码")
                    {
                        Clipboard.SetText(password);
                        MessageBox.Show("密码已复制到剪贴板！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"复制密码时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            _passwordHistory.Clear();
            UpdateHistoryDisplay();
        }

        private void PasswordModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            
            try
            {
                UpdateCharacterOptionsVisibility();
                UpdateLengthSliderForMode();
            }
            catch { }
        }

        private void PasswordLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (PasswordLengthText != null && PasswordLengthSlider != null)
            {
                PasswordLengthText.Text = ((int)PasswordLengthSlider.Value).ToString();
            }
        }

        private void CharacterOption_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            
            try
            {
                if (GeneratedPasswordTextBox != null)
                {
                    string password = GeneratedPasswordTextBox.Text;
                    if (!string.IsNullOrEmpty(password) && password != "点击生成按钮创建密码")
                    {
                        AnalyzePasswordStrength(password);
                    }
                }
            }
            catch { }
        }

        private PasswordGenerator.PasswordMode GetSelectedPasswordMode()
        {
            try
            {
                if (PasswordModeCombo?.SelectedItem is ComboBoxItem selectedItem)
                {
                    string? tag = selectedItem.Tag?.ToString();
                    return tag switch
                    {
                        "Random" => PasswordGenerator.PasswordMode.Random,
                        "Memorable" => PasswordGenerator.PasswordMode.Memorable,
                        "Pin" => PasswordGenerator.PasswordMode.Pin,
                        "Passphrase" => PasswordGenerator.PasswordMode.Passphrase,
                        "Pronounceable" => PasswordGenerator.PasswordMode.Pronounceable,
                        _ => PasswordGenerator.PasswordMode.Random
                    };
                }
            }
            catch { }
            return PasswordGenerator.PasswordMode.Random;
        }

        private int GetPasswordLength()
        {
            if (PasswordLengthSlider != null)
            {
                return (int)PasswordLengthSlider.Value;
            }
            return 16;
        }

        private void UpdateCharacterOptionsVisibility()
        {
            try
            {
                var mode = GetSelectedPasswordMode();
                bool isRandomMode = mode == PasswordGenerator.PasswordMode.Random;
                
                if (IncludeUppercaseCheck != null) IncludeUppercaseCheck.IsEnabled = isRandomMode;
                if (IncludeLowercaseCheck != null) IncludeLowercaseCheck.IsEnabled = isRandomMode;
                if (IncludeDigitsCheck != null) IncludeDigitsCheck.IsEnabled = isRandomMode;
                if (IncludeSpecialCheck != null) IncludeSpecialCheck.IsEnabled = isRandomMode;
                if (ExcludeAmbiguousCheck != null) ExcludeAmbiguousCheck.IsEnabled = isRandomMode;
                
                double opacity = isRandomMode ? 1.0 : 0.5;
                if (IncludeUppercaseCheck != null) IncludeUppercaseCheck.Opacity = opacity;
                if (IncludeLowercaseCheck != null) IncludeLowercaseCheck.Opacity = opacity;
                if (IncludeDigitsCheck != null) IncludeDigitsCheck.Opacity = opacity;
                if (IncludeSpecialCheck != null) IncludeSpecialCheck.Opacity = opacity;
                if (ExcludeAmbiguousCheck != null) ExcludeAmbiguousCheck.Opacity = opacity;
            }
            catch { }
        }

        private void UpdateLengthSliderForMode()
        {
            try
            {
                if (PasswordLengthSlider == null) return;
                
                var mode = GetSelectedPasswordMode();
                
                switch (mode)
                {
                    case PasswordGenerator.PasswordMode.Pin:
                        PasswordLengthSlider.Minimum = 4;
                        PasswordLengthSlider.Maximum = 12;
                        PasswordLengthSlider.Value = 6;
                        break;
                    case PasswordGenerator.PasswordMode.Memorable:
                        PasswordLengthSlider.Minimum = 2;
                        PasswordLengthSlider.Maximum = 6;
                        PasswordLengthSlider.Value = 3;
                        break;
                    case PasswordGenerator.PasswordMode.Passphrase:
                        PasswordLengthSlider.Minimum = 3;
                        PasswordLengthSlider.Maximum = 10;
                        PasswordLengthSlider.Value = 5;
                        break;
                    default:
                        PasswordLengthSlider.Minimum = 4;
                        PasswordLengthSlider.Maximum = 64;
                        PasswordLengthSlider.Value = 16;
                        break;
                }
            }
            catch { }
        }

        private void AnalyzePasswordStrength(string password)
        {
            try
            {
                double entropy = PasswordGenerator.CalculateEntropy(password);
                var strengthLevel = PasswordGenerator.GetStrengthLevel(entropy);
                string strengthDescription = PasswordGenerator.GetStrengthDescription(strengthLevel);
                string strengthColor = PasswordGenerator.GetStrengthColor(strengthLevel);
                string crackTime = PasswordGenerator.EstimateCrackTime(entropy);

                if (StrengthProgressBar != null)
                {
                    StrengthProgressBar.Value = Math.Min(entropy, 128);
                    StrengthProgressBar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(strengthColor));
                }
                
                if (StrengthText != null) StrengthText.Text = strengthDescription;
                if (EntropyText != null) EntropyText.Text = $"{entropy:F1} bits";
                if (CrackTimeText != null)
                {
                    CrackTimeText.Text = crackTime;
                    CrackTimeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(strengthColor));
                }

                UpdateCharacterStats(password);
                UpdateSuggestions(password, strengthLevel);
            }
            catch { }
        }

        private void UpdateCharacterStats(string password)
        {
            try
            {
                int lowercase = password.Count(char.IsLower);
                int uppercase = password.Count(char.IsUpper);
                int digits = password.Count(char.IsDigit);
                int special = password.Count(c => !char.IsLetterOrDigit(c));

                if (LowercaseCountText != null) LowercaseCountText.Text = $"小写: {lowercase}";
                if (UppercaseCountText != null) UppercaseCountText.Text = $"大写: {uppercase}";
                if (DigitCountText != null) DigitCountText.Text = $"数字: {digits}";
                if (SpecialCountText != null) SpecialCountText.Text = $"特殊: {special}";
            }
            catch { }
        }

        private void UpdateSuggestions(string password, PasswordGenerator.StrengthLevel level)
        {
            try
            {
                var (isValid, suggestions) = PasswordGenerator.ValidatePassword(password);
                
                string suggestionText = string.Join("\n", suggestions.Select(s => $"• {s}"));
                
                if (level <= PasswordGenerator.StrengthLevel.Weak)
                {
                    suggestionText += "\n• 建议使用更长的密码以提高安全性";
                }
                
                if (level >= PasswordGenerator.StrengthLevel.Strong)
                {
                    suggestionText = "✅ 密码强度优秀！\n" + suggestionText;
                }

                if (SuggestionsText != null) SuggestionsText.Text = suggestionText;
            }
            catch { }
        }

        private void AddToHistory(string password)
        {
            try
            {
                _passwordHistory.Insert(0, password);
                
                if (_passwordHistory.Count > MaxHistoryCount)
                {
                    _passwordHistory.RemoveAt(_passwordHistory.Count - 1);
                }
                
                UpdateHistoryDisplay();
            }
            catch { }
        }

        private void UpdateHistoryDisplay()
        {
            try
            {
                if (PasswordHistoryPanel == null) return;
                
                PasswordHistoryPanel.Children.Clear();
                
                if (_passwordHistory.Count == 0)
                {
                    PasswordHistoryPanel.Children.Add(new TextBlock
                    {
                        Text = "暂无历史记录",
                        Foreground = new SolidColorBrush(Colors.Gray),
                        FontSize = 12,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 40, 0, 0)
                    });
                    return;
                }
                
                foreach (var password in _passwordHistory)
                {
                    var historyItem = new Border
                    {
                        Background = new SolidColorBrush(Colors.White),
                        CornerRadius = new CornerRadius(4),
                        BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E0E0E0")),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(8),
                        Margin = new Thickness(0, 0, 0, 5)
                    };
                    
                    var grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    
                    var passwordText = new TextBlock
                    {
                        Text = password,
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 11,
                        Foreground = new SolidColorBrush(Colors.Black),
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    Grid.SetColumn(passwordText, 0);
                    
                    var copyBtn = new Button
                    {
                        Content = "复制",
                        Width = 50,
                        Height = 22,
                        FontSize = 10,
                        Margin = new Thickness(5, 0, 0, 0)
                    };
                    
                    try
                    {
                        var style = FindResource("SecondaryButton") as Style;
                        if (style != null) copyBtn.Style = style;
                    }
                    catch { }
                    
                    string pwd = password;
                    copyBtn.Click += (s, e) =>
                    {
                        try
                        {
                            Clipboard.SetText(pwd);
                            MessageBox.Show("已复制到剪贴板！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch { }
                    };
                    Grid.SetColumn(copyBtn, 1);
                    
                    grid.Children.Add(passwordText);
                    grid.Children.Add(copyBtn);
                    historyItem.Child = grid;
                    
                    PasswordHistoryPanel.Children.Add(historyItem);
                }
            }
            catch { }
        }
    }
}
