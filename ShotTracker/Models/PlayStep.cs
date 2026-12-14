using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Один шаг розыгрыша: где стоят игроки, у кого мяч и какие действия выполняются.
    /// Пример композиции: шаг «содержит» фишки игроков и действия.
    /// Списки закрыты — снаружи их можно только читать, а менять через методы класса.
    /// </summary>
    public class PlayStep
    {
        /// <summary>Сколько игроков в команде на площадке.</summary>
        public const int PlayersPerTeam = 5;

        /// <summary>Защитник стоит на этой доле пути от своего нападающего к кольцу.</summary>
        public const double DefenderShift = 0.2;

        private List<PlayerToken> _players = new List<PlayerToken>();
        private List<CourtAction> _actions = new List<CourtAction>();
        private string _note = string.Empty;
        private int _ballHolder = 1;

        /// <summary>Номер игрока нападения, у которого мяч (1–5).</summary>
        public int BallHolder
        {
            get => _ballHolder;
            set
            {
                if (value < 1 || value > PlayersPerTeam)
                {
                    throw new ArgumentException("Мяч может быть только у игрока нападения с номером от 1 до 5.");
                }

                _ballHolder = value;
            }
        }

        /// <summary>Заметка к шагу (что происходит).</summary>
        public string Note
        {
            get => _note;
            set => _note = value?.Trim() ?? string.Empty;
        }

        /// <summary>Фишки игроков (нападение и защита) только для чтения.</summary>
        [JsonIgnore]
        public IReadOnlyList<PlayerToken> Players => _players;

        /// <summary>Действия этого шага только для чтения.</summary>
        [JsonIgnore]
        public IReadOnlyList<CourtAction> Actions => _actions;

        /// <summary>Закрытое свойство только для JSON (как ShotsData в TrainingSession).</summary>
        [JsonInclude]
        [JsonPropertyName("Players")]
        private List<PlayerToken> PlayersData
        {
            get => _players;
            set => _players = value ?? new List<PlayerToken>();
        }

        /// <summary>Закрытое свойство только для JSON.</summary>
        [JsonInclude]
        [JsonPropertyName("Actions")]
        private List<CourtAction> ActionsData
        {
            get => _actions;
            set => _actions = value ?? new List<CourtAction>();
        }

        /// <summary>
        /// Создаёт шаг с пятью нападающими в заданных точках; защитники ставятся автоматически.
        /// </summary>
        /// <param name="ballHolder">У кого мяч.</param>
        /// <param name="offense">Точки нападающих №1–5 по порядку.</param>
        /// <exception cref="ArgumentException">Если точек не пять.</exception>
        public static PlayStep FromPositions(int ballHolder, params CourtPoint[] offense)
        {
            if (offense == null || offense.Length != PlayersPerTeam)
            {
                throw new ArgumentException("Нужно указать позиции пяти игроков нападения.");
            }

            var step = new PlayStep { BallHolder = ballHolder };
            for (int i = 0; i < PlayersPerTeam; i++)
            {
                step._players.Add(new PlayerToken(i + 1, TeamSide.Offense, offense[i]));
            }

            step.PlaceDefenders();
            return step;
        }

        /// <summary>
        /// Начальная расстановка для нового розыгрыша: 1 наверху с мячом, 2 и 3 на флангах, 4 и 5 в углах.
        /// </summary>
        public static PlayStep CreateStarting()
        {
            return FromPositions(
                1,
                new CourtPoint(7.5, 9.0),
                new CourtPoint(12.5, 6.5),
                new CourtPoint(2.5, 6.5),
                new CourtPoint(13.5, 1.5),
                new CourtPoint(1.5, 1.5));
        }

        /// <summary>
        /// Ищет фишку по номеру и команде.
        /// </summary>
        /// <returns>Фишка или null, если её нет (тип PlayerToken? — nullable).</returns>
        public PlayerToken? FindPlayer(int number, TeamSide side)
        {
            foreach (PlayerToken token in _players)
            {
                if (token.Number == number && token.Side == side)
                {
                    return token;
                }
            }

            return null;
        }

        /// <summary>
        /// Переставляет фишку в новую точку. Если двигается нападающий,
        /// его защитник тоже встаёт на новое место — между ним и кольцом.
        /// </summary>
        /// <param name="number">Номер игрока.</param>
        /// <param name="side">Нападение или защита.</param>
        /// <param name="position">Новая точка.</param>
        public void MovePlayer(int number, TeamSide side, CourtPoint position)
        {
            SetToken(new PlayerToken(number, side, position));

            if (side == TeamSide.Offense)
            {
                PlaceDefender(number);
            }
        }

        /// <summary>
        /// Добавляет действие. Перед добавлением действие проверяет себя (виртуальный Validate).
        /// </summary>
        /// <param name="action">Действие.</param>
        /// <exception cref="Exceptions.InvalidActionException">Если действие некорректно.</exception>
        public void AddAction(CourtAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            action.Validate(BallHolder);
            _actions.Add(action);
        }

        /// <summary>
        /// Удаляет действие.
        /// </summary>
        /// <returns>true, если действие было найдено и удалено.</returns>
        public bool RemoveAction(CourtAction action)
        {
            return _actions.Remove(action);
        }

        /// <summary>
        /// Ищет стрелку рядом с точкой.
        /// </summary>
        /// <param name="point">Точка клика.</param>
        /// <param name="maxDistance">Насколько близко нужно кликнуть, в метрах.</param>
        /// <returns>Ближайшее действие или null, если рядом ничего нет.</returns>
        public CourtAction FindActionNear(CourtPoint point, double maxDistance)
        {
            return _actions
                .Where(action => action.DistanceTo(point) < maxDistance)
                .OrderBy(action => action.DistanceTo(point))
                .FirstOrDefault();
        }

        /// <summary>
        /// Создаёт следующий шаг розыгрыша — то, что получится после выполнения действий этого шага.
        /// Метод не проверяет, какого класса действие, а спрашивает у него самого
        /// (MovesPlayer, MovesBall) — это полиморфизм.
        /// </summary>
        /// <returns>Новый шаг без действий и без заметки.</returns>
        public PlayStep CreateNextStep()
        {
            var next = new PlayStep { BallHolder = BallHolder };
            next._players = new List<PlayerToken>(_players);

            foreach (CourtAction action in _actions)
            {
                if (action.MovesPlayer)
                {
                    next.SetToken(new PlayerToken(action.PlayerNumber, TeamSide.Offense, action.To));
                }
            }

            foreach (CourtAction action in _actions)
            {
                if (!action.MovesBall)
                {
                    continue;
                }

                next.BallHolder = action.MovesPlayer
                    ? action.PlayerNumber
                    : next.FindNearestOffense(action.To, action.PlayerNumber);
            }

            next.PlaceDefenders();
            return next;
        }

        /// <summary>
        /// Ставит всех защитников: каждый — на 20% пути от своего нападающего к кольцу.
        /// </summary>
        public void PlaceDefenders()
        {
            for (int number = 1; number <= PlayersPerTeam; number++)
            {
                PlaceDefender(number);
            }
        }

        /// <summary>
        /// Создаёт копию шага (для дублирования розыгрыша).
        /// Действия неизменяемые, поэтому их можно не копировать, а использовать те же объекты.
        /// </summary>
        public PlayStep Clone()
        {
            var copy = new PlayStep { BallHolder = BallHolder, Note = Note };
            copy._players = new List<PlayerToken>(_players);
            copy._actions = new List<CourtAction>(_actions);
            return copy;
        }

        /// <summary>
        /// Ставит защитника с указанным номером между его нападающим и кольцом.
        /// </summary>
        private void PlaceDefender(int number)
        {
            PlayerToken? attacker = FindPlayer(number, TeamSide.Offense);
            if (attacker == null)
            {
                return;
            }

            CourtPoint point = attacker.Value.Position.MoveTowards(CourtGeometry.Basket, DefenderShift);
            var rounded = new CourtPoint(Math.Round(point.X, 2), Math.Round(point.Y, 2));
            SetToken(new PlayerToken(number, TeamSide.Defense, rounded));
        }

        /// <summary>
        /// Заменяет фишку с тем же номером и командой (или добавляет, если такой ещё нет).
        /// </summary>
        private void SetToken(PlayerToken token)
        {
            int index = _players.FindIndex(existing => existing.Number == token.Number && existing.Side == token.Side);
            if (index >= 0)
            {
                _players[index] = token;
            }
            else
            {
                _players.Add(token);
            }
        }

        /// <summary>
        /// Номер нападающего, ближайшего к точке (кроме указанного игрока) — он получает передачу.
        /// </summary>
        private int FindNearestOffense(CourtPoint point, int excludeNumber)
        {
            return _players
                .Where(token => token.Side == TeamSide.Offense && token.Number != excludeNumber)
                .OrderBy(token => token.Position.DistanceTo(point))
                .Select(token => token.Number)
                .FirstOrDefault(BallHolder);
        }
    }
}
