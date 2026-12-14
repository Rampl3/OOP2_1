using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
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

        /// <summary>Фишка, которую сейчас тянут мышью (null — никого не тянут).</summary>
        private PlayerToken? _draggedToken;

        /// <summary>Игрок, от которого сейчас рисуют стрелку (null — стрелку не рисуют).</summary>
        private PlayerToken? _actionStart;

        /// <summary>Полупрозрачная линия-превью, пока стрелку тянут мышью.</summary>
        private Line _previewLine;

        /// <summary>Как близко к стрелке нужно кликнуть, чтобы её удалить, в метрах.</summary>
        private const double DeleteDistance = 0.4;

        /// <summary>Окно само заполняет поле заметки — в этот момент не нужно записывать её в шаг.</summary>
        private bool _isShowingNote;

        /// <summary>Сколько секунд при проигрывании показываются стрелки шага.</summary>
        private const double ShowArrowsSeconds = 0.8;

        /// <summary>Сколько секунд фишки плавно едут к позициям следующего шага.</summary>
        private const double MoveSeconds = 0.7;

        /// <summary>
        /// Таймер проигрывания: примерно 60 раз в секунду вызывает PlaybackTimer_Tick,
        /// и тот рисует очередной кадр. null — розыгрыш сейчас не проигрывается.
        /// </summary>
        private DispatcherTimer _playbackTimer;

        /// <summary>Секундомер: сколько времени прошло с начала проигрывания.</summary>
        private Stopwatch _playbackClock;

        /// <summary>
        /// Создаёт окно тактической доски.
        /// </summary>
        /// <param name="data">Сервис данных (хранилище розыгрышей — data.Plays).</param>
        public TacticsBoardWindow(DataService data)
        {
            InitializeComponent();
            _data = data;
            UpdateToolHint();
            OfferTemplates();
            RefreshPlays(null);
        }

        /// <summary>Розыгрыш, выбранный в списке (или null).</summary>
        private Play SelectedPlay => PlaysList.SelectedItem as Play;

        /// <summary>Показанный шаг (или null, если розыгрыш не выбран).</summary>
        private PlayStep CurrentStep => _play?.Steps[_stepIndex];

        /// <summary>
        /// Какое действие рисует выбранный инструмент; null — инструмент не рисует стрелки
        /// («Перемещать», «Мяч», «Удалить стрелку»).
        /// </summary>
        private ActionType? SelectedActionType
        {
            get
            {
                if (MoveToolRadio.IsChecked == true)
                {
                    return ActionType.Move;
                }

                if (PassToolRadio.IsChecked == true)
                {
                    return ActionType.Pass;
                }

                if (ScreenToolRadio.IsChecked == true)
                {
                    return ActionType.Screen;
                }

                if (DribbleToolRadio.IsChecked == true)
                {
                    return ActionType.Dribble;
                }

                return null;
            }
        }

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

        private void BoardCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            PointerDown(CourtDrawer.ToCourt(e.GetPosition(BoardCanvas)));
        }

        private void BoardCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            PointerMove(CourtDrawer.ToCourt(e.GetPosition(BoardCanvas)));
        }

        private void BoardCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            PointerUp(CourtDrawer.ToCourt(e.GetPosition(BoardCanvas)));
        }

        private void Tool_Checked(object sender, RoutedEventArgs e)
        {
            UpdateToolHint();
        }

        private void ShowDefense_Changed(object sender, RoutedEventArgs e)
        {
            RedrawBoard();
        }

        /// <summary>
        /// Нажатие кнопки мыши на площадке (точка уже переведена в метры).
        /// Что произойдёт, зависит от инструмента: удалить стрелку, отдать мяч,
        /// начать рисовать стрелку или начать перетаскивать фишку.
        /// CaptureMouse() «захватывает» мышь, чтобы события MouseMove приходили,
        /// даже если курсор быстро ушёл с фишки.
        /// </summary>
        private void PointerDown(CourtPoint point)
        {
            PlayStep step = CurrentStep;
            if (step == null)
            {
                return;
            }

            if (DeleteToolRadio.IsChecked == true)
            {
                DeleteActionAt(point);
                return;
            }

            PlayerToken? token = FindTokenAt(point);
            bool isAttacker = token != null && token.Value.Side == TeamSide.Offense;

            if (BallToolRadio.IsChecked == true)
            {
                if (!isAttacker)
                {
                    StatusText.Text = "Нажмите на игрока нападения (оранжевый кружок), чтобы отдать ему мяч.";
                    return;
                }

                step.BallHolder = token.Value.Number;
                SavePlay();
                RedrawBoard();
                StatusText.Text = $"Мяч у игрока #{token.Value.Number}.";
                return;
            }

            if (SelectedActionType != null)
            {
                if (!isAttacker)
                {
                    StatusText.Text = "Нажмите на игрока нападения (оранжевый кружок) и потяните.";
                    return;
                }

                StartActionPreview(token.Value);
                return;
            }

            if (token == null)
            {
                return;
            }

            _draggedToken = token;
            BoardCanvas.CaptureMouse();
            RedrawBoard();
        }

        /// <summary>
        /// Начинает рисовать стрелку от игрока: появляется полупрозрачная линия-превью.
        /// </summary>
        private void StartActionPreview(PlayerToken token)
        {
            _actionStart = token;
            Point start = CourtDrawer.ToCanvas(token.Position);
            _previewLine = new Line
            {
                X1 = start.X, Y1 = start.Y,
                X2 = start.X, Y2 = start.Y,
                Stroke = Brushes.Black,
                StrokeThickness = 2.5,
                Opacity = 0.4,
                IsHitTestVisible = false
            };
            BoardCanvas.Children.Add(_previewLine);
            BoardCanvas.CaptureMouse();
        }

        /// <summary>
        /// Стрелку отпустили: фабрика создаёт действие нужного класса и проверяет его.
        /// Если действие некорректно, фабрика бросает InvalidActionException — показываем текст ошибки.
        /// </summary>
        private void FinishAction(CourtPoint point)
        {
            PlayerToken start = _actionStart.Value;
            ActionType type = SelectedActionType ?? ActionType.Move;
            _actionStart = null;
            _previewLine = null;
            BoardCanvas.ReleaseMouseCapture();

            try
            {
                CourtAction action = CourtActionFactory.Create(type, start.Number, start.Position, point, CurrentStep.BallHolder);
                CurrentStep.AddAction(action);
                SavePlay();
                StatusText.Text = $"Добавлено: {action}.";
            }
            catch (InvalidActionException ex)
            {
                StatusText.Text = ex.Message;
            }

            RedrawBoard();
        }

        /// <summary>
        /// Удаляет стрелку рядом с точкой клика.
        /// </summary>
        private void DeleteActionAt(CourtPoint point)
        {
            CourtAction action = CurrentStep.FindActionNear(point, DeleteDistance);
            if (action == null)
            {
                StatusText.Text = "Рядом нет стрелки — кликните прямо по линии.";
                return;
            }

            CurrentStep.RemoveAction(action);
            SavePlay();
            RedrawBoard();
            StatusText.Text = $"Удалено: {action}.";
        }

        /// <summary>
        /// Движение мыши: если тянем фишку — переставляем её (не дальше границ площадки).
        /// </summary>
        private void PointerMove(CourtPoint point)
        {
            if (_previewLine != null)
            {
                Point end = CourtDrawer.ToCanvas(point);
                _previewLine.X2 = end.X;
                _previewLine.Y2 = end.Y;
                return;
            }

            if (_draggedToken == null)
            {
                return;
            }

            PlayerToken token = _draggedToken.Value;
            CurrentStep.MovePlayer(token.Number, token.Side, ClampToCourt(point));
            _draggedToken = CurrentStep.FindPlayer(token.Number, token.Side);
            RedrawBoard();
        }

        /// <summary>
        /// Кнопку мыши отпустили: заканчиваем перетаскивание и сохраняем розыгрыш.
        /// </summary>
        private void PointerUp(CourtPoint point)
        {
            if (_actionStart != null)
            {
                FinishAction(point);
                return;
            }

            if (_draggedToken == null)
            {
                return;
            }

            PointerMove(point);
            PlayerToken token = _draggedToken.Value;
            _draggedToken = null;
            BoardCanvas.ReleaseMouseCapture();
            SavePlay();
            RedrawBoard();
            StatusText.Text = token.Side == TeamSide.Offense
                ? $"Игрок #{token.Number} передвинут, его защитник встал между ним и кольцом."
                : $"Защитник #{token.Number} передвинут.";
        }

        /// <summary>
        /// Ищет фишку под курсором. Защитники учитываются, только если защита показана.
        /// </summary>
        /// <returns>Ближайшая фишка или null.</returns>
        private PlayerToken? FindTokenAt(CourtPoint point)
        {
            PlayerToken? nearest = null;
            double nearestDistance = CourtDrawer.TokenRadius + 0.1;

            foreach (PlayerToken token in CurrentStep.Players)
            {
                if (token.Side == TeamSide.Defense && ShowDefenseCheck.IsChecked != true)
                {
                    continue;
                }

                double distance = token.Position.DistanceTo(point);
                if (distance <= nearestDistance)
                {
                    nearest = token;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        /// <summary>
        /// Не даёт вытащить фишку за площадку: точка «прижимается» к ближайшей границе.
        /// </summary>
        private static CourtPoint ClampToCourt(CourtPoint point)
        {
            double x = Math.Max(0, Math.Min(CourtGeometry.Width, point.X));
            double y = Math.Max(0, Math.Min(CourtGeometry.Length, point.Y));
            return new CourtPoint(Math.Round(x, 2), Math.Round(y, 2));
        }

        /// <summary>
        /// Показывает подсказку к выбранному инструменту.
        /// </summary>
        private void UpdateToolHint()
        {
            if (ToolHintText == null)
            {
                return;
            }

            if (DeleteToolRadio.IsChecked == true)
            {
                ToolHintText.Text = "Кликните по стрелке, чтобы удалить её.";
            }
            else if (BallToolRadio.IsChecked == true)
            {
                ToolHintText.Text = "Кликните по игроку нападения — мяч перейдёт к нему.";
            }
            else if (SelectedActionType != null)
            {
                ToolHintText.Text = "Нажмите на игрока нападения и потяните туда, куда направлено действие. "
                    + "Передачу и ведение делает только игрок с мячом.";
            }
            else
            {
                ToolHintText.Text = "Тяните фишку мышью, чтобы поставить игрока на новое место.";
            }
        }

        private void PrevStep_Click(object sender, RoutedEventArgs e)
        {
            if (_play != null && _stepIndex > 0)
            {
                _stepIndex--;
                ShowStep();
            }
        }

        private void NextStep_Click(object sender, RoutedEventArgs e)
        {
            if (_play != null && _stepIndex < _play.Steps.Count - 1)
            {
                _stepIndex++;
                ShowStep();
            }
        }

        /// <summary>
        /// «+ Следующий шаг»: шаг создаётся из текущего методом CreateNextStep —
        /// игроки встают в концы своих стрелок, мяч переходит по передаче.
        /// </summary>
        private void AddStep_Click(object sender, RoutedEventArgs e)
        {
            if (_play == null)
            {
                return;
            }

            PlayStep next = CurrentStep.CreateNextStep();
            _play.InsertStep(_stepIndex + 1, next);
            _stepIndex++;
            SavePlay();
            ShowStep();
            StatusText.Text = $"Создан шаг {_stepIndex + 1}: игроки встали в концы стрелок, мяч у #{next.BallHolder}.";
        }

        private void DeleteStep_Click(object sender, RoutedEventArgs e)
        {
            if (_play == null)
            {
                return;
            }

            try
            {
                _play.RemoveStepAt(_stepIndex);
            }
            catch (InvalidOperationException ex)
            {
                StatusText.Text = ex.Message;
                return;
            }

            _stepIndex = Math.Min(_stepIndex, _play.Steps.Count - 1);
            SavePlay();
            ShowStep();
            StatusText.Text = "Шаг удалён.";
        }

        private void NoteBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isShowingNote && CurrentStep != null)
            {
                CurrentStep.Note = NoteBox.Text;
            }
        }

        private void NoteBox_LostFocus(object sender, RoutedEventArgs e)
        {
            SavePlay();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            StopPlayback();
            SavePlay();
        }

        /// <summary>
        /// При первом открытии доски (розыгрышей ещё нет) предлагает загрузить готовые шаблоны.
        /// </summary>
        private void OfferTemplates()
        {
            if (_data.Plays.GetAll().Count > 0)
            {
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                "Розыгрышей пока нет. Загрузить готовые шаблоны: пик-н-ролл, «отдал и открылся», хорнс?",
                "Тактическая доска",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            foreach (Play play in PlayTemplates.CreateAll())
            {
                if (!RunSafely(() => _data.Plays.Add(play)))
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Кнопка «Проиграть» / «Стоп».
        /// </summary>
        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (_playbackTimer != null)
            {
                StopPlayback();
            }
            else
            {
                StartPlayback();
            }
        }

        /// <summary>
        /// Запускает проигрывание с первого шага. На время проигрывания редактирование выключено.
        /// </summary>
        private void StartPlayback()
        {
            if (_play == null)
            {
                return;
            }

            SavePlay();
            SetEditingEnabled(false);
            PlayButton.Content = "■  Стоп";
            StatusText.Text = "Проигрывание…";

            _playbackClock = Stopwatch.StartNew();
            _playbackTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _playbackTimer.Tick += PlaybackTimer_Tick;
            _playbackTimer.Start();
            DrawPlaybackFrame(0);
        }

        /// <summary>
        /// Останавливает проигрывание и показывает шаг, на котором остановились.
        /// </summary>
        private void StopPlayback()
        {
            if (_playbackTimer == null)
            {
                return;
            }

            _playbackTimer.Stop();
            _playbackTimer = null;
            _playbackClock = null;
            PlayButton.Content = "▶  Проиграть";
            StatusText.Text = string.Empty;
            SetEditingEnabled(true);
            ShowStep();
        }

        private void PlaybackTimer_Tick(object sender, EventArgs e)
        {
            bool isRunning = DrawPlaybackFrame(_playbackClock.Elapsed.TotalSeconds);
            if (!isRunning)
            {
                StopPlayback();
            }
        }

        /// <summary>
        /// Рисует кадр проигрывания для момента времени seconds.
        /// Каждый шаг: сначала 0,8 с показываются его стрелки, потом 0,7 с фишки едут
        /// к позициям следующего шага. На последнем шаге проигрывание заканчивается.
        /// </summary>
        /// <param name="seconds">Сколько секунд прошло с начала.</param>
        /// <returns>false, если розыгрыш закончился.</returns>
        private bool DrawPlaybackFrame(double seconds)
        {
            int lastIndex = _play.Steps.Count - 1;
            double stepSeconds = ShowArrowsSeconds + MoveSeconds;
            int index = Math.Min((int)(seconds / stepSeconds), lastIndex);
            double secondsInStep = seconds - index * stepSeconds;

            _stepIndex = index;
            StepText.Text = $"Шаг {index + 1} из {_play.Steps.Count}";
            if (NoteBox.Text != _play.Steps[index].Note)
            {
                _isShowingNote = true;
                NoteBox.Text = _play.Steps[index].Note;
                _isShowingNote = false;
            }

            if (index == lastIndex)
            {
                RedrawBoard();
                return secondsInStep < ShowArrowsSeconds + MoveSeconds;
            }

            if (secondsInStep < ShowArrowsSeconds)
            {
                RedrawBoard();
                return true;
            }

            double progress = (secondsInStep - ShowArrowsSeconds) / MoveSeconds;
            DrawBetweenSteps(_play.Steps[index], _play.Steps[index + 1], EaseInOut(progress));
            return true;
        }

        /// <summary>
        /// Рисует промежуточный кадр: каждая фишка — на доле progress пути
        /// от позиции в шаге from к позиции в шаге to. Мяч летит от старого владельца к новому.
        /// </summary>
        private void DrawBetweenSteps(PlayStep from, PlayStep to, double progress)
        {
            CourtDrawer.DrawCourt(BoardCanvas);
            bool showDefense = ShowDefenseCheck.IsChecked == true;

            foreach (PlayerToken token in from.Players.OrderByDescending(token => token.Side))
            {
                if (token.Side == TeamSide.Defense && !showDefense)
                {
                    continue;
                }

                CourtPoint position = GetPositionBetween(from, to, token.Number, token.Side, progress);
                CourtDrawer.DrawToken(BoardCanvas, token.MoveTo(position), false, false);
            }

            CourtPoint ballFrom = GetPositionBetween(from, to, from.BallHolder, TeamSide.Offense, progress);
            CourtPoint ballTo = GetPositionBetween(from, to, to.BallHolder, TeamSide.Offense, progress);
            CourtDrawer.DrawBall(BoardCanvas, ballFrom.MoveTowards(ballTo, progress));
        }

        /// <summary>
        /// Где находится игрок в промежуточный момент между двумя шагами.
        /// </summary>
        private static CourtPoint GetPositionBetween(PlayStep from, PlayStep to, int number, TeamSide side, double progress)
        {
            PlayerToken? start = from.FindPlayer(number, side);
            PlayerToken? end = to.FindPlayer(number, side);
            if (start == null)
            {
                return end?.Position ?? CourtGeometry.Basket;
            }

            if (end == null)
            {
                return start.Value.Position;
            }

            return start.Value.Position.MoveTowards(end.Value.Position, progress);
        }

        /// <summary>
        /// Плавность движения (easing in-out): фишка разгоняется в начале и тормозит в конце.
        /// t от 0 до 1 превращается в 3t² − 2t³.
        /// </summary>
        private static double EaseInOut(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        /// <summary>
        /// Включает или выключает всё, чем можно изменить розыгрыш (на время проигрывания).
        /// </summary>
        private void SetEditingEnabled(bool isEnabled)
        {
            PlaysList.IsEnabled = isEnabled;
            PlayButtonsPanel.IsEnabled = isEnabled;
            ToolsWrap.IsEnabled = isEnabled;
            StepButtonsPanel.IsEnabled = isEnabled;
            PrevStepButton.IsEnabled = isEnabled;
            NextStepButton.IsEnabled = isEnabled;
            NoteBox.IsEnabled = isEnabled;
            BoardCanvas.IsHitTestVisible = isEnabled;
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
                var parts = new List<string> { _play.Name };
                if (_play.CategoryName != _play.Name)
                {
                    parts.Add(_play.CategoryName);
                }

                if (!string.IsNullOrEmpty(_play.Description))
                {
                    parts.Add(_play.Description);
                }

                PlayTitleText.Text = string.Join("  ·  ", parts);
            }

            ShowStep();
        }

        /// <summary>
        /// Показывает текущий шаг: номер, кнопки навигации, заметку и площадку.
        /// </summary>
        private void ShowStep()
        {
            _isShowingNote = true;

            if (_play == null)
            {
                StepText.Text = "Шаг —";
                NoteBox.Text = string.Empty;
                PrevStepButton.IsEnabled = false;
                NextStepButton.IsEnabled = false;
                StepButtonsPanel.IsEnabled = false;
                NoteBox.IsEnabled = false;
                PlayButton.IsEnabled = false;
            }
            else
            {
                StepText.Text = $"Шаг {_stepIndex + 1} из {_play.Steps.Count}";
                NoteBox.Text = CurrentStep.Note;
                PrevStepButton.IsEnabled = _stepIndex > 0;
                NextStepButton.IsEnabled = _stepIndex < _play.Steps.Count - 1;
                StepButtonsPanel.IsEnabled = true;
                NoteBox.IsEnabled = true;
                PlayButton.IsEnabled = _play.Steps.Count > 1;
            }

            _isShowingNote = false;
            RedrawBoard();
        }

        /// <summary>
        /// Перерисовывает площадку.
        /// </summary>
        private void RedrawBoard()
        {
            CourtDrawer.DrawCourt(BoardCanvas);

            PlayStep step = CurrentStep;
            if (step == null)
            {
                return;
            }

            foreach (CourtAction action in step.Actions)
            {
                CourtDrawer.DrawAction(BoardCanvas, action);
            }

            if (ShowDefenseCheck.IsChecked == true)
            {
                foreach (PlayerToken token in step.Players.Where(token => token.Side == TeamSide.Defense))
                {
                    CourtDrawer.DrawToken(BoardCanvas, token, false, IsDragged(token));
                }
            }

            foreach (PlayerToken token in step.Players.Where(token => token.Side == TeamSide.Offense))
            {
                CourtDrawer.DrawToken(BoardCanvas, token, token.Number == step.BallHolder, IsDragged(token));
            }
        }

        /// <summary>
        /// Эту ли фишку сейчас тянут мышью.
        /// </summary>
        private bool IsDragged(PlayerToken token)
        {
            return _draggedToken != null
                && _draggedToken.Value.Number == token.Number
                && _draggedToken.Value.Side == token.Side;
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
