using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ShotTracker.Models;
using ShotTracker.Services;

namespace ShotTracker.Views
{
    /// <summary>
    /// Рисует баскетбольную площадку и броски на элементе Canvas.
    /// Переводит метры площадки в пиксели экрана и обратно.
    /// Используется в окне отметки бросков, в окне статистики и в окне сравнения игроков.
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
        private static readonly Brush AccentBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x7A, 0x1A));
        private static readonly Brush DefenseBrush = new SolidColorBrush(Color.FromRgb(0x18, 0x20, 0x2B));
        private static readonly Brush BallBrush = new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C));

        /// <summary>Радиус фишки игрока на тактической доске, в метрах.</summary>
        public const double TokenRadius = 0.4;

        /// <summary>Диаметр мяча на тактической доске, в метрах.</summary>
        public const double BallDiameter = 0.3;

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

            AddRectangle(canvas, 0, 0, CourtGeometry.Width, CourtGeometry.Length, FloorBrush);

            double paintLeft = CourtGeometry.BasketX - CourtGeometry.PaintWidth / 2;
            AddRectangle(canvas, paintLeft, 0, CourtGeometry.PaintWidth, CourtGeometry.FreeThrowLineY, PaintBrush);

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

            AddLine(canvas,
                new CourtPoint(CourtGeometry.BasketX - 0.9, 1.2),
                new CourtPoint(CourtGeometry.BasketX + 0.9, 1.2),
                3);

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

            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);

            Point topLeft = ToCanvas(new CourtPoint(0, 0));
            Canvas.SetLeft(image, topLeft.X);
            Canvas.SetTop(image, topLeft.Y);
            canvas.Children.Add(image);
        }

        /// <summary>
        /// Рисует тепловую карту: площадку, где каждая зона закрашена цветом по проценту попаданий.
        /// В зонах, где были броски, пишет процент и «попал/бросил».
        /// Общий метод для окна статистики и окна сравнения игроков.
        /// </summary>
        /// <param name="canvas">Холст для рисования.</param>
        /// <param name="zoneStats">Попытки и попадания по зонам.</param>
        public static void DrawZoneHeatMap(Canvas canvas, IReadOnlyDictionary<CourtZone, ShotCounter> zoneStats)
        {
            DrawCourt(canvas);
            AddZoneLayer(
                canvas,
                zone => GetZoneColor(zoneStats[zone]),
                Color.FromArgb(150, 36, 48, 66));

            foreach (KeyValuePair<CourtZone, ShotCounter> pair in zoneStats)
            {
                if (pair.Key == CourtZone.FreeThrow || pair.Value.Attempts == 0)
                {
                    continue;
                }

                AddZoneLabel(canvas, pair.Key, $"{pair.Value.Percentage:F0}%\n{pair.Value.Made}/{pair.Value.Attempts}");
            }
        }

        /// <summary>
        /// Рисует карту разницы двух игроков: зона красится в цвет того, кто в ней лучше
        /// (оранжевый — первый, синий — второй, серый — примерно одинаково,
        /// почти прозрачный — мало данных). В зоне пишется разница: «+17», «−8» или «—».
        /// </summary>
        /// <param name="canvas">Холст для рисования.</param>
        /// <param name="zones">Сравнение по зонам (из PlayerComparison.Zones).</param>
        public static void DrawZoneDifferenceMap(Canvas canvas, IEnumerable<ZoneComparison> zones)
        {
            var byZone = new Dictionary<CourtZone, ZoneComparison>();
            foreach (ZoneComparison zone in zones)
            {
                byZone[zone.Zone] = zone;
            }

            DrawCourt(canvas);
            AddZoneLayer(
                canvas,
                zone => GetDifferenceColor(byZone[zone]),
                Color.FromArgb(150, 36, 48, 66));

            foreach (ZoneComparison zone in byZone.Values)
            {
                bool hasShots = zone.First.Attempts > 0 || zone.Second.Attempts > 0;
                if (zone.Zone == CourtZone.FreeThrow || !hasShots)
                {
                    continue;
                }

                AddZoneLabel(canvas, zone.Zone, zone.DifferenceText);
            }
        }

        /// <summary>
        /// Включает сглаживание слоя зон. Нужно, когда площадка показывается уменьшенной
        /// (внутри Viewbox): без сглаживания тонкие границы зон после уменьшения рвутся на точки.
        /// </summary>
        /// <param name="canvas">Холст с уже нарисованным слоем зон.</param>
        public static void UseSmoothScaling(Canvas canvas)
        {
            foreach (UIElement child in canvas.Children)
            {
                if (child is Image image)
                {
                    RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
                }
            }
        }

        /// <summary>
        /// Добавляет подпись (белую плашку с текстом) в центр зоны.
        /// </summary>
        /// <param name="canvas">Холст с площадкой.</param>
        /// <param name="zone">Зона, в которую ставится подпись.</param>
        /// <param name="text">Текст подписи.</param>
        public static void AddZoneLabel(Canvas canvas, CourtZone zone, string text)
        {
            var label = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(225, 255, 255, 255)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(5, 1, 5, 1),
                IsHitTestVisible = false,
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    TextAlignment = TextAlignment.Center,
                    Foreground = Brushes.Black
                }
            };

            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Point center = ToCanvas(CourtGeometry.GetZoneLabelPoint(zone));
            Canvas.SetLeft(label, center.X - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, center.Y - label.DesiredSize.Height / 2);
            canvas.Children.Add(label);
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
        /// Рисует фишку игрока на тактической доске.
        /// Нападение — оранжевый кружок с белым номером, защита — тёмный крестик с маленьким номером.
        /// </summary>
        /// <param name="canvas">Холст с площадкой.</param>
        /// <param name="token">Фишка.</param>
        /// <param name="hasBall">Нарисовать ли рядом мяч.</param>
        /// <param name="isHighlighted">Выделить ли фишку (её сейчас тянут мышью).</param>
        public static void DrawToken(Canvas canvas, PlayerToken token, bool hasBall, bool isHighlighted)
        {
            Point center = ToCanvas(token.Position);
            double size = 2 * TokenRadius * Scale;

            if (token.Side == TeamSide.Offense)
            {
                var circle = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = AccentBrush,
                    Stroke = isHighlighted ? Brushes.Yellow : Brushes.White,
                    StrokeThickness = isHighlighted ? 3 : 2
                };
                Canvas.SetLeft(circle, center.X - size / 2);
                Canvas.SetTop(circle, center.Y - size / 2);
                canvas.Children.Add(circle);

                AddCenteredText(canvas, token.Number.ToString(), center, 14, Brushes.White);
            }
            else
            {
                double half = size * 0.35;
                Brush stroke = isHighlighted ? Brushes.Yellow : DefenseBrush;
                canvas.Children.Add(new Line
                {
                    X1 = center.X - half, Y1 = center.Y - half,
                    X2 = center.X + half, Y2 = center.Y + half,
                    Stroke = stroke, StrokeThickness = 4,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
                });
                canvas.Children.Add(new Line
                {
                    X1 = center.X - half, Y1 = center.Y + half,
                    X2 = center.X + half, Y2 = center.Y - half,
                    Stroke = stroke, StrokeThickness = 4,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
                });

                AddCenteredText(canvas, token.Number.ToString(), new Point(center.X + half + 5, center.Y + half), 10, DefenseBrush);
            }

            if (hasBall)
            {
                DrawBall(canvas, token.Position);
            }
        }

        /// <summary>
        /// Рисует мяч у игрока: маленький кружок сверху справа от фишки.
        /// Отдельный метод нужен для анимации, где мяч летит отдельно от игроков.
        /// </summary>
        /// <param name="canvas">Холст.</param>
        /// <param name="playerPosition">Центр фишки игрока с мячом.</param>
        public static void DrawBall(Canvas canvas, CourtPoint playerPosition)
        {
            Point center = ToCanvas(playerPosition);
            double size = BallDiameter * Scale;
            double offset = TokenRadius * Scale * 0.85;

            var ball = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = BallBrush,
                Stroke = DefenseBrush,
                StrokeThickness = 1.5
            };
            Canvas.SetLeft(ball, center.X + offset - size / 2);
            Canvas.SetTop(ball, center.Y - offset - size / 2);
            canvas.Children.Add(ball);
        }

        /// <summary>
        /// Рисует стрелку действия. Как именно — решает стиль, который даёт само действие (action.Style):
        /// линия сплошная, пунктир или зигзаг; на конце — наконечник или черта заслона.
        /// Начало стрелки отступает от центра фишки, чтобы линия не залезала под кружок.
        /// </summary>
        /// <param name="canvas">Холст с площадкой.</param>
        /// <param name="action">Действие.</param>
        public static void DrawAction(Canvas canvas, CourtAction action)
        {
            Point from = ToCanvas(action.From);
            Point to = ToCanvas(action.To);
            Vector direction = to - from;
            double length = direction.Length;
            if (length < 1)
            {
                return;
            }

            direction.Normalize();
            Point start = from + direction * Math.Min(TokenRadius * Scale, length / 2);
            ArrowStyle style = action.Style;

            switch (style.Line)
            {
                case LineKind.Dashed:
                    canvas.Children.Add(CreateActionLine(start, to, new DoubleCollection { 4, 3 }));
                    break;
                case LineKind.Zigzag:
                    canvas.Children.Add(CreateZigzag(start, to, direction));
                    break;
                default:
                    canvas.Children.Add(CreateActionLine(start, to, null));
                    break;
            }

            if (style.End == EndKind.Bar)
            {
                var normal = new Vector(-direction.Y, direction.X);
                double half = 0.3 * Scale;
                canvas.Children.Add(CreateActionLine(to - normal * half, to + normal * half, null));
            }
            else
            {
                double headLength = 0.35 * Scale;
                canvas.Children.Add(CreateActionLine(to, to - Rotate(direction, 30) * headLength, null));
                canvas.Children.Add(CreateActionLine(to, to - Rotate(direction, -30) * headLength, null));
            }
        }

        /// <summary>
        /// Создаёт отрезок стрелки (тёмная линия). dashes — пунктир или null для сплошной.
        /// </summary>
        private static Line CreateActionLine(Point from, Point to, DoubleCollection dashes)
        {
            return new Line
            {
                X1 = from.X, Y1 = from.Y,
                X2 = to.X, Y2 = to.Y,
                Stroke = DefenseBrush,
                StrokeThickness = 2.5,
                StrokeDashArray = dashes,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                IsHitTestVisible = false
            };
        }

        /// <summary>
        /// Создаёт линию-зигзаг (ведение): изломы через каждые 0,2 м с отклонением 0,15 м,
        /// последние 0,4 м — прямо, чтобы наконечник был ровным.
        /// </summary>
        private static Polyline CreateZigzag(Point start, Point end, Vector direction)
        {
            var normal = new Vector(-direction.Y, direction.X);
            Point zigEnd = end - direction * (0.4 * Scale);
            double zigLength = (zigEnd - start).Length;
            int count = Math.Max(2, (int)(zigLength / (0.2 * Scale)));
            double amplitude = 0.15 * Scale;

            var line = new Polyline
            {
                Stroke = DefenseBrush,
                StrokeThickness = 2.5,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false
            };

            line.Points.Add(start);
            if (Vector.Multiply(zigEnd - start, direction) > 0)
            {
                for (int i = 1; i < count; i++)
                {
                    double side = i % 2 == 0 ? -1 : 1;
                    line.Points.Add(start + direction * (zigLength * i / count) + normal * (amplitude * side));
                }

                line.Points.Add(zigEnd);
            }

            line.Points.Add(end);
            return line;
        }

        /// <summary>
        /// Поворачивает вектор на угол в градусах (для «усиков» наконечника стрелки).
        /// </summary>
        private static Vector Rotate(Vector vector, double degrees)
        {
            double radians = degrees * Math.PI / 180;
            double cos = Math.Cos(radians);
            double sin = Math.Sin(radians);
            return new Vector(vector.X * cos - vector.Y * sin, vector.X * sin + vector.Y * cos);
        }

        /// <summary>
        /// Добавляет текст так, чтобы его центр был в заданной точке.
        /// </summary>
        private static void AddCenteredText(Canvas canvas, string text, Point center, double fontSize, Brush foreground)
        {
            var label = new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                FontWeight = FontWeights.Bold,
                Foreground = foreground,
                IsHitTestVisible = false
            };
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label, center.X - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, center.Y - label.DesiredSize.Height / 2);
            canvas.Children.Add(label);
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
                    var point = new CourtPoint((x + 0.5) / pixelsPerMeter, (y + 0.5) / pixelsPerMeter);
                    zones[x, y] = CourtGeometry.GetFieldGoalZone(point);
                }
            }

            _zoneMap = zones;
            _zoneMapScale = pixelScale;
            return _zoneMap;
        }

        /// <summary>
        /// Цвет зоны на тепловой карте: если бросков не было — почти прозрачный, иначе — по проценту.
        /// </summary>
        private static Color GetZoneColor(ShotCounter counter)
        {
            if (counter.Attempts == 0)
            {
                return Color.FromArgb(40, 255, 255, 255);
            }

            return GetHeatColor(counter.Percentage);
        }

        /// <summary>
        /// Цвет зоны на карте разницы. Чем больше разница, тем насыщеннее цвет.
        /// </summary>
        private static Color GetDifferenceColor(ZoneComparison zone)
        {
            if (zone.Difference == null)
            {
                return Color.FromArgb(40, 255, 255, 255);
            }

            double difference = zone.Difference.Value;
            if (Math.Abs(difference) < PlayerComparison.NoticeableDifference)
            {
                return Color.FromArgb(140, 0x9A, 0xA5, 0xB4);
            }

            byte alpha = (byte)(90 + 110 * Math.Min(Math.Abs(difference), 30) / 30);
            return difference > 0
                ? Color.FromArgb(alpha, 0xFF, 0x7A, 0x1A)
                : Color.FromArgb(alpha, 0x3B, 0x82, 0xF6);
        }

        /// <summary>
        /// Цвет по проценту: 0% — красный, 50% — жёлтый, 100% — зелёный.
        /// </summary>
        private static Color GetHeatColor(double percentage)
        {
            double t = Math.Max(0, Math.Min(1, percentage / 100));
            byte red;
            byte green;

            if (t < 0.5)
            {
                red = 230;
                green = (byte)(230 * t * 2);
            }
            else
            {
                red = (byte)(230 * (1 - t) * 2);
                green = 200;
            }

            return Color.FromArgb(170, red, green, 40);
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
