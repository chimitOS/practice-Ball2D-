using billiards_wpf_.Physics;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace billiards_wpf_.Rendering
{
    internal class TableRenderer
    {
        private readonly Canvas _canvas;

        private Rectangle _tableVisual;

        private ImageBrush _feltBrush;
        private ImageBrush _iceBrush;
        private ImageBrush _sandBrush;
        private ImageBrush _woodBrush;

        private const float FrameThickness = 36f;
        private const double RailWidth = 14.0;

        public TableRenderer(Canvas canvas)
        {
            _canvas = canvas;
            InitializeTableBrushes();
        }

        public void Create(BilliardTable table, IReadOnlyList<Ball2D.Line> lines)
        {
            CreateTableFrame(table, FrameThickness);
            CreateTableSurface(table);
            CreateRailVisuals(table, lines, RailWidth);
            CreatePocketVisuals(table);
            CreateRailMarkers(table, FrameThickness, RailWidth);
        }

        //отрисовка деревянной рамы
        private void CreateTableFrame(BilliardTable table, float frameThickness)
        {
            var frameVisual = new Rectangle
            {
                Width = table.Width + frameThickness * 2,
                Height = table.Height + frameThickness * 2,
                RadiusX = 22,
                RadiusY = 22,
                Fill = _woodBrush,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(frameVisual, table.Left - frameThickness);
            Canvas.SetTop(frameVisual, table.Top - frameThickness);

            _canvas.Children.Add(frameVisual);
        }

        //отрисовка игровой поверхности
        private void CreateTableSurface(BilliardTable table)
        {
            _tableVisual = new Rectangle
            {
                Width = table.Width,
                Height = table.Height,
                Fill = Brushes.DarkGreen
            };

            Canvas.SetLeft(_tableVisual, table.Left);
            Canvas.SetTop(_tableVisual, table.Top);

            _canvas.Children.Add(_tableVisual);
        }

        //отрисовка бортов
        private void CreateRailVisuals(BilliardTable table, IReadOnlyList<Ball2D.Line> lines, double railWidth)
        {
            foreach (var line in lines)
            {
                float offsetX = 0f;
                float offsetY = 0f;

                if (line.Start.Y == line.End.Y)
                {
                    if (line.Start.Y == table.Top)
                    {
                        offsetY = -1f;
                    }
                    else if (line.Start.Y == table.Bottom)
                    {
                        offsetY = 1f;
                    }
                }
                else if (line.Start.X == line.End.X)
                {
                    if (line.Start.X == table.Left)
                    {
                        offsetX = -1f;
                    }
                    else if (line.Start.X == table.Right)
                    {
                        offsetX = 1f;
                    }
                }

                Point start = new Point(line.Start.X, line.Start.Y);
                Point end = new Point(line.End.X, line.End.Y);

                Vector tangent = end - start;
                tangent.Normalize();

                Vector outward = new Vector(offsetX, offsetY);

                const double jawWidth = 14;

                //создание градиентной кисти
                var railBrush = new LinearGradientBrush
                {
                    StartPoint = new Point(0.5 + offsetX * 0.5, 0.5 + offsetY * 0.5),

                    EndPoint = new Point(0.5 - offsetX * 0.5, 0.5 - offsetY * 0.5)
                };

                railBrush.GradientStops.Add(new GradientStop(Color.FromRgb(20, 50, 25), 0.0));
                railBrush.GradientStops.Add(new GradientStop(Color.FromRgb(35, 100, 40), 0.4));
                railBrush.GradientStops.Add(new GradientStop(Color.FromRgb(15, 55, 20), 1.0));

                var rubberRail = new Polygon
                {
                    Points = new PointCollection
                    {
                        start,
                        end,
                        end + outward * railWidth + tangent * jawWidth,
                        start + outward * railWidth - tangent * jawWidth
                    },
                    Fill = railBrush,
                    IsHitTestVisible = false
                };

                _canvas.Children.Add(rubberRail);

                var railHighlight = new System.Windows.Shapes.Line
                {
                    X1 = line.Start.X + offsetX * 1f,
                    Y1 = line.Start.Y + offsetY * 1f,
                    X2 = line.End.X + offsetX * 1f,
                    Y2 = line.End.Y + offsetY * 1f,

                    Stroke = new SolidColorBrush(Color.FromArgb(110, 115, 160, 100)),
                    StrokeThickness = 1,

                    StrokeStartLineCap = PenLineCap.Flat,
                    StrokeEndLineCap = PenLineCap.Flat,

                    IsHitTestVisible = false
                };

                _canvas.Children.Add(railHighlight);
            }
        }

        //отрисовка луз
        private void CreatePocketVisuals(BilliardTable table)
        {
            foreach (var pocketsPos in table.Pockets)
            {
                float radius = table.PocketRadius;

                var pocketDepthBrush = new RadialGradientBrush
                {
                    Center = new Point(0.5, 0.5),
                    GradientOrigin = new Point(0.4, 0.3),
                    RadiusX = 0.7,
                    RadiusY = 0.7
                };

                pocketDepthBrush.GradientStops.Add(new GradientStop(Color.FromRgb(32, 32, 32), 0.0));
                pocketDepthBrush.GradientStops.Add(new GradientStop(Color.FromRgb(9, 9, 9), 0.5));
                pocketDepthBrush.GradientStops.Add(new GradientStop(Colors.Black, 1.0));

                pocketDepthBrush.Freeze();

                var pocket = new Ellipse
                {
                    Width = radius * 2,
                    Height = radius * 2,

                    Fill = pocketDepthBrush,
                    Stroke = Brushes.DarkSlateGray,
                    StrokeThickness = 1.5,

                    IsHitTestVisible = false
                };

                Canvas.SetLeft(pocket, pocketsPos.X - radius);
                Canvas.SetTop(pocket, pocketsPos.Y - radius);

                _canvas.Children.Add(pocket);

                //сетка
                var netCanvas = new Canvas
                {
                    Width = radius * 2,
                    Height = radius * 2,
                    IsHitTestVisible = false,

                    Clip = new EllipseGeometry(
                        new Point(radius, radius),
                        radius - 2,
                        radius - 2)
                };

                float diameter = radius * 2;
                float spacing = 10f;

                for (float i = -diameter; i <= diameter; i += spacing)
                {
                    var line1 = new System.Windows.Shapes.Line
                    {
                        X1 = i,
                        Y1 = 0,
                        X2 = i + diameter,
                        Y2 = diameter,
                        Stroke = new SolidColorBrush(Color.FromRgb(140, 115, 85)),
                        StrokeThickness = 1.0,
                        Opacity = 0.6
                    };

                    var line2 = new System.Windows.Shapes.Line
                    {
                        X1 = i + diameter,
                        Y1 = 0,
                        X2 = i,
                        Y2 = diameter,
                        Stroke = Brushes.DarkGray,
                        StrokeThickness = 0.8,
                        Opacity = 0.45
                    };

                    netCanvas.Children.Add(line1);
                    netCanvas.Children.Add(line2);
                }

                //эффект глубины
                var shadowBrush = new RadialGradientBrush
                {
                    Center = new Point(0.5, 0.5),
                    GradientOrigin = new Point(0.5, 0.5),
                    RadiusX = 0.5,
                    RadiusY = 0.5
                };

                shadowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(20, 0, 0, 0), 0.0));
                shadowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(80, 0, 0, 0), 0.6));
                shadowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(240, 0, 0, 0), 1.0));

                var pocketShadow = new Ellipse
                {
                    Width = diameter,
                    Height = diameter,
                    Fill = shadowBrush,
                    IsHitTestVisible = false
                };

                netCanvas.Children.Add(pocketShadow);

                Canvas.SetLeft(netCanvas, pocketsPos.X - radius);
                Canvas.SetTop(netCanvas, pocketsPos.Y - radius);

                _canvas.Children.Add(netCanvas);
            }
        }
        private void CreateRailMarkers(BilliardTable table, double frameThickness, double railWidth)
        {
            double offset = (frameThickness + railWidth) / 2;

            double stepX = table.Width / 8.0;
            double stepY = table.Height / 4.0;

            //верхняя и нижняя стороны
            for (int i = 1; i < 8; i++)
            {
                if (i == 4) continue;

                double x = table.Left + i * stepX;

                CreateRailMarker(x, table.Top - offset);
                CreateRailMarker(x, table.Bottom + offset);
            }

            //левая и правая стороны
            for (int i = 1; i < 4; i++)
            {
                double y = table.Top + i * stepY;

                CreateRailMarker(table.Left - offset, y);
                CreateRailMarker(table.Right + offset, y);
            }
        }

        private void CreateRailMarker(double x, double y)
        {
            const double size = 3.5;

            var pearlBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };

            pearlBrush.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 245), 0.0));
            pearlBrush.GradientStops.Add(new GradientStop(Color.FromRgb(215, 225, 220), 0.5));
            pearlBrush.GradientStops.Add(new GradientStop(Color.FromRgb(160, 170, 175), 1.0));

            var marker = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(size, 0),
                    new Point(size * 2, size),
                    new Point(size, size * 2),
                    new Point(0, size)
                },

                Fill = pearlBrush,
                Stroke = Brushes.Gray,
                StrokeThickness = 0.5,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(marker, x - size);
            Canvas.SetTop(marker, y - size);

            _canvas.Children.Add(marker);
        }

        private void InitializeTableBrushes()
        {
            _feltBrush = CreateTextureBrush("pack://application:,,,/Assets/Textures/cloth.jpg");
            _iceBrush = CreateTextureBrush("pack://application:,,,/Assets/Textures/ice.jpg");
            _sandBrush = CreateTextureBrush("pack://application:,,,/Assets/Textures/sand.jpg");
            _woodBrush = CreateTextureBrush("pack://application:,,,/Assets/Textures/wood.png");

            _woodBrush.Viewport = new Rect(0, 0, 320, 160);
            _woodBrush.TileMode = TileMode.FlipXY;
        }

        private ImageBrush CreateTextureBrush(string uri)
        {
            return new ImageBrush
            {
                ImageSource = new BitmapImage(new Uri(uri, UriKind.Absolute)),
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 200, 200),
                ViewportUnits = BrushMappingMode.Absolute,
                Stretch = Stretch.Fill
            };
        }
        public void UpdateAppearance(SurfaceMaterial material)
        {
            if (_tableVisual == null)
                return;

            switch (material)
            {
                case SurfaceMaterial.Felt:
                    _tableVisual.Fill = _feltBrush;
                    break;

                case SurfaceMaterial.Ice:
                    _tableVisual.Fill = _iceBrush;
                    break;

                case SurfaceMaterial.Sand:
                    _tableVisual.Fill = _sandBrush;
                    break;
            }
        }
    }
}