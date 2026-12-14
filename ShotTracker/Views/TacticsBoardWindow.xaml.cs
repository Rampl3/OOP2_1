using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ShotTracker.Exceptions;
using ShotTracker.Models;
using ShotTracker.Services;

namespace ShotTracker.Views
{
    /// <summary>
    /// Тактическая доска: список розыгрышей слева, площадка с фишками и стрелками в центре,
    /// инструменты и шаги справа. Розыгрыши общие, к игрокам не привязаны.
    /// </summary>
    public partial class TacticsBoardWindow : Window
    {
        private readonly DataService _data;

        /// <summary>Розыгрыш, открытый на доске (или null).</summary>
        private Play _play;

        /// <summary>Номер показанного шага (с нуля).</summary>
        private int _stepIndex;

        /// <summary>
        /// Создаёт окно тактической доски.
        /// </summary>
        /// <param name="data">Сервис данных (хранилище розыгрышей — data.Plays).</param>
        public TacticsBoardWindow(DataService data)
        {
            InitializeComponent();
            _data = data;
            RefreshPlays(null);
        }

        /// <summary>Розыгрыш, выбранный в списке (или null).</summary>
        private Play SelectedPlay => PlaysList.SelectedItem as Play;

        /// <summary>Показанный шаг (или null, если розыгрыш не выбран).</summary>
        private PlayStep CurrentStep => _play?.Steps[_stepIndex];

        private void AddPlay_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new PlayEditWindow(null) { Owner = this };
            if (dialog.ShowDialog() == true && RunSafely(() => _data.Plays.Add(dialog.Result)))
            {
                RefreshPlays(dialog.Result.Id);
            }
        }

        private void EditPlay_Click(object sender, RoutedEventArgs e)
        {
            Play play = SelectedPlay;
            if (play == null)
            {
                StatusText.Text = "Сначала выберите розыгрыш в списке.";
                return;
            }

            var dialog = new PlayEditWindow(play) { Owner = this };
            if (dialog.ShowDialog() == true && RunSafely(() => _data.Plays.Update(play)))
            {
                RefreshPlays(play.Id);
            }
        }

        private void DuplicatePlay_Click(object sender, RoutedEventArgs e)
        {
            Play play = SelectedPlay;
            if (play == null)
            {
                StatusText.Text = "Сначала выберите розыгрыш в списке.";
                return;
            }

            Play copy = play.Duplicate();
            if (RunSafely(() => _data.Plays.Add(copy)))
            {
                RefreshPlays(copy.Id);
            }
        }

        private void DeletePlay_Click(object sender, RoutedEventArgs e)
        {
            Play play = SelectedPlay;
            if (play == null)
            {
                StatusText.Text = "Сначала выберите розыгрыш в списке.";
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                $"Удалить розыгрыш «{play.Name}»?",
                "Удаление",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer == MessageBoxResult.Yes && RunSafely(() => _data.Plays.Delete(play.Id)))
            {
                RefreshPlays(null);
            }
        }

        private void PlaysList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _play = SelectedPlay;
            _stepIndex = 0;
            ShowPlay();
        }

        /// <summary>
        /// Перезаполняет список розыгрышей.
        /// </summary>
        /// <param name="playIdToSelect">Какой розыгрыш выделить; null — первый в списке.</param>
        private void RefreshPlays(Guid? playIdToSelect)
        {
            List<Play> plays = _data.Plays.GetAll().OrderBy(play => play.Name).ToList();
            PlaysList.ItemsSource = plays;

            Play toSelect = plays.FirstOrDefault(play => play.Id == playIdToSelect) ?? plays.FirstOrDefault();
            PlaysList.SelectedItem = toSelect;

            if (toSelect == null)
            {
                _play = null;
                ShowPlay();
            }
        }

        /// <summary>
        /// Показывает выбранный розыгрыш: название в шапке и площадку.
        /// </summary>
        private void ShowPlay()
        {
            if (_play == null)
            {
                PlayTitleText.Text = "Розыгрышей нет — создайте новый кнопкой «+ Новый»";
            }
            else
            {
                PlayTitleText.Text = string.IsNullOrEmpty(_play.Description)
                    ? $"{_play.Name}  ·  {_play.CategoryName}"
                    : $"{_play.Name}  ·  {_play.CategoryName}  ·  {_play.Description}";
            }

            RedrawBoard();
        }

        /// <summary>
        /// Перерисовывает площадку.
        /// </summary>
        private void RedrawBoard()
        {
            CourtDrawer.DrawCourt(BoardCanvas);
        }

        /// <summary>
        /// Сохраняет открытый розыгрыш в файл.
        /// </summary>
        private void SavePlay()
        {
            if (_play != null)
            {
                RunSafely(() => _data.Plays.Update(_play));
            }
        }

        /// <summary>
        /// Выполняет действие и показывает понятное сообщение, если возникла ошибка
        /// (как RunSafely в MainWindow).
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
    }
}
