using Ball2D;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace billiards_wpf_.Rendering
{
    internal class VelocityRenderer
    {
        private readonly Canvas _canvas;

        private readonly Dictionary<Ball, Polygon> _velocityVectors = new Dictionary<Ball, Polygon>();
        private readonly Dictionary<Ball, TextBlock> _velocityLabels = new Dictionary<Ball, TextBlock>();

        private const float VelocityArrowScale = 0.12f;

        public VelocityRenderer(Canvas canvas)
        {
            _canvas = canvas;
        }

        public void Create(Ball ball)
        {
            var vector = new Polygon
            {
                Fill = Brushes.Yellow,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            var label = new TextBlock
            {
                Foreground = Brushes.White,

                Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)),
                FontSize = 10,
                Width = 48,
                TextAlignment = TextAlignment.Center,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            Panel.SetZIndex(vector, 10);
            Panel.SetZIndex(label, 11);

            _velocityVectors.Add(ball, vector);
            _velocityLabels.Add(ball, label);

            _canvas.Children.Add(vector);
            _canvas.Children.Add(label);
        }

        public void Update(Ball ball, bool showVectors, bool showValues)
        {
            var vector = _velocityVectors[ball];
            var label = _velocityLabels[ball];

            float speed = ball.Velocity.Length();

            //отображение вектора скорости
            if (showVectors && speed > 0.01f)
            {
                CustomVector2 direction = ball.Velocity / speed;

                CustomVector2 normal = new CustomVector2(-direction.Y, direction.X);

                float length = speed * VelocityArrowScale;

                CustomVector2 start = ball.Position + direction * (ball.Radius + 2f);

                CustomVector2 end = start + direction * length;

                float headLength = Math.Min(7f, length * 0.55f);
                float headWidth = headLength * 0.5f;
                float shaftWidth = Math.Min(0.8f, headWidth * 0.5f);

                CustomVector2 neck = end - direction * headLength;

                CustomVector2 p1 = start + normal * shaftWidth;
                CustomVector2 p2 = neck + normal * shaftWidth;
                CustomVector2 p3 = neck + normal * headWidth;
                CustomVector2 p4 = end;
                CustomVector2 p5 = neck - normal * headWidth;
                CustomVector2 p6 = neck - normal * shaftWidth;
                CustomVector2 p7 = start - normal * shaftWidth;

                vector.Points = new PointCollection
                {
                    new Point(p1.X, p1.Y),
                    new Point(p2.X, p2.Y),
                    new Point(p3.X, p3.Y),
                    new Point(p4.X, p4.Y),
                    new Point(p5.X, p5.Y),
                    new Point(p6.X, p6.Y),
                    new Point(p7.X, p7.Y)
                };

                vector.Visibility = Visibility.Visible;
            }
            else
            {
                vector.Visibility = Visibility.Collapsed;
            }

            //отображение численного значения скорости
            if (showValues)
            {
                label.Text = $"{speed:F1}";

                Canvas.SetLeft(label, ball.Position.X - label.Width / 2);
                Canvas.SetTop(label, ball.Position.Y + ball.Radius + 3);

                label.Visibility = Visibility.Visible;
            }
            else
            {
                label.Visibility = Visibility.Collapsed;
            }
        }
        public void Remove(Ball ball)
        {
            _canvas.Children.Remove(_velocityVectors[ball]);
            _canvas.Children.Remove(_velocityLabels[ball]);

            _velocityVectors.Remove(ball);
            _velocityLabels.Remove(ball);
        }
    }
}