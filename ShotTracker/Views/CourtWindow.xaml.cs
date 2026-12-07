using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ShotTracker.Data;
using ShotTracker.Exceptions;
using ShotTracker.Models;
using ShotTracker.Services;

namespace ShotTracker.Views
{
    /// <summary>
    /// Окно с площадкой: пользователь кликает по площадке и отмечает броски.
    /// Каждое изменение сразу сохраняется в файл.
    /// </summary>
    public partial class CourtWindow : Window
    {
        private readonly TrainingSession _session;
        private readonly IRepository<TrainingSession> _repository;

        /// <summary>
        /// Создаёт окно для указанной тренировки.
        /// </summary>
        /// <param name="session">Тренировка, в которую добавляются броски.</param>
        /// <param name="repository">Хранилище тренировок для сохранения изменений.</param>
        public CourtWindow(TrainingSession session, IRepository<TrainingSession> repository)
        {
            InitializeComponent();
            _session = session;
            _repository = repository;

            Title = $"Отметка бросков — {session}";
            SessionTitleText.Text = $"Тренировка {session}";

            RefreshShotsList();
            RedrawCourt();
            UpdateCounters();
        }

        // ===================== Добавление бросков =====================

        private void CourtCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            AddFieldGoal(e.GetPosition(CourtCanvas), true);
        }

        private void CourtCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            AddFieldGoal(e.GetPosition(CourtCanvas), false);
        }

        private void FreeThrowMade_Click(object sender, RoutedEventArgs e)
        {
            AddShot(ShotFactory.CreateFreeThrow(true));
        }

        private void FreeThrowMissed_Click(object sender, RoutedEventArgs e)
        {
            AddShot(ShotFactory.CreateFreeThrow(false));
        }

        /// <summary>
        /// Создаёт бросок с игры по точке клика.
        /// Если клик за пределами площадки — фабрика бросает InvalidShotException,
        /// и мы показываем сообщение в строке статуса.
        /// </summary>
        private void AddFieldGoal(Point canvasPoint, bool isMade)
        {
            CourtPoint point = CourtDrawer.ToCourt(canvasPoint);
            try
            {
                Shot shot = ShotFactory.CreateFieldGoal(point, isMade);
                AddShot(shot);
            }
            catch (InvalidShotException ex)
            {
                StatusText.Text = $"{ex.Message} Точка: {ex.Point}";
            }
        }

        private void AddShot(Shot shot)
        {
            _session.AddShot(shot);
            SaveAndRefresh($"Добавлен: {shot.GetDescription()} — {(shot.IsMade ? "попадание" : "промах")}");
        }

        // ===================== Удаление бросков =====================

        private void UndoLast_Click(object sender, RoutedEventArgs e)
        {
            Shot removed = _session.RemoveLastShot();
            if (removed == null)
            {
                StatusText.Text = "Бросков пока нет.";
                return;
            }

            SaveAndRefresh($"Отменён: {removed.GetDescription()}");
        }

        private void DeleteSelected_Click(object sender, RoutedEventArgs e)
        {
            if (!(ShotsList.SelectedItem is Shot selected))
            {
                StatusText.Text = "Выберите бросок в списке справа.";
                return;
            }

            _session.RemoveShot(selected);
            SaveAndRefresh($"Удалён: {selected.GetDescription()}");
        }

        private void ShotsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // При выборе броска в списке подсвечиваем его на площадке.
            RedrawCourt();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // ===================== Сохранение и отрисовка =====================

        /// <summary>
        /// Сохраняет тренировку в файл и обновляет экран.
        /// </summary>
        private void SaveAndRefresh(string status)
        {
            try
            {
                _repository.Update(_session);
                StatusText.Text = status;
            }
            catch (DataStorageException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            RefreshShotsList();
            RedrawCourt();
            UpdateCounters();
        }

        /// <summary>
        /// Перерисовывает площадку и все броски на ней.
        /// </summary>
        private void RedrawCourt()
        {
            CourtDrawer.DrawCourt(CourtCanvas);

            // Тонкие границы зон без заливки — чтобы было видно, где какая зона.
            CourtDrawer.AddZoneLayer(CourtCanvas, zone => Colors.Transparent, Color.FromArgb(60, 36, 48, 66));

            Shot selected = ShotsList.SelectedItem as Shot;

            foreach (Shot shot in _session.Shots)
            {
                CourtDrawer.DrawShot(CourtCanvas, shot, shot == selected);
            }
        }

        /// <summary>
        /// Обновляет список бросков (новые сверху).
        /// </summary>
        private void RefreshShotsList()
        {
            ShotsList.ItemsSource = _session.Shots.Reverse().ToList();
        }

        /// <summary>
        /// Обновляет плитки с цифрами и полоски по видам бросков.
        /// OfType&lt;T&gt;() выбирает из общего списка только броски нужного класса.
        /// </summary>
        private void UpdateCounters()
        {
            AttemptsText.Text = _session.Attempts.ToString();
            MadeText.Text = _session.Made.ToString();
            PercentText.Text = _session.Attempts == 0 ? "—" : $"{_session.Percentage:F0}%";
            PointsText.Text = _session.Points.ToString();

            ShowTypeStats(_session.Shots.OfType<TwoPointShot>(), TwoText, TwoBar);
            ShowTypeStats(_session.Shots.OfType<ThreePointShot>(), ThreeText, ThreeBar);
            ShowTypeStats(_session.Shots.OfType<FreeThrow>(), FreeText, FreeBar);
        }

        /// <summary>
        /// Обобщённый метод: показывает «попал из бросил · процент» и заполняет полоску
        /// для бросков любого вида (T — Shot или его наследник).
        /// </summary>
        private static void ShowTypeStats<T>(IEnumerable<T> shots, TextBlock text, ProgressBar bar) where T : Shot
        {
            List<T> list = shots.ToList();
            double percentage = ShotStatistics.Percentage(list);

            text.Text = $"{list.Count(shot => shot.IsMade)} из {list.Count}  ·  {percentage:F0}%";
            bar.Value = percentage;
        }
    }
}
