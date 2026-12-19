using Ball2D;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace billiards_wpf_.Rendering
{
    internal class BallRenderer
    {
        private readonly Canvas _canvas;

        private readonly VelocityRenderer _velocityRenderer;

        private readonly Dictionary<Ball, Ellipse> _ballVisuals = new Dictionary<Ball, Ellipse>();

        public BallRenderer(Canvas canvas)
        {
            _canvas = canvas;
            _velocityRenderer = new VelocityRenderer(canvas);
        }

        public bool Contains(Ball ball)
        {
            return ball != null && _ballVisuals.ContainsKey(ball);
        }

        //кисть для шара
        private RadialGradientBrush CreateBallBrush(bool isWhite)
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),          //центр радиального градиента 
                GradientOrigin = new Point(0.3, 0.25), //точка, из которой расходится градиент
                RadiusX = 0.7,                         //радиусы градиента
                RadiusY = 0.7
            };

            if (isWhite)
            {
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 255), 0.0));
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(230, 230, 230), 0.45));
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(110, 110, 110), 1.0));

            }
            else
            {
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(255, 190, 190), 0.0));
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(220, 35, 45), 0.45));
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(85, 5, 15), 1.0));
            }

            brush.Freeze();
            return brush;
        }

        private Ellipse CreateBallVisual(Ball ball, bool isCueBall)
        {
            var ballShadow = new DropShadowEffect
            {
                Color = Colors.Black,
                Direction = 315,
                ShadowDepth = 1.8,
                BlurRadius = 4,
                Opacity = 0.45
            };

            ballShadow.Freeze();

            var visual = new Ellipse
            {
                Width = ball.Radius * 2,
                Height = ball.Radius * 2,

                Fill = CreateBallBrush(!isCueBall),

                Stroke = isCueBall
                    ? new SolidColorBrush(Color.FromRgb(65, 10, 15))
                    : new SolidColorBrush(Color.FromRgb(110, 115, 115)),

                StrokeThickness = 0.7,
                Effect = ballShadow
            };

            _ballVisuals.Add(ball, visual);
            _canvas.Children.Add(visual);

            _velocityRenderer.Create(ball);

            return visual;
        }

        public void Create(IReadOnlyList<Ball> balls, Ball cueBall)
        {
            foreach (var ball in balls)
            {
                CreateBallVisual(ball, ball == cueBall);
            }
        }
        public void Update(IReadOnlyList<Ball> balls, Ball cueBall,  bool showVectors, bool showValues)
        {
            var activeBalls = new HashSet<Ball>(balls);

            foreach (var ball in balls)
            {
                if (!_ballVisuals.TryGetValue(ball, out var visual))
                {
                    visual = CreateBallVisual(ball, ball == cueBall);
                }

                Canvas.SetLeft(visual, ball.Position.X - ball.Radius);
                Canvas.SetTop(visual, ball.Position.Y - ball.Radius);

                _velocityRenderer.Update(ball, showVectors, showValues);
            }

            var ballsToRemove = new List<Ball>();

            foreach (var ball in _ballVisuals.Keys)
            {
                if (!activeBalls.Contains(ball))
                {
                    ballsToRemove.Add(ball);
                }
            }

            foreach (var ball in ballsToRemove)
            {
                _canvas.Children.Remove(_ballVisuals[ball]);
                _ballVisuals.Remove(ball);
                _velocityRenderer.Remove(ball);
            }
        }
    }
}