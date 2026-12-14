using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ShotTracker.Exceptions;
using ShotTracker.Models;
using ShotTracker.Services;

namespace ShotTracker.Views
{
    /// <summary>
    /// Главное окно: список игроков слева и их тренировки справа.
    /// Здесь находятся кнопки для всех CRUD-операций.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly DataService _data;

        /// <summary>
        /// Создаёт главное окно.
        /// </summary>
        /// <param name="data">Сервис данных, через который окно работает с игроками и тренировками.</param>
        public MainWindow(DataService data)
        {
            InitializeComponent();
            _data = data;
            UpdateThemeButton();
            RefreshPlayers(null);
        }

        /// <summary>Игрок, выбранный в списке (или null).</summary>
        private Player SelectedPlayer => PlayersList.SelectedItem as Player;

        /// <summary>Тренировка, выбранная в списке (или null).</summary>
        private TrainingSession SelectedSession => SessionsList.SelectedItem as TrainingSession;

        private void AddPlayer_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new PlayerEditWindow(null) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                RunSafely(() => _data.Players.Add(dialog.Result));
                RefreshPlayers(dialog.Result.Id);
            }
        }

        private void EditPlayer_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedPlayer();
        }

        private void PlayersList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            EditSelectedPlayer();
        }

        private void EditSelectedPlayer()
        {
            Player player = SelectedPlayer;
            if (player == null)
            {
                ShowHint("Сначала выберите игрока в списке.");
                return;
            }

            var dialog = new PlayerEditWindow(player) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                RunSafely(() => _data.Players.Update(dialog.Result));
                RefreshPlayers(player.Id);
            }
        }

        private void DeletePlayer_Click(object sender, RoutedEventArgs e)
        {
            Player player = SelectedPlayer;
            if (player == null)
            {
                ShowHint("Сначала выберите игрока в списке.");
                return;
            }

            int sessionCount = _data.GetSessionsOf(player).Count;
            MessageBoxResult answer = MessageBox.Show(
                $"Удалить игрока «{player.Name}» и все его тренировки ({sessionCount})?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (answer == MessageBoxResult.Yes)
            {
                RunSafely(() => _data.DeletePlayer(player));
                RefreshPlayers(null);
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshPlayers(SelectedPlayer?.Id);
        }

        private void PlayersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshSessions();
        }

        private void AddSession_Click(object sender, RoutedEventArgs e)
        {
            Player player = SelectedPlayer;
            if (player == null)
            {
                ShowHint("Сначала выберите игрока, для которого создаётся тренировка.");
                return;
            }

            var dialog = new SessionEditWindow(player.Id, null) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                bool added = RunSafely(() => _data.Sessions.Add(dialog.Result));
                RefreshSessions();

                if (added)
                {
                    OpenCourt(dialog.Result);
                }
            }
        }

        private void EditSession_Click(object sender, RoutedEventArgs e)
        {
            TrainingSession session = SelectedSession;
            if (session == null)
            {
                ShowHint("Сначала выберите тренировку в списке.");
                return;
            }

            var dialog = new SessionEditWindow(session.PlayerId, session) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                RunSafely(() => _data.Sessions.Update(dialog.Result));
                RefreshSessions();
            }
        }

        private void DeleteSession_Click(object sender, RoutedEventArgs e)
        {
            TrainingSession session = SelectedSession;
            if (session == null)
            {
                ShowHint("Сначала выберите тренировку в списке.");
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                $"Удалить тренировку {session} ({session.Attempts} бросков)?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (answer == MessageBoxResult.Yes)
            {
                RunSafely(() => _data.Sessions.Delete(session.Id));
                RefreshSessions();
            }
        }

        private void OpenCourt_Click(object sender, RoutedEventArgs e)
        {
            TrainingSession session = SelectedSession;
            if (session == null)
            {
                ShowHint("Сначала выберите тренировку в списке.");
                return;
            }

            OpenCourt(session);
        }

        private void SessionsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SelectedSession != null)
            {
                OpenCourt(SelectedSession);
            }
        }

        private void Statistics_Click(object sender, RoutedEventArgs e)
        {
            Player player = SelectedPlayer;
            if (player == null)
            {
                ShowHint("Сначала выберите игрока.");
                return;
            }

            List<TrainingSession> sessions = _data.GetSessionsOf(player);
            if (sessions.Sum(session => session.Attempts) == 0)
            {
                ShowHint("У игрока пока нет бросков — статистику считать не по чему.");
                return;
            }

            var window = new StatisticsWindow(player, sessions) { Owner = this };
            window.ShowDialog();
        }

        private void Compare_Click(object sender, RoutedEventArgs e)
        {
            if (_data.Players.GetAll().Count < 2)
            {
                ShowHint("Для сравнения нужно хотя бы два игрока.");
                return;
            }

            var window = new ComparisonWindow(_data, SelectedPlayer) { Owner = this };
            window.ShowDialog();
        }

        /// <summary>
        /// Переключает дневную и ночную тему и запоминает выбор.
        /// </summary>
        private void Theme_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.Toggle();
            UpdateThemeButton();
            RunSafely(() => ThemeManager.Save(_data.DataFolder));
        }

        /// <summary>
        /// Подпись кнопки темы: показывает, на какую тему она переключит.
        /// </summary>
        private void UpdateThemeButton()
        {
            bool isDark = ThemeManager.CurrentTheme == AppTheme.Dark;
            ThemeButton.Content = isDark ? "☼ День" : "☾ Ночь";
            ThemeButton.ToolTip = isDark ? "Включить дневную тему" : "Включить ночную тему";
        }

        private void TacticsBoard_Click(object sender, RoutedEventArgs e)
        {
            var window = new TacticsBoardWindow(_data) { Owner = this };
            window.ShowDialog();
        }

        /// <summary>
        /// Открывает окно с площадкой для отметки бросков.
        /// </summary>
        private void OpenCourt(TrainingSession session)
        {
            var window = new CourtWindow(session, _data.Sessions) { Owner = this };
            window.ShowDialog();
            RefreshSessions();
        }

        /// <summary>
        /// Перезаполняет список игроков с учётом строки поиска.
        /// </summary>
        /// <param name="playerIdToSelect">Какого игрока выделить после обновления.</param>
        private void RefreshPlayers(Guid? playerIdToSelect)
        {
            string filter = SearchBox.Text.Trim();

            List<Player> players = _data.Players.GetAll()
                .Where(player => player.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .OrderBy(player => player.Name)
                .ToList();

            PlayersList.ItemsSource = players;

            if (playerIdToSelect.HasValue)
            {
                PlayersList.SelectedItem = players.FirstOrDefault(player => player.Id == playerIdToSelect.Value);
            }

            RefreshSessions();
        }

        /// <summary>
        /// Перезаполняет таблицу тренировок выбранного игрока и плитки с показателями.
        /// </summary>
        private void RefreshSessions()
        {
            Player player = SelectedPlayer;
            if (player == null)
            {
                SessionsList.ItemsSource = null;
                PlayerNameText.Text = "Выберите игрока";
                PlayerInfoText.Text = string.Empty;
                SessionsCountText.Text = "—";
                ShotsCountText.Text = "—";
                PercentText.Text = "—";
                EfgText.Text = "—";
                EmptyHintText.Text = string.Empty;
                return;
            }

            List<TrainingSession> sessions = _data.GetSessionsOf(player);
            SessionsList.ItemsSource = sessions;

            List<Shot> allShots = sessions.SelectMany(session => session.Shots).ToList();

            PlayerNameText.Text = player.Name;
            PlayerInfoText.Text = $"#{player.Number}  ·  {player.Position.ToRussian()}  ·  {player.HeightCm} см  ·  {player.WeightKg} кг";
            SessionsCountText.Text = sessions.Count.ToString();
            ShotsCountText.Text = allShots.Count.ToString();
            PercentText.Text = allShots.Count == 0 ? "—" : $"{ShotStatistics.Percentage(allShots):F1}%";
            EfgText.Text = allShots.Count == 0 ? "—" : $"{ShotStatistics.EffectiveFieldGoalPercentage(allShots):F1}%";

            EmptyHintText.Text = sessions.Count == 0
                ? "Тренировок пока нет. Нажмите «+ Тренировка», чтобы создать первую."
                : string.Empty;
        }

        /// <summary>
        /// Выполняет действие и показывает понятное сообщение, если возникла ошибка.
        /// Action — это делегат: «кусок кода», переданный в метод как параметр.
        /// </summary>
        /// <returns>true, если действие выполнено без ошибок.</returns>
        private bool RunSafely(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (DataStorageException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Некорректные данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return false;
        }

        private static void ShowHint(string text)
        {
            MessageBox.Show(text, "Подсказка", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
