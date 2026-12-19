using Ball2D;
using billiards_wpf_.Physics;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace billiards_wpf_.Rendering
{
    internal class AimRenderer
    {
        private readonly Canvas _canvas;

        private System.Windows.Shapes.Line _aimLine;
        private System.Windows.Shapes.Line _bounceLine;

        private Ellipse _ghostBall;

        private System.Windows.Shapes.Line _cueAfterCollisionLine;
        private System.Windows.Shapes.Line _objectAfterCollisionLine;

        public AimRenderer(Canvas canvas)
        {
            _canvas = canvas;
        }

        //cоздание элементов прицеливания
        public void Initialize(float cueBallRadius)
        {
            _aimLine = new System.Windows.Shapes.Line
            {
                Stroke = Brushes.White,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            _bounceLine = new System.Windows.Shapes.Line
            {
                Stroke = Brushes.Yellow,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            _ghostBall = new Ellipse
            {
                Width = cueBallRadius * 2,
                Height = cueBallRadius * 2,
                Stroke = Brushes.White,
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection { 3, 3 },
                Fill = Brushes.Transparent,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            _cueAfterCollisionLine = new System.Windows.Shapes.Line
            {
                Stroke = Brushes.White,
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            _objectAfterCollisionLine = new System.Windows.Shapes.Line
            {
                Stroke = Brushes.LightYellow,
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
        }
        public void AddCollisionVisuals()
        {
            _canvas.Children.Add(_cueAfterCollisionLine);
            _canvas.Children.Add(_objectAfterCollisionLine);
        }
        public void AddForegroundVisuals()
        {
            _canvas.Children.Add(_aimLine);
            _canvas.Children.Add(_bounceLine);
            _canvas.Children.Add(_ghostBall);
        }

        public void Hide()
        {
            if (_aimLine != null)
                _aimLine.Visibility = Visibility.Collapsed;

            if (_bounceLine != null)
                _bounceLine.Visibility = Visibility.Collapsed;

            if (_ghostBall != null)
                _ghostBall.Visibility = Visibility.Collapsed;

            if (_cueAfterCollisionLine != null)
                _cueAfterCollisionLine.Visibility = Visibility.Collapsed;

            if (_objectAfterCollisionLine != null)
                _objectAfterCollisionLine.Visibility = Visibility.Collapsed;
        }

        private void DrawAimSegment(System.Windows.Shapes.Line visualLine,
            CustomVector2 start, 
            CustomVector2 end)
        {
            visualLine.X1 = start.X;
            visualLine.Y1 = start.Y;
            visualLine.X2 = end.X;
            visualLine.Y2 = end.Y;

            visualLine.Visibility = Visibility.Visible;
        }

        private void DrawOutgoingDirection(System.Windows.Shapes.Line line, 
            CustomVector2 position, 
            float radius,
            CustomVector2 velocity)
        {
            if (velocity.LengthSquared() < 0.000001f)
            {
                line.Visibility = Visibility.Collapsed;
                return;
            }

            CustomVector2 direction = velocity.Normalized();

            CustomVector2 start = position + direction * (radius + 2f);
            CustomVector2 end = start + velocity * 100f;

            DrawAimSegment(line, start, end);
        }

        private void ShowGhostBall(CustomVector2 position, float radius)
        {
            Canvas.SetLeft(_ghostBall, position.X - radius);
            Canvas.SetTop(_ghostBall, position.Y - radius);

            _ghostBall.Visibility = Visibility.Visible;
        }

        private void ShowCollisionDirections(CustomVector2 collisionPoint, 
            Ball hitBall, 
            CustomVector2 direction,
            Ball cueBall,
            float restitution,
            bool showCollisionPrediction)
        {
            if (!showCollisionPrediction)
                return;

            CustomVector2 normal = (hitBall.Position - collisionPoint).Normalized();
            CustomVector2 velocity = direction.Normalized();

            float velAlongNormal = CustomVector2.Dot(velocity, normal);

            if (velAlongNormal <= 0)
                return;

            float impulse = (1 + restitution) * velAlongNormal / (1f / cueBall.mass + 1f / hitBall.mass);

            CustomVector2 cueVelocity = velocity - normal * (impulse / cueBall.mass);
            CustomVector2 objectVelocity = normal * (impulse / hitBall.mass);

            DrawOutgoingDirection(_cueAfterCollisionLine, collisionPoint, cueBall.Radius, cueVelocity);
            DrawOutgoingDirection(_objectAfterCollisionLine, hitBall.Position, hitBall.Radius, objectVelocity);
        }

        public void Update(Ball cueBall, CustomVector2 direction, IReadOnlyList<Ball> balls, 
            IReadOnlyList<Ball2D.Line> lines, BilliardTable table, int trajectoryMode, 
            bool showCollisionPrediction, float restitution)
        {
            if (_aimLine == null || _bounceLine == null || _ghostBall == null)
                return;

            Hide();

            if (trajectoryMode == 3)
                return;

            _aimLine.Stroke = Brushes.White;
            _bounceLine.Stroke = Brushes.Yellow;

            float aimLength = 150f;

            if (trajectoryMode == 1 || trajectoryMode == 2)
                aimLength = 400f;

            if (showCollisionPrediction)
            {
                aimLength = (float)Math.Sqrt(table.Width * table.Width + table.Height * table.Height);
            }

            CustomVector2 origin = cueBall.Position;

            //режим отражения от борта
            if (trajectoryMode == 2)
            {
                bool ballFound = TrajectoryPredictor.TryFindFirstBallCollision(
                        origin,
                        direction,
                        aimLength,
                        balls,
                        cueBall,
                        out CustomVector2 firstBallHitPoint,
                        out Ball firstHitBall);

                bool wallFound = TrajectoryPredictor.TryFindWallIntersection(
                        origin,
                        direction,
                        cueBall.Radius,
                        lines,
                        out CustomVector2 wallHitPoint,
                        out CustomVector2 hitNormal);

                float distanceToBall = ballFound
                    ? (firstBallHitPoint - origin).Length()
                    : float.MaxValue;

                float distanceToWall = wallFound
                    ? (wallHitPoint - origin).Length()
                    : float.MaxValue;

                //шар находится ближе борта
                if (ballFound && distanceToBall <= distanceToWall)
                {
                    DrawAimSegment(_aimLine, origin, firstBallHitPoint);

                    ShowGhostBall(firstBallHitPoint, cueBall.Radius);

                    ShowCollisionDirections(
                        firstBallHitPoint,
                        firstHitBall,
                        direction,
                        cueBall,
                        restitution,
                        showCollisionPrediction);

                    return;
                }

                //борт находится ближе шара
                if (wallFound && distanceToWall < aimLength)
                {
                    CustomVector2 reflectedDirection = TrajectoryPredictor.Reflect(direction, hitNormal);

                    float remainingLength = aimLength - distanceToWall;

                    CustomVector2 bounceEndPoint = wallHitPoint + reflectedDirection * remainingLength;

                    bool bounceBallFound = TrajectoryPredictor.TryFindFirstBallCollision(
                            wallHitPoint,
                            reflectedDirection,
                            remainingLength,
                            balls,
                            cueBall,
                            out CustomVector2 bounceBallHitPoint,
                            out Ball bounceHitBall);

                    if (bounceBallFound)
                    {
                        bounceEndPoint = bounceBallHitPoint;

                        ShowGhostBall(bounceBallHitPoint, cueBall.Radius);

                        ShowCollisionDirections(
                            bounceBallHitPoint,
                            bounceHitBall,
                            reflectedDirection,
                            cueBall,
                            restitution,
                            showCollisionPrediction);
                    }

                    DrawAimSegment(_aimLine, origin, wallHitPoint);
                    DrawAimSegment(_bounceLine, wallHitPoint, bounceEndPoint);

                    return;
                }
            }

            //обычная и удлинённая траектории
            CustomVector2 endPoint =
                origin + direction * aimLength;

            if (TrajectoryPredictor.TryFindFirstBallCollision(
                origin,
                direction,
                aimLength,
                balls,
                cueBall,
                out CustomVector2 ballHitPoint,
                out Ball hitBall))
            {
                endPoint = ballHitPoint;

                ShowGhostBall(ballHitPoint, cueBall.Radius);

                ShowCollisionDirections(
                    ballHitPoint,
                    hitBall,
                    direction,
                    cueBall,
                    restitution,
                    showCollisionPrediction);
            }

            DrawAimSegment(_aimLine, origin, endPoint);
        }
    }
}