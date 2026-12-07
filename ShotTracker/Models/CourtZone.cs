namespace ShotTracker.Models
{
    /// <summary>
    /// Зоны баскетбольной площадки, по которым считается статистика.
    /// «Левая» и «правая» — если смотреть на площадку так, как она нарисована в приложении.
    /// </summary>
    public enum CourtZone
    {
        /// <summary>Под кольцом — ближние броски в краске.</summary>
        UnderBasket,

        /// <summary>Средняя дистанция: левая сторона у лицевой линии.</summary>
        LeftBaseline,

        /// <summary>Средняя дистанция: правая сторона у лицевой линии.</summary>
        RightBaseline,

        /// <summary>Средняя дистанция: левый фланг (локоть).</summary>
        LeftWingMidRange,

        /// <summary>Средняя дистанция: правый фланг (локоть).</summary>
        RightWingMidRange,

        /// <summary>Средняя дистанция по центру (штрафная, верх краски).</summary>
        CenterMidRange,

        /// <summary>Трёхочковые из левого угла.</summary>
        LeftCornerThree,

        /// <summary>Трёхочковые из правого угла.</summary>
        RightCornerThree,

        /// <summary>Трёхочковые с левого фланга.</summary>
        LeftWingThree,

        /// <summary>Трёхочковые с правого фланга.</summary>
        RightWingThree,

        /// <summary>Трёхочковые по центру (верх дуги).</summary>
        TopThree,

        /// <summary>Дальние броски слева.</summary>
        FarLeft,

        /// <summary>Дальние броски по центру.</summary>
        FarCenter,

        /// <summary>Дальние броски справа.</summary>
        FarRight,

        /// <summary>Штрафные броски.</summary>
        FreeThrow
    }
}
