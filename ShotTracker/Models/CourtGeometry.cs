using System;

namespace ShotTracker.Models
{
    /// <summary>
    /// Размеры половины баскетбольной площадки по правилам FIBA (в метрах)
    /// и методы для определения, где находится точка.
    /// Начало координат — левый угол лицевой линии (за кольцом),
    /// ось X идёт вдоль лицевой линии, ось Y — от кольца к центру поля.
    /// Класс статический: создавать его объекты не нужно, это просто набор констант и функций.
    /// </summary>
    public static class CourtGeometry
    {
        /// <summary>Ширина площадки.</summary>
        public const double Width = 15.0;

        /// <summary>Длина половины площадки.</summary>
        public const double Length = 14.0;

        /// <summary>Координата X центра кольца (середина площадки).</summary>
        public const double BasketX = Width / 2;

        /// <summary>Координата Y центра кольца (расстояние от лицевой линии).</summary>
        public const double BasketY = 1.575;

        /// <summary>Радиус трёхочковой дуги.</summary>
        public const double ThreePointRadius = 6.75;

        /// <summary>Расстояние от боковой линии до трёхочковой линии в углу.</summary>
        public const double CornerThreeOffset = 0.9;

        /// <summary>Ширина краски (трёхсекундной зоны).</summary>
        public const double PaintWidth = 4.9;

        /// <summary>Расстояние от лицевой линии до линии штрафного броска.</summary>
        public const double FreeThrowLineY = 5.8;

        /// <summary>Радиус круга штрафного броска.</summary>
        public const double FreeThrowCircleRadius = 1.8;

        /// <summary>Левая граница краски.</summary>
        public const double PaintLeft = BasketX - PaintWidth / 2;

        /// <summary>Правая граница краски.</summary>
        public const double PaintRight = BasketX + PaintWidth / 2;

        /// <summary>Радиус зоны «под кольцом» (внутри краски).</summary>
        public const double UnderBasketRadius = 2.6;

        /// <summary>
        /// Линия дальних бросков: всё, что дальше 9,5 м от лицевой линии, считается дальним броском.
        /// </summary>
        public const double FarLineY = 9.5;

        /// <summary>Граница между левой и центральной дальними зонами.</summary>
        public const double FarLeftBorder = 4.5;

        /// <summary>Граница между центральной и правой дальними зонами.</summary>
        public const double FarRightBorder = Width - 4.5;

        /// <summary>
        /// Координата Y, где прямой участок трёхочковой линии в углу переходит в дугу.
        /// Считается по теореме Пифагора.
        /// </summary>
        public static readonly double CornerThreeEndY =
            BasketY + Math.Sqrt(ThreePointRadius * ThreePointRadius
                - (BasketX - CornerThreeOffset) * (BasketX - CornerThreeOffset));

        /// <summary>Центр кольца.</summary>
        public static readonly CourtPoint Basket = new CourtPoint(BasketX, BasketY);

        /// <summary>Точка, откуда выполняется штрафной бросок.</summary>
        public static readonly CourtPoint FreeThrowSpot = new CourtPoint(BasketX, FreeThrowLineY);

        /// <summary>
        /// Проверяет, находится ли точка в пределах половины площадки.
        /// </summary>
        public static bool IsInsideCourt(CourtPoint point)
        {
            return point.X >= 0 && point.X <= Width
                && point.Y >= 0 && point.Y <= Length;
        }

        /// <summary>
        /// Проверяет, находится ли точка в краске.
        /// </summary>
        public static bool IsInPaint(CourtPoint point)
        {
            return point.X >= PaintLeft && point.X <= PaintRight
                && point.Y <= FreeThrowLineY;
        }

        /// <summary>
        /// Проверяет, находится ли точка в «угловой» полосе площадки,
        /// где трёхочковая линия идёт прямо, а не по дуге.
        /// </summary>
        public static bool IsCornerArea(CourtPoint point)
        {
            return point.Y <= CornerThreeEndY;
        }

