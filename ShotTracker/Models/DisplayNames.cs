namespace ShotTracker.Models
{
    /// <summary>
    /// Статический класс с методами расширения, которые возвращают
    /// русские названия для значений перечислений (для вывода в интерфейсе).
    /// </summary>
    public static class DisplayNames
    {
        /// <summary>
        /// Возвращает русское название зоны площадки.
        /// </summary>
        /// <param name="zone">Зона площадки.</param>
        public static string ToRussian(this CourtZone zone)
        {
            switch (zone)
            {
                case CourtZone.UnderBasket:
                    return "Под кольцом";
                case CourtZone.LeftBaseline:
                    return "Средняя: левая лицевая";
                case CourtZone.RightBaseline:
                    return "Средняя: правая лицевая";
                case CourtZone.LeftWingMidRange:
                    return "Средняя: левый фланг";
                case CourtZone.RightWingMidRange:
                    return "Средняя: правый фланг";
                case CourtZone.CenterMidRange:
                    return "Средняя: центр";
                case CourtZone.LeftCornerThree:
                    return "Трёшка: левый угол";
                case CourtZone.RightCornerThree:
                    return "Трёшка: правый угол";
                case CourtZone.LeftWingThree:
                    return "Трёшка: левый фланг";
                case CourtZone.RightWingThree:
                    return "Трёшка: правый фланг";
                case CourtZone.TopThree:
                    return "Трёшка: центр";
                case CourtZone.FarLeft:
                    return "Дальний: слева";
                case CourtZone.FarCenter:
                    return "Дальний: центр";
                case CourtZone.FarRight:
                    return "Дальний: справа";
                case CourtZone.FreeThrow:
                    return "Штрафные";
                default:
                    return zone.ToString();
            }
        }

        /// <summary>
        /// Возвращает русское название игровой позиции.
        /// </summary>
        /// <param name="position">Позиция игрока.</param>
        public static string ToRussian(this PlayerPosition position)
        {
            switch (position)
            {
                case PlayerPosition.PointGuard:
                    return "Разыгрывающий защитник";
                case PlayerPosition.ShootingGuard:
                    return "Атакующий защитник";
                case PlayerPosition.SmallForward:
                    return "Лёгкий форвард";
                case PlayerPosition.PowerForward:
                    return "Тяжёлый форвард";
                case PlayerPosition.Center:
                    return "Центровой";
                default:
                    return position.ToString();
            }
        }

        /// <summary>
        /// Возвращает короткое обозначение позиции (PG, SG, SF, PF, C).
        /// </summary>
        /// <param name="position">Позиция игрока.</param>
        public static string ToShortName(this PlayerPosition position)
        {
            switch (position)
            {
                case PlayerPosition.PointGuard:
                    return "PG";
                case PlayerPosition.ShootingGuard:
                    return "SG";
                case PlayerPosition.SmallForward:
                    return "SF";
                case PlayerPosition.PowerForward:
                    return "PF";
                case PlayerPosition.Center:
                    return "C";
                default:
                    return position.ToString();
            }
        }

        /// <summary>
        /// Возвращает русское название вида розыгрыша.
        /// </summary>
        /// <param name="category">Вид розыгрыша.</param>
        public static string ToRussian(this PlayCategory category)
        {
            switch (category)
            {
                case PlayCategory.PickAndRoll:
                    return "Пик-н-ролл";
                case PlayCategory.Motion:
                    return "Моушн";
                case PlayCategory.Isolation:
                    return "Изоляция";
                case PlayCategory.SetPlay:
                    return "Комбинация";
                case PlayCategory.OutOfBounds:
                    return "Вбрасывание";
                default:
                    return category.ToString();
            }
        }
    }
}
