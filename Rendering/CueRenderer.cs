using Ball2D;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace billiards_wpf_.Rendering
{
    internal class CueRenderer
    {
        private readonly Canvas _canvas;

        private Canvas _cueVisual;
        private RotateTransform _cueRotation;   //поворот кия

        private const double CueLength = 240;   //длина кия 
        private const double CueHeight = 12;    //высота холста кия

        public CueRenderer(Canvas canvas)
        {
            _canvas = canvas;
        }

        public void Create()
        {
            _cueVisual = new Canvas
            {
                Width = CueLength,
                Height = CueHeight,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };

            //деревянная часть кия
            var shaft = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, 1),
                    new Point(CueLength - 8, 4),
                    new Point(CueLength - 8, 8),
                    new Point(0, 11)
                },

                Fill = new LinearGradientBrush(
                    Color.FromRgb(235, 210, 165),
                    Color.FromRgb(145, 105, 55),
                    90)
            };

            //тёмная рукоять
            var handle = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, 1),
                    new Point(80, 2),
                    new Point(80, 10),
                    new Point(0, 11)
                },

                Fill = Brushes.SaddleBrown
            };

            //наконечник
            var ferrule = new Rectangle
            {
                Width = 6,
                Height = 4,
                Fill = Brushes.Ivory
            };

            Canvas.SetLeft(ferrule, CueLength - 8);
            Canvas.SetTop(ferrule, 4);

            //наклейка
            var tip = new Rectangle
            {
                Width = 2,
                Height = 4,
                Fill = Brushes.SteelBlue
            };

            Canvas.SetLeft(tip, CueLength - 2);
            Canvas.SetTop(tip, 4);

            _cueVisual.Children.Add(shaft);
            _cueVisual.Children.Add(handle);
            _cueVisual.Children.Add(ferrule);
            _cueVisual.Children.Add(tip);

            _cueRotation = new RotateTransform(0, CueLength, CueHeight / 2);

            _cueVisual.RenderTransform = _cueRotation;

            _canvas.Children.Add(_cueVisual);
        }

        public void Hide()
        {
            if (_cueVisual != null)
            {
                _cueVisual.Visibility = Visibility.Collapsed;
            }
        }

        public void Update(Ball ball,
            CustomVector2 direction,
            float gap)
        {
            if (_cueVisual == null)
                return;

            if (ball == null || direction.LengthSquared() < 0.00000001f)
            {
                Hide();
                return;
            }

            direction = direction.Normalized();

            float distance = ball.Radius + gap;

            CustomVector2 tipPosition = ball.Position - direction * distance;

            double angle = Math.Atan2(direction.Y, direction.X) * 180.0 / Math.PI;

            Canvas.SetLeft(_cueVisual, tipPosition.X - CueLength);
            Canvas.SetTop(_cueVisual, tipPosition.Y - CueHeight / 2);

            _cueRotation.Angle = angle;

            _cueVisual.Visibility = Visibility.Visible;
        }
    }
}