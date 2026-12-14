using System;
using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Точка на баскетбольной площадке (координаты в метрах).
    /// Это структура (struct), а не класс: она маленькая, хранит только два числа
    /// и копируется по значению. Модификатор readonly делает её неизменяемой —
    /// после создания координаты поменять нельзя.
    /// </summary>
    public readonly struct CourtPoint
    {
        /// <summary>
        /// Создаёт точку с заданными координатами.
        /// </summary>
        /// <param name="x">Координата X — поперёк площадки, от левой боковой линии.</param>
        /// <param name="y">Координата Y — вдоль площадки, от лицевой линии.</param>
        [JsonConstructor]
        public CourtPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        /// <summary>Координата X в метрах (от 0 до 15).</summary>
        public double X { get; }

        /// <summary>Координата Y в метрах (от 0 до 14).</summary>
        public double Y { get; }

        /// <summary>
        /// Вычисляет расстояние до другой точки по теореме Пифагора.
        /// </summary>
        /// <param name="other">Другая точка.</param>
        /// <returns>Расстояние в метрах.</returns>
        public double DistanceTo(CourtPoint other)
        {
            double dx = X - other.X;
            double dy = Y - other.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Вычисляет расстояние от точки до центра кольца.
        /// </summary>
        public double DistanceToBasket()
        {
            return DistanceTo(CourtGeometry.Basket);
        }

        /// <summary>
        /// Возвращает точку на отрезке от этой точки к другой.
        /// fraction = 0 — эта же точка, 1 — точка target, 0,5 — середина.
        /// Нужно для расстановки защитников и плавной анимации на тактической доске.
        /// </summary>
        /// <param name="target">Куда двигаться.</param>
        /// <param name="fraction">Какую долю пути пройти (от 0 до 1).</param>
        public CourtPoint MoveTowards(CourtPoint target, double fraction)
        {
            return new CourtPoint(X + (target.X - X) * fraction, Y + (target.Y - Y) * fraction);
        }

        /// <summary>
        /// Возвращает строку вида "(7,5; 5,8) м".
        /// </summary>
        public override string ToString()
        {
            return $"({X:F1}; {Y:F1}) м";
        }
    }
}
