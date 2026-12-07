using System;
using System.Windows;
using ShotTracker.Models;

namespace ShotTracker.Views
{
    /// <summary>
    /// Диалоговое окно добавления и редактирования тренировки
    /// (дата, место, заметки). Броски отмечаются в отдельном окне CourtWindow.
    /// </summary>
    public partial class SessionEditWindow : Window
    {
        private readonly Guid _playerId;
        private readonly TrainingSession _existing;

        /// <summary>
        /// Создаёт окно.
        /// </summary>
        /// <param name="playerId">Игрок, которому принадлежит тренировка.</param>
        /// <param name="existing">Тренировка для редактирования или null для новой.</param>
        public SessionEditWindow(Guid playerId, TrainingSession existing)
        {
            InitializeComponent();
            _playerId = playerId;
            _existing = existing;

            if (existing != null)
            {
                HeaderText.Text = "Редактирование тренировки";
                DateBox.SelectedDate = existing.Date;
                LocationBox.Text = existing.Location;
                NotesBox.Text = existing.Notes;
            }
            else
            {
                DateBox.SelectedDate = DateTime.Today;
            }

            LocationBox.Focus();
        }

        /// <summary>
        /// Результат: новая или изменённая тренировка.
        /// </summary>
        public TrainingSession Result { get; private set; }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (DateBox.SelectedDate == null)
            {
                ShowError("Выберите дату тренировки.");
                return;
            }

            // Сначала создаём временный объект и проверяем его,
            // и только потом переносим данные в существующую тренировку.
            var edited = new TrainingSession
            {
                PlayerId = _playerId,
                Date = DateBox.SelectedDate.Value.Date,
                Location = LocationBox.Text,
                Notes = NotesBox.Text
            };

            try
            {
                edited.Validate();
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
                return;
            }

            if (_existing != null)
            {
                _existing.Date = edited.Date;
                _existing.Location = edited.Location;
                _existing.Notes = edited.Notes;
                Result = _existing;
            }
            else
            {
                Result = edited;
            }

            DialogResult = true;
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
