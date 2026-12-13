using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ShotTracker.Models;
using ShotTracker.Services;

namespace ShotTracker.Views
{
    /// <summary>
    /// Окно статистики игрока: тепловая карта, проценты по зонам,
    /// сводные показатели и график прогресса по тренировкам.
    /// </summary>
    public partial class StatisticsWindow : Window
    {
        /// <summary>Минимум бросков в зоне, чтобы считать её лучшей/худшей.</summary>
        private const int MinAttemptsForZone = 5;

        private const string AllSessionsOption = "Все тренировки";

        private readonly List<TrainingSession> _sessions;

        /// <summary>
        /// Создаёт окно статистики.
        /// </summary>
        /// <param name="player">Игрок.</param>
        /// <param name="sessions">Тренировки игрока.</param>
        public StatisticsWindow(Player player, List<TrainingSession> sessions)
        {
            InitializeComponent();
            _sessions = sessions.OrderBy(session => session.Date).ToList();

            Title = $"Статистика — {player.Name}";
            HeaderTitleText.Text = $"Статистика: {player.Name}";
            HeaderSubtitleText.Text = $"#{player.Number}  ·  {player.Position.ToRussian()}  ·  тренировок: {_sessions.Count}";

            var options = new List<object> { AllSessionsOption };
            options.AddRange(_sessions.OrderByDescending(session => session.Date));
            PeriodBox.ItemsSource = options;
            PeriodBox.SelectedIndex = 0;

            DrawProgressChart();
        }

        private void PeriodBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            List<Shot> shots;
            if (PeriodBox.SelectedItem is TrainingSession session)
            {
                shots = session.Shots.ToList();
            }
            else
            {
                shots = _sessions.SelectMany(s => s.Shots).ToList();
            }

            ShowStatistics(shots);
        }

        /// <summary>
        /// Показывает всю статистику для выбранного набора бросков.
        /// </summary>
        private void ShowStatistics(List<Shot> shots)
        {
            Dictionary<CourtZone, ShotCounter> zoneStats = ShotStatistics.GetZoneStats(shots);
            CourtDrawer.DrawZoneHeatMap(HeatCanvas, zoneStats);

            ZonesList.ItemsSource = zoneStats
                .Select(pair => new
                {
                    Zone = pair.Key.ToRussian(),
                    Detail = $"{pair.Value.Made} из {pair.Value.Attempts}",
                    pair.Value.Percentage,
                    PercentText = pair.Value.Attempts == 0 ? "—" : $"{pair.Value.Percentage:F0}%"
                })
                .ToList();

            CourtZone? best = ShotStatistics.GetBestZone(zoneStats, MinAttemptsForZone);
            CourtZone? worst = ShotStatistics.GetWorstZone(zoneStats, MinAttemptsForZone);

            ShotsValue.Text = shots.Count.ToString();
            PercentValue.Text = $"{ShotStatistics.Percentage(shots):F1}%";
            EfgValue.Text = $"{ShotStatistics.EffectiveFieldGoalPercentage(shots):F1}%";
            PointsValue.Text = shots.Sum(shot => shot.GetScoredPoints()).ToString();

            BestZoneText.Text = best.HasValue
                ? $"{best.Value.ToRussian()} — {zoneStats[best.Value].Percentage:F0}%"
                : $"Мало данных (нужно от {MinAttemptsForZone} бросков в зоне)";
            WorstZoneText.Text = worst.HasValue
                ? $"{worst.Value.ToRussian()} — {zoneStats[worst.Value].Percentage:F0}%"
                : $"Мало данных (нужно от {MinAttemptsForZone} бросков в зоне)";
        }

        /// <summary>
        /// Рисует столбчатую диаграмму: процент попаданий на каждой тренировке
        /// (последние 10 тренировок, где были броски).
        /// </summary>
        private void DrawProgressChart()
        {
            ProgressCanvas.Children.Clear();

            List<TrainingSession> sessions = _sessions
                .Where(session => session.Attempts > 0)
                .Skip(Math.Max(0, _sessions.Count(session => session.Attempts > 0) - 10))
                .ToList();

            if (sessions.Count == 0)
            {
                return;
            }

            double chartWidth = ProgressCanvas.Width;
            double chartHeight = ProgressCanvas.Height;
            const double topPadding = 18;
            const double bottomPadding = 20;
            double plotHeight = chartHeight - topPadding - bottomPadding;
            double slotWidth = chartWidth / sessions.Count;
            double barWidth = Math.Min(30, slotWidth * 0.6);

            double fiftyY = topPadding + plotHeight * 0.5;
            ProgressCanvas.Children.Add(new Line
            {
                X1 = 0, Y1 = fiftyY, X2 = chartWidth, Y2 = fiftyY,
                Stroke = Brushes.LightGray, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }
            });

            for (int i = 0; i < sessions.Count; i++)
            {
                double percentage = sessions[i].Percentage;
                double barHeight = plotHeight * percentage / 100;
                double x = i * slotWidth + (slotWidth - barWidth) / 2;
                double y = topPadding + plotHeight - barHeight;

                var bar = new Rectangle
                {
                    Width = barWidth,
                    Height = barHeight,
                    Fill = (Brush)FindResource("AccentBrush"),
                    RadiusX = 4,
                    RadiusY = 4
                };
                Canvas.SetLeft(bar, x);
                Canvas.SetTop(bar, y);
                ProgressCanvas.Children.Add(bar);

                AddChartLabel($"{percentage:F0}%", i * slotWidth, y - 16, slotWidth);
                AddChartLabel(sessions[i].Date.ToString("dd.MM"), i * slotWidth, chartHeight - bottomPadding + 3, slotWidth);
            }
        }

        private void AddChartLabel(string text, double left, double top, double width)
        {
            var label = new TextBlock
            {
                Text = text,
                Width = width,
                TextAlignment = TextAlignment.Center,
                FontSize = 11,
                Foreground = (Brush)FindResource("MutedTextBrush")
            };
            Canvas.SetLeft(label, left);
            Canvas.SetTop(label, top);
            ProgressCanvas.Children.Add(label);
        }
    }
}
