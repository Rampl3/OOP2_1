using System;
using System.Text.Json.Serialization;
using ShotTracker.Exceptions;

namespace ShotTracker.Models
{
    /// <summary>
    /// Абстрактное действие на тактической доске: стрелка от игрока из точки From в точку To.
    /// Создать «просто действие» нельзя — только конкретное: движение, передачу, заслон или ведение.
    /// Устроено так же, как броски: абстрактный базовый класс и наследники с override.
    /// Атрибуты JsonPolymorphic/JsonDerivedType записывают в JSON вид действия ("type").
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(MoveAction), "move")]
    [JsonDerivedType(typeof(PassAction), "pass")]
    [JsonDerivedType(typeof(ScreenAction), "screen")]
    [JsonDerivedType(typeof(DribbleAction), "dribble")]
    public abstract class CourtAction
    {
        /// <summary>Стрелка короче этого (в метрах) считается случайным кликом.</summary>
        public const double MinLength = 0.3;

        /// <summary>
        /// Конструктор доступен только наследникам (protected).
        /// </summary>
        /// <param name="playerNumber">Номер игрока нападения, который выполняет действие.</param>
        /// <param name="from">Начало стрелки.</param>
        /// <param name="to">Конец стрелки.</param>
        protected CourtAction(int playerNumber, CourtPoint from, CourtPoint to)
        {
            PlayerNumber = playerNumber;
            From = from;
            To = to;
        }

        /// <summary>Номер игрока нападения (1–5), который выполняет действие.</summary>
        public int PlayerNumber { get; }

        /// <summary>Начало стрелки (где стоит игрок).</summary>
        public CourtPoint From { get; }

        /// <summary>Конец стрелки (куда направлено действие).</summary>
        public CourtPoint To { get; }

        /// <summary>Вид действия. Каждый наследник возвращает свой.</summary>
        [JsonIgnore]
        public abstract ActionType Type { get; }

        /// <summary>Название действия по-русски.</summary>
        [JsonIgnore]
        public abstract string DisplayName { get; }

        /// <summary>
        /// Как рисовать стрелку. Абстрактное свойство: каждое действие рисуется по-своему,
        /// но модель только описывает стрелку, а рисует её CourtDrawer.
        /// </summary>
        [JsonIgnore]
        public abstract ArrowStyle Style { get; }

        /// <summary>
        /// Перемещается ли игрок в конец стрелки. По умолчанию — да;
        /// передача переопределяет: игрок остаётся на месте, летит только мяч.
        /// </summary>
        [JsonIgnore]
        public virtual bool MovesPlayer => true;

        /// <summary>
        /// Участвует ли в действии мяч. По умолчанию — нет;
        /// передача и ведение переопределяют.
        /// </summary>
        [JsonIgnore]
        public virtual bool MovesBall => false;

        /// <summary>Длина стрелки в метрах.</summary>
        [JsonIgnore]
        public double Length => From.DistanceTo(To);

        /// <summary>
        /// Проверяет, можно ли выполнить действие. Наследники могут добавить свои проверки.
        /// </summary>
        /// <param name="ballHolder">Номер игрока, у которого сейчас мяч.</param>
        /// <exception cref="InvalidActionException">Если действие некорректно.</exception>
        public virtual void Validate(int ballHolder)
        {
            if (PlayerNumber < 1 || PlayerNumber > PlayStep.PlayersPerTeam)
            {
                throw new InvalidActionException("Номер игрока должен быть от 1 до 5.", Type);
            }

            if (!CourtGeometry.IsInsideCourt(From) || !CourtGeometry.IsInsideCourt(To))
            {
                throw new InvalidActionException("Стрелка выходит за пределы площадки.", Type);
            }

            if (Length < MinLength)
            {
                throw new InvalidActionException("Стрелка слишком короткая: нажмите на игрока и потяните.", Type);
            }
        }

        /// <summary>
        /// Расстояние от точки до стрелки (до ближайшей точки отрезка From–To).
        /// Нужно, чтобы удалять стрелку кликом рядом с ней.
        /// </summary>
        /// <param name="point">Точка, куда кликнули.</param>
        /// <returns>Расстояние в метрах.</returns>
        public double DistanceTo(CourtPoint point)
        {
            double dx = To.X - From.X;
            double dy = To.Y - From.Y;
            double lengthSquared = dx * dx + dy * dy;
            if (lengthSquared == 0)
            {
                return point.DistanceTo(From);
            }

            double t = ((point.X - From.X) * dx + (point.Y - From.Y) * dy) / lengthSquared;
            t = Math.Max(0, Math.Min(1, t));
            return point.DistanceTo(From.MoveTowards(To, t));
        }

        /// <summary>
        /// Строка вида «Передача #1».
        /// </summary>
        public override string ToString()
        {
            return $"{DisplayName} #{PlayerNumber}";
        }
    }
}
