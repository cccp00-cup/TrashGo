using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TrashGo
{
    public partial class FuturePredictionPage : UserControl
    {
        private List<FuturePredictor.PredictionResult> _predictionHistory = new List<FuturePredictor.PredictionResult>();
        private const int MaxHistoryCount = 10;
        private bool _isInitialized = false;

        public FuturePredictionPage()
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
                if (PredictionTypeCombo != null && PredictionTypeCombo.Items.Count > 0)
                {
                    PredictionTypeCombo.SelectedIndex = 0;
                }
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化未来推演器时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PredictButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!_isInitialized)
                {
                    MessageBox.Show("页面尚未完全初始化，请稍后再试。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var type = GetSelectedPredictionType();
                string? question = QuestionTextBox?.Text;
                
                var result = FuturePredictor.Predict(type, question);
                
                DisplayResult(result);
                AddToHistory(result);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"推演未来时出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private FuturePredictor.PredictionType GetSelectedPredictionType()
        {
            try
            {
                if (PredictionTypeCombo?.SelectedItem is ComboBoxItem selectedItem)
                {
                    string? tag = selectedItem.Tag?.ToString();
                    return tag switch
                    {
                        "DailyFortune" => FuturePredictor.PredictionType.DailyFortune,
                        "CareerPath" => FuturePredictor.PredictionType.CareerPath,
                        "LoveOutlook" => FuturePredictor.PredictionType.LoveOutlook,
                        "WealthTrend" => FuturePredictor.PredictionType.WealthTrend,
                        "LifeDecision" => FuturePredictor.PredictionType.LifeDecision,
                        "QuantumRandom" => FuturePredictor.PredictionType.QuantumRandom,
                        "IChing" => FuturePredictor.PredictionType.IChing,
                        "Tarot" => FuturePredictor.PredictionType.Tarot,
                        "Astrology" => FuturePredictor.PredictionType.Astrology,
                        "ChaosTheory" => FuturePredictor.PredictionType.ChaosTheory,
                        _ => FuturePredictor.PredictionType.DailyFortune
                    };
                }
            }
            catch { }
            return FuturePredictor.PredictionType.DailyFortune;
        }

        private void DisplayResult(FuturePredictor.PredictionResult result)
        {
            try
            {
                if (ResultTitle != null) ResultTitle.Text = result.Title;
                if (FortuneSymbol != null) FortuneSymbol.Text = result.Symbol;
                if (FortuneLevelText != null) FortuneLevelText.Text = result.LevelDescription;
                if (TimeFrameText != null) TimeFrameText.Text = result.TimeFrame;
                if (PredictionContent != null) PredictionContent.Text = result.Content;
                
                if (ProbabilityBar != null)
                {
                    ProbabilityBar.Value = result.Probability;
                    ProbabilityBar.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(result.Color));
                }
                
                if (ProbabilityText != null) ProbabilityText.Text = $"{result.Probability:F1}%";
                
                if (AdviceText != null)
                {
                    AdviceText.Text = result.Advice.Count > 0 
                        ? string.Join("\n", result.Advice.Select(a => $"• {a}"))
                        : "暂无建议";
                }
                
                if (WarningText != null)
                {
                    WarningText.Text = result.Warnings.Count > 0
                        ? string.Join("\n", result.Warnings.Select(w => $"• {w}"))
                        : "暂无注意事项";
                }
            }
            catch { }
        }

        private void AddToHistory(FuturePredictor.PredictionResult result)
        {
            try
            {
                _predictionHistory.Insert(0, result);
                
                if (_predictionHistory.Count > MaxHistoryCount)
                {
                    _predictionHistory.RemoveAt(_predictionHistory.Count - 1);
                }
                
                UpdateHistoryDisplay();
            }
            catch { }
        }

        private void UpdateHistoryDisplay()
        {
            try
            {
                if (PredictionHistoryPanel == null) return;
                
                PredictionHistoryPanel.Children.Clear();
                
                if (_predictionHistory.Count == 0)
                {
                    PredictionHistoryPanel.Children.Add(new TextBlock
                    {
                        Text = "暂无推演记录",
                        Foreground = new SolidColorBrush(Colors.Gray),
                        FontSize = 12,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 50, 0, 0)
                    });
                    return;
                }
                
                foreach (var result in _predictionHistory)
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
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    
                    var symbolText = new TextBlock
                    {
                        Text = result.Symbol,
                        FontSize = 16,
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(symbolText, 0);
                    
                    var contentStack = new StackPanel();
                    var titleText = new TextBlock
                    {
                        Text = result.Title,
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Colors.Black),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    var levelText = new TextBlock
                    {
                        Text = result.LevelDescription,
                        FontSize = 10,
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(result.Color))
                    };
                    contentStack.Children.Add(titleText);
                    contentStack.Children.Add(levelText);
                    Grid.SetColumn(contentStack, 1);
                    
                    grid.Children.Add(symbolText);
                    grid.Children.Add(contentStack);
                    historyItem.Child = grid;
                    
                    PredictionHistoryPanel.Children.Add(historyItem);
                }
            }
            catch { }
        }
    }
}