        /// <summary>
        /// Проверяет, находится ли точка за трёхочковой линией.
        /// В углу линия прямая, дальше — дуга радиусом 6,75 м вокруг кольца.
        /// </summary>
        public static bool IsBeyondThreePointLine(CourtPoint point)
        {
            if (IsCornerArea(point))
            {
                return point.X < CornerThreeOffset || point.X > Width - CornerThreeOffset;
            }

            return point.DistanceToBasket() > ThreePointRadius;
        }

        /// <summary>
        /// Определяет зону для броска с игры: сначала смотрим, за трёхочковой ли линией точка,
        /// затем вызываем нужный метод.
        /// </summary>
        public static CourtZone GetFieldGoalZone(CourtPoint point)
        {
            return IsBeyondThreePointLine(point) ? GetThreePointZone(point) : GetTwoPointZone(point);
        }

        /// <summary>
        /// Зона двухочкового броска: под кольцом, у лицевой, на фланге или по центру.
        /// </summary>
        public static CourtZone GetTwoPointZone(CourtPoint point)
        {
            if (IsInPaint(point) && point.DistanceToBasket() <= UnderBasketRadius)
            {
                return CourtZone.UnderBasket;
            }

            if (point.X < PaintLeft)
            {
                return IsCornerArea(point) ? CourtZone.LeftBaseline : CourtZone.LeftWingMidRange;
            }

            if (point.X > PaintRight)
            {
                return IsCornerArea(point) ? CourtZone.RightBaseline : CourtZone.RightWingMidRange;
            }

            return CourtZone.CenterMidRange;
        }

        /// <summary>
        /// Зона трёхочкового броска: дальний, угол, фланг или центр.
        /// </summary>
        public static CourtZone GetThreePointZone(CourtPoint point)
        {
            if (point.Y > FarLineY)
            {
                if (point.X < FarLeftBorder)
                {
                    return CourtZone.FarLeft;
                }

                return point.X > FarRightBorder ? CourtZone.FarRight : CourtZone.FarCenter;
            }

            if (IsCornerArea(point))
            {
                return point.X < BasketX ? CourtZone.LeftCornerThree : CourtZone.RightCornerThree;
            }

            if (point.X < PaintLeft)
            {
                return CourtZone.LeftWingThree;
            }

            return point.X > PaintRight ? CourtZone.RightWingThree : CourtZone.TopThree;
        }

        /// <summary>
        /// Точка, где на тепловой карте пишется процент зоны (примерно центр зоны).
        /// </summary>
        public static CourtPoint GetZoneLabelPoint(CourtZone zone)
        {
            switch (zone)
            {
                case CourtZone.UnderBasket:
                    return new CourtPoint(BasketX, 3.0);
                case CourtZone.LeftBaseline:
                    return new CourtPoint(3.0, 1.5);
                case CourtZone.RightBaseline:
                    return new CourtPoint(Width - 3.0, 1.5);
                case CourtZone.LeftWingMidRange:
                    return new CourtPoint(3.5, 4.8);
                case CourtZone.RightWingMidRange:
                    return new CourtPoint(Width - 3.5, 4.8);
                case CourtZone.CenterMidRange:
                    return new CourtPoint(BasketX, 6.6);
                case CourtZone.LeftCornerThree:
                    return new CourtPoint(0.45, 1.5);
                case CourtZone.RightCornerThree:
                    return new CourtPoint(Width - 0.45, 1.5);
                case CourtZone.LeftWingThree:
                    return new CourtPoint(1.5, 6.6);
                case CourtZone.RightWingThree:
                    return new CourtPoint(Width - 1.5, 6.6);
                case CourtZone.TopThree:
                    return new CourtPoint(BasketX, 8.95);
                case CourtZone.FarLeft:
                    return new CourtPoint(2.2, 11.8);
                case CourtZone.FarRight:
                    return new CourtPoint(Width - 2.2, 11.8);
                default:
                    return new CourtPoint(BasketX, 11.8);
            }
        }
    }
}
