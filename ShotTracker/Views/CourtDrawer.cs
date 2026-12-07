using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ShotTracker.Models;

namespace ShotTracker.Views
{
    /// <summary>
    /// Рисует баскетбольную площадку и броски на элементе Canvas.
    /// Переводит метры площадки в пиксели экрана и обратно.
    /// Используется в окне отметки бросков и в окне статистики.
    /// </summary>
    public static class CourtDrawer
    {
        /// <summary>Сколько пикселей в одном метре.</summary>
        public const double Scale = 34;

        /// <summary>Отступ вокруг площадки в метрах (чтобы можно было кликнуть «за линией»).</summary>
        public const double Margin = 1;

        private static readonly Brush OutsideBrush = new SolidColorBrush(Color.FromRgb(0x24, 0x30, 0x42));
        private static readonly Brush FloorBrush = new SolidColorBrush(Color.FromRgb(0xE3, 0xB7, 0x7E));
        private static readonly Brush PaintBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0x6F, 0x3B));
        private static readonly Brush LineBrush = Brushes.White;
        private static readonly Brush MadeBrush = new SolidColorBrush(Color.FromRgb(0x2B, 0x8A, 0x3E));
        private static readonly Brush MissBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0x2A, 0x2A));

        /// <summary>
        /// Карта зон: для каждого пикселя площадки — его зона.
        /// Считается один раз и потом переиспользуется (кэш).
        /// </summary>
        private static CourtZone[,] _zoneMap;

        /// <summary>Масштаб экрана, для которого посчитана карта зон.</summary>
        private static double _zoneMapScale;

        /// <summary>Ширина холста в пикселях.</summary>
        public static double CanvasWidth => (CourtGeometry.Width + 2 * Margin) * Scale;

        /// <summary>Высота холста в пикселях.</summary>
        public static double CanvasHeight => (CourtGeometry.Length + 2 * Margin) * Scale;

        /// <summary>
        /// Переводит точку площадки (метры) в точку на экране (пиксели).
        /// </summary>
        public static Point ToCanvas(CourtPoint point)
        {
            return new Point((point.X + Margin) * Scale, (point.Y + Margin) * Scale);
        }

        /// <summary>
        /// Переводит точку на экране (пиксели) в точку площадки (метры),
        /// округляя до сантиметров.
        /// </summary>
        public static CourtPoint ToCourt(Point point)
        {
            double x = Math.Round(point.X / Scale - Margin, 2);
            double y = Math.Round(point.Y / Scale - Margin, 2);
            return new CourtPoint(x, y);
        }

        /// <summary>
        /// Очищает холст и рисует на нём площадку: паркет, краску,
        /// круг штрафного, трёхочковую линию, щит и кольцо.
        /// </summary>
        public static void DrawCourt(Canvas canvas)
        {
            canvas.Children.Clear();
            canvas.Width = CanvasWidth;
            canvas.Height = CanvasHeight;
            canvas.Background = OutsideBrush;

            // Паркет и границы площадки.
            AddRectangle(canvas, 0, 0, CourtGeometry.Width, CourtGeometry.Length, FloorBrush);

            // Краска.
            double paintLeft = CourtGeometry.BasketX - CourtGeometry.PaintWidth / 2;
            AddRectangle(canvas, paintLeft, 0, CourtGeometry.PaintWidth, CourtGeometry.FreeThrowLineY, PaintBrush);

            // Круг штрафного броска.
            double radius = CourtGeometry.FreeThrowCircleRadius;
            var circle = new Ellipse
            {
                Width = 2 * radius * Scale,
                Height = 2 * radius * Scale,
                Stroke = LineBrush,
                StrokeThickness = 2
            };
            Point circleTopLeft = ToCanvas(new CourtPoint(CourtGeometry.BasketX - radius, CourtGeometry.FreeThrowLineY - radius));
            Canvas.SetLeft(circle, circleTopLeft.X);
            Canvas.SetTop(circle, circleTopLeft.Y);
            canvas.Children.Add(circle);

            DrawThreePointLine(canvas);

            // Щит (1,2 м от лицевой, ширина 1,8 м).
            AddLine(canvas,
                new CourtPoint(CourtGeometry.BasketX - 0.9, 1.2),
                new CourtPoint(CourtGeometry.BasketX + 0.9, 1.2),
                3);

            // Кольцо (диаметр 0,45 м).
            var rim = new Ellipse
            {
                Width = 0.45 * Scale,
                Height = 0.45 * Scale,
                Stroke = Brushes.OrangeRed,
                StrokeThickness = 3
            };
            Point rimTopLeft = ToCanvas(new CourtPoint(CourtGeometry.BasketX - 0.225, CourtGeometry.BasketY - 0.225));
            Canvas.SetLeft(rim, rimTopLeft.X);
            Canvas.SetTop(rim, rimTopLeft.Y);
            canvas.Children.Add(rim);
        }

        /// <summary>
        /// Рисует поверх площадки слой зон: каждый пиксель закрашивается цветом своей зоны,
        /// а границы между зонами обводятся линией. Картинка строится попиксельно в WriteableBitmap.
        /// </summary>
        /// <param name="canvas">Холст с уже нарисованной площадкой.</param>
        /// <param name="getFill">Функция, которая по зоне возвращает цвет заливки.</param>
        /// <param name="outlineColor">Цвет границ между зонами.</param>
        public static void AddZoneLayer(Canvas canvas, Func<CourtZone, Color> getFill, Color outlineColor)
        {
            // Если в Windows включено масштабирование (125%, 150%...), строим картинку
            // в реальных пикселях экрана — иначе она растянется и будет размытой.
            double pixelScale = VisualTreeHelper.GetDpi(canvas).DpiScaleX;

            CourtZone[,] zones = GetZoneMap(pixelScale);
            int width = zones.GetLength(0);
            int height = zones.GetLength(1);

            var fillCache = new Dictionary<CourtZone, int>();
            int outline = ToBgra(outlineColor);
            var pixels = new int[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    CourtZone zone = zones[x, y];
                    bool isBorder = (x + 1 < width && zones[x + 1, y] != zone)
                        || (y + 1 < height && zones[x, y + 1] != zone);

                    if (isBorder)
                    {
                        pixels[y * width + x] = outline;
                        continue;
                    }

                    if (!fillCache.TryGetValue(zone, out int color))
                    {
                        color = ToBgra(getFill(zone));
                        fillCache[zone] = color;
                    }

                    pixels[y * width + x] = color;
                }
            }

            var bitmap = new WriteableBitmap(width, height, 96 * pixelScale, 96 * pixelScale, PixelFormats.Bgra32, null);
            bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);

            var image = new Image
            {
                Source = bitmap,
                Width = CourtGeometry.Width * Scale,
                Height = CourtGeometry.Length * Scale,
                IsHitTestVisible = false
            };

            // Без сглаживания при выводе — границы зон остаются чёткими.
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);

            Point topLeft = ToCanvas(new CourtPoint(0, 0));
            Canvas.SetLeft(image, topLeft.X);
            Canvas.SetTop(image, topLeft.Y);
            canvas.Children.Add(image);
        }

        /// <summary>
        /// Рисует бросок: зелёный кружок — попадание, красный крестик — промах.
        /// Выделенный бросок обводится жёлтым кольцом.
        /// </summary>
        public static void DrawShot(Canvas canvas, Shot shot, bool isHighlighted)
        {
            Point center = ToCanvas(shot.Position);
            const double size = 12;

            if (isHighlighted)
            {
                var ring = new Ellipse
                {
                    Width = size + 12,
                    Height = size + 12,
                    Stroke = Brushes.Yellow,
                    StrokeThickness = 3
                };
                Canvas.SetLeft(ring, center.X - (size + 12) / 2);
                Canvas.SetTop(ring, center.Y - (size + 12) / 2);
                canvas.Children.Add(ring);
            }

            if (shot.IsMade)
            {
                var dot = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = MadeBrush,
                    Stroke = Brushes.White,
                    StrokeThickness = 1.5
                };
                Canvas.SetLeft(dot, center.X - size / 2);
                Canvas.SetTop(dot, center.Y - size / 2);
                canvas.Children.Add(dot);
            }
            else
            {
                double half = size / 2;
                canvas.Children.Add(new Line
                {
                    X1 = center.X - half, Y1 = center.Y - half,
                    X2 = center.X + half, Y2 = center.Y + half,
                    Stroke = MissBrush, StrokeThickness = 3
                });
                canvas.Children.Add(new Line
                {
                    X1 = center.X - half, Y1 = center.Y + half,
                    X2 = center.X + half, Y2 = center.Y - half,
                    Stroke = MissBrush, StrokeThickness = 3
                });
            }
        }

        /// <summary>
        /// Возвращает карту зон (зона для каждого пикселя площадки).
        /// Вычисляется при первом вызове и при смене масштаба экрана, потом берётся из кэша.
        /// </summary>
        /// <param name="pixelScale">Масштаб экрана (1 — 100%, 1.25 — 125% и т.д.).</param>
        private static CourtZone[,] GetZoneMap(double pixelScale)
        {
            if (_zoneMap != null && _zoneMapScale == pixelScale)
            {
                return _zoneMap;
            }

            double pixelsPerMeter = Scale * pixelScale;
            int width = (int)Math.Round(CourtGeometry.Width * pixelsPerMeter);
            int height = (int)Math.Round(CourtGeometry.Length * pixelsPerMeter);
            var zones = new CourtZone[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    // Берём центр пикселя и переводим его в метры.
                    var point = new CourtPoint((x + 0.5) / pixelsPerMeter, (y + 0.5) / pixelsPerMeter);
                    zones[x, y] = CourtGeometry.GetFieldGoalZone(point);
                }
            }

            _zoneMap = zones;
            _zoneMapScale = pixelScale;
            return _zoneMap;
        }

        /// <summary>
        /// Упаковывает цвет в одно число в формате BGRA (так хранятся пиксели в WriteableBitmap).
        /// </summary>
        private static int ToBgra(Color color)
        {
            return (color.A << 24) | (color.R << 16) | (color.G << 8) | color.B;
        }

        /// <summary>
        /// Рисует трёхочковую линию: два прямых участка в углах и дугу между ними.
        /// </summary>
        private static void DrawThreePointLine(Canvas canvas)
        {
            double leftX = CourtGeometry.CornerThreeOffset;
            double rightX = CourtGeometry.Width - CourtGeometry.CornerThreeOffset;
            double endY = CourtGeometry.CornerThreeEndY;
            double arcRadius = CourtGeometry.ThreePointRadius * Scale;

            var figure = new PathFigure { StartPoint = ToCanvas(new CourtPoint(leftX, 0)) };
            figure.Segments.Add(new LineSegment(ToCanvas(new CourtPoint(leftX, endY)), true));
            // Концы дуги лежат ниже кольца, поэтому дуга меньше половины окружности
            // (isLargeArc = false). Иначе WPF построит дугу с другим центром.
            figure.Segments.Add(new ArcSegment(
                ToCanvas(new CourtPoint(rightX, endY)),
                new Size(arcRadius, arcRadius),
                0,
                false,
                SweepDirection.Counterclockwise,
                true));
            figure.Segments.Add(new LineSegment(ToCanvas(new CourtPoint(rightX, 0)), true));

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);

            // Path указан полностью, потому что в .NET есть ещё класс System.IO.Path.
            canvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = geometry,
                Stroke = LineBrush,
                StrokeThickness = 2
            });
        }

        /// <summary>
        /// Добавляет прямоугольник с белой обводкой (координаты в метрах).
        /// </summary>
        private static void AddRectangle(Canvas canvas, double x, double y, double width, double height, Brush fill)
        {
            var rectangle = new Rectangle
            {
                Width = width * Scale,
                Height = height * Scale,
                Fill = fill,
                Stroke = LineBrush,
                StrokeThickness = 2
            };
            Point topLeft = ToCanvas(new CourtPoint(x, y));
            Canvas.SetLeft(rectangle, topLeft.X);
            Canvas.SetTop(rectangle, topLeft.Y);
            canvas.Children.Add(rectangle);
        }

        /// <summary>
        /// Добавляет линию между двумя точками площадки.
        /// </summary>
        private static void AddLine(Canvas canvas, CourtPoint from, CourtPoint to, double thickness)
        {
            Point start = ToCanvas(from);
            Point end = ToCanvas(to);
            canvas.Children.Add(new Line
            {
                X1 = start.X, Y1 = start.Y,
                X2 = end.X, Y2 = end.Y,
                Stroke = LineBrush,
                StrokeThickness = thickness
            });
        }
    }
}
