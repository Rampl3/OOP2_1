using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ShotTracker.Models;
using ShotTracker.Services;

namespace ShotTracker.Views
{
    /// <summary>
    /// Окно сравнения двух игроков: две тепловые карты (или карта разницы),
    /// сводные показатели и проценты по всем зонам площадки.
    /// Само сравнение считает класс PlayerComparison, окно только показывает результат.
    /// </summary>
    public partial class ComparisonWindow : Window
    {
        private readonly DataService _data;

        /// <summary>Ячейки со значениями в таблице «Сводка» — удаляются при каждом обновлении.</summary>
        private readonly List<UIElement> _summaryCells = new List<UIElement>();

        /// <summary>Пока окно заполняет списки, пересчитывать сравнение не нужно.</summary>
        private bool _isLoading = true;

        /// <summary>Текущее сравнение (null, если сравнить нельзя).</summary>
        private PlayerComparison _comparison;

        /// <summary>
        /// Создаёт окно сравнения.
        /// </summary>
        /// <param name="data">Сервис данных.</param>
        /// <param name="selected">Игрок, выбранный в главном окне (станет первым); может быть null.</param>
        public ComparisonWindow(DataService data, Player selected)
        {
            InitializeComponent();
            _data = data;

            List<Player> players = data.Players.GetAll().OrderBy(player => player.Name).ToList();
            FirstPlayerBox.ItemsSource = players;
            SecondPlayerBox.ItemsSource = players;

            Player first = players.FirstOrDefault(player => selected != null && player.Id == selected.Id)
                ?? players.FirstOrDefault();
            FirstPlayerBox.SelectedItem = first;
            SecondPlayerBox.SelectedItem = players.FirstOrDefault(player => player != first);

            PeriodBox.ItemsSource = new[]
            {
                new { Text = "Всё время", Days = 0 },
                new { Text = "Последние 30 дней", Days = 30 },
                new { Text = "Последние 7 дней", Days = 7 }
            };
            PeriodBox.SelectedIndex = 0;

            _isLoading = false;
            RefreshComparison();
        }

        private void Selection_Changed(object sender, SelectionChangedEventArgs e)
        {
            RefreshComparison();
        }

        private void MapMode_Checked(object sender, RoutedEventArgs e)
        {
            if (_comparison != null)
            {
                ShowMaps();
            }
        }

        /// <summary>
        /// Пересчитывает сравнение для выбранных игроков и периода и обновляет всё окно.
        /// </summary>
        private void RefreshComparison()
        {
            if (_isLoading)
            {
                return;
            }

            var first = FirstPlayerBox.SelectedItem as Player;
            var second = SecondPlayerBox.SelectedItem as Player;
            if (first == null || second == null)
            {
                return;
            }

            DateTime? since = null;
            int days = (int)PeriodBox.SelectedValue;
            if (days > 0)
            {
                since = DateTime.Today.AddDays(-days);
            }

            try
            {
                _comparison = new PlayerComparison(
                    first, _data.GetShotsOf(first, since),
                    second, _data.GetShotsOf(second, since));
            }
            catch (ArgumentException ex)
            {
                _comparison = null;
                MessageText.Text = ex.Message;
                MessageText.Visibility = Visibility.Visible;
                ComparisonPanel.Visibility = Visibility.Collapsed;
                return;
            }

            MessageText.Visibility = Visibility.Collapsed;
            ComparisonPanel.Visibility = Visibility.Visible;

            ShowMaps();
            ShowSummary();
            ShowZones();
        }

        /// <summary>
        /// Рисует карты в зависимости от режима: две тепловые карты или одна карта разницы с легендой.
        /// </summary>
        private void ShowMaps()
        {
            PlayerShotSummary firstSummary = _comparison.FirstSummary;
            PlayerShotSummary secondSummary = _comparison.SecondSummary;

            if (DifferenceModeRadio.IsChecked == true)
            {
                FirstTitleDot.Visibility = Visibility.Collapsed;
                FirstTitleText.Text = "Карта разницы";
                CourtDrawer.DrawZoneDifferenceMap(FirstCanvas, _comparison.Zones);
                CourtDrawer.UseSmoothScaling(FirstCanvas);
                FirstEmptyBorder.Visibility = firstSummary.Attempts == 0 || secondSummary.Attempts == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;

                SecondTitleDot.Visibility = Visibility.Collapsed;
                SecondTitleText.Text = "Как читать карту";
                SecondMapPanel.Visibility = Visibility.Collapsed;
                LegendPanel.Visibility = Visibility.Visible;
                LegendFirstText.Text = $"{_comparison.First.Name} лучше";
                LegendSecondText.Text = $"{_comparison.Second.Name} лучше";
                return;
            }

            FirstTitleDot.Visibility = Visibility.Visible;
            FirstTitleText.Text = _comparison.First.ToString();
            CourtDrawer.DrawZoneHeatMap(FirstCanvas, firstSummary.ZoneStats);
            CourtDrawer.UseSmoothScaling(FirstCanvas);
            FirstEmptyBorder.Visibility = firstSummary.Attempts == 0 ? Visibility.Visible : Visibility.Collapsed;

            SecondTitleDot.Visibility = Visibility.Visible;
            SecondTitleText.Text = _comparison.Second.ToString();
            SecondMapPanel.Visibility = Visibility.Visible;
            LegendPanel.Visibility = Visibility.Collapsed;
            CourtDrawer.DrawZoneHeatMap(SecondCanvas, secondSummary.ZoneStats);
            CourtDrawer.UseSmoothScaling(SecondCanvas);
            SecondEmptyBorder.Visibility = secondSummary.Attempts == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Заполняет карточку «Сводка»: 5 показателей, число зон, где каждый сильнее,
        /// и три самых больших различия.
        /// </summary>
        private void ShowSummary()
        {
            PlayerShotSummary first = _comparison.FirstSummary;
            PlayerShotSummary second = _comparison.SecondSummary;

            foreach (UIElement cell in _summaryCells)
            {
                SummaryGrid.Children.Remove(cell);
            }

            _summaryCells.Clear();

            AddSummaryRow(1, first.Attempts, second.Attempts, "F0", "");
            AddSummaryRow(2, first.Percentage, second.Percentage, "F1", "%");
            AddSummaryRow(3, first.EffectiveFieldGoalPercentage, second.EffectiveFieldGoalPercentage, "F1", "%");
            AddSummaryRow(4, first.Points, second.Points, "F0", "");
            AddSummaryRow(5, first.PointsPerShot, second.PointsPerShot, "F2", "");

            string firstName = _comparison.First.Name;
            string secondName = _comparison.Second.Name;
            ZonesCountText.Text = $"{firstName} сильнее {ZonesText(_comparison.CountZonesWhereFirstIsBetter())}, "
                + $"{secondName} — {ZonesText(_comparison.CountZonesWhereSecondIsBetter())}";

            List<string> lines = _comparison.GetBiggestDifferences(3)
                .Select(zone => zone.Difference > 0
                    ? $"{zone.Zone.ToRussian()} — {firstName} лучше на {zone.Difference.Value:F0} п.п."
                    : $"{zone.Zone.ToRussian()} — {secondName} лучше на {-zone.Difference.Value:F0} п.п.")
                .ToList();

            if (lines.Count == 0)
            {
                lines.Add($"Мало данных: нужно от {PlayerComparison.MinAttempts} бросков в зоне у каждого игрока.");
            }

            BiggestDifferencesList.ItemsSource = lines;
        }

        /// <summary>
        /// Добавляет в таблицу «Сводка» строку: два значения и значок между ними.
        /// Лучшее значение выделяется жирным и цветом своего игрока,
        /// значок ◀ / ▶ показывает в сторону того, у кого больше.
        /// </summary>
        /// <param name="row">Номер строки в таблице.</param>
        /// <param name="firstValue">Значение первого игрока.</param>
        /// <param name="secondValue">Значение второго игрока.</param>
        /// <param name="format">Формат числа, например "F1".</param>
        /// <param name="suffix">Что дописать после числа, например "%".</param>
        private void AddSummaryRow(int row, double firstValue, double secondValue, string format, string suffix)
        {
            string firstText = firstValue.ToString(format) + suffix;
            string secondText = secondValue.ToString(format) + suffix;
            bool firstIsBetter = firstText != secondText && firstValue > secondValue;
            bool secondIsBetter = firstText != secondText && secondValue > firstValue;

            string mark = "=";
            if (firstIsBetter)
            {
                mark = "◀";
            }
            else if (secondIsBetter)
            {
                mark = "▶";
            }

            AddSummaryCell(row, 1, firstText, firstIsBetter, (Brush)FindResource("AccentBrush"));
            AddSummaryCell(row, 2, mark, false, (Brush)FindResource("MutedTextBrush"));
            AddSummaryCell(row, 3, secondText, secondIsBetter, (Brush)FindResource("SecondPlayerBrush"));
        }

        /// <summary>
        /// Добавляет одну ячейку в таблицу «Сводка».
        /// </summary>
        private void AddSummaryCell(int row, int column, string text, bool isBetter, Brush betterBrush)
        {
            var cell = new TextBlock
            {
                Text = text,
                FontSize = 14,
                HorizontalAlignment = column == 2 ? HorizontalAlignment.Center : HorizontalAlignment.Right,
                FontWeight = isBetter ? FontWeights.Bold : FontWeights.Normal,
                Foreground = isBetter || column == 2 ? betterBrush : (Brush)FindResource("TextBrush")
            };

            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, column);
            SummaryGrid.Children.Add(cell);
            _summaryCells.Add(cell);
        }

        /// <summary>
        /// Заполняет таблицу «По зонам»: 15 строк с процентами обоих игроков и разницей.
        /// </summary>
        private void ShowZones()
        {
            ZonesFirstHeader.Text = _comparison.First.Name;
            ZonesSecondHeader.Text = _comparison.Second.Name;

            var accent = (Brush)FindResource("AccentBrush");
            var blue = (Brush)FindResource("SecondPlayerBrush");
            var muted = (Brush)FindResource("MutedTextBrush");

            ZonesList.ItemsSource = _comparison.Zones
                .Select(zone => new
                {
                    Zone = zone.Zone.ToRussian(),
                    FirstText = FormatCounter(zone.First),
                    FirstPercent = zone.First.Percentage,
                    SecondText = FormatCounter(zone.Second),
                    SecondPercent = zone.Second.Percentage,
                    zone.DifferenceText,
                    DifferenceBrush = zone.Difference >= PlayerComparison.NoticeableDifference
                        ? accent
                        : zone.Difference <= -PlayerComparison.NoticeableDifference ? blue : muted
                })
                .ToList();
        }

        /// <summary>
        /// Текст «62% (13/21)» или «—», если бросков в зоне не было.
        /// </summary>
        private static string FormatCounter(ShotCounter counter)
        {
            return counter.Attempts == 0 ? "—" : $"{counter.Percentage:F0}% ({counter.Made}/{counter.Attempts})";
        }

        /// <summary>
        /// «в 1 зоне», «в 5 зонах», «в 21 зоне» — слово «зона» в нужной форме.
        /// </summary>
        private static string ZonesText(int count)
        {
            bool endsWithOne = count % 10 == 1 && count % 100 != 11;
            return endsWithOne ? $"в {count} зоне" : $"в {count} зонах";
        }
    }
}
