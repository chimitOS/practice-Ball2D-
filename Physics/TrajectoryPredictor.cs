using Ball2D;
using System.Collections.Generic;
using System;
using System.Windows.Navigation;

namespace billiards_wpf_.Physics
{
    public static class TrajectoryPredictor
    {
        public static bool TryFindWallIntersection(
                           CustomVector2 origin,
                           CustomVector2 direction,
                           float ballRadius,
                           IReadOnlyList<Line> walls,
                           out CustomVector2 hitPoint,
                           out CustomVector2 hitNormal)
        {
            hitPoint = CustomVector2.Zero;
            hitNormal = CustomVector2.Zero;

            bool found = false;
            float nearestT = float.MaxValue;

            foreach (Line wall in walls)
            {
                //горизонтальные стены
                if (wall.Start.Y == wall.End.Y)
                {
                    if (Math.Abs(direction.Y) < 0.00001f)
                    {
                        continue;
                    }

                    float collisiumY;

                    if (direction.Y > 0)
                    {
                        collisiumY = wall.Start.Y - ballRadius;
                    }
                    else
                    {
                        collisiumY = ballRadius + wall.Start.Y;
                    }

                    float t = (collisiumY - origin.Y) / direction.Y;

                    if (t <= 0f)
                    {
                        continue;
                    }

                    float collisiumX = origin.X + direction.X * t;

                    float minX = Math.Min(wall.Start.X, wall.End.X);
                    float maxX = Math.Max(wall.Start.X, wall.End.X);

                    if (collisiumX < minX || collisiumX > maxX)
                    {
                        continue;
                    }

                    if (t < nearestT)
                    {
                        nearestT = t;

                        hitPoint.X = collisiumX;
                        hitPoint.Y = collisiumY;

                        found = true;

                        if (direction.Y > 0)
                        {
                            hitNormal = new CustomVector2(0, -1);
                        }
                        else
                        {
                            hitNormal = new CustomVector2(0, 1);
                        }
                    }
                }

                //вертикальные стены
                if (wall.Start.X == wall.End.X)
                {
                    if (Math.Abs(direction.X) < 0.00001f)
                    {
                        continue;
                    }

                    float collisiumX;

                    if (direction.X > 0)
                    {
                        collisiumX = wall.Start.X - ballRadius;
                    }
                    else
                    {
                        collisiumX = ballRadius + wall.Start.X;
                    }

                    float t = (collisiumX - origin.X) / direction.X;

                    if (t <= 0f)
                    {
                        continue;
                    }

                    float collisiumY = origin.Y + direction.Y * t;

                    float minY = Math.Min(wall.Start.Y, wall.End.Y);
                    float maxY = Math.Max(wall.Start.Y, wall.End.Y);

                    if (collisiumY < minY || collisiumY > maxY)
                    {
                        continue;
                    }

                    if (t < nearestT)
                    {
                        nearestT = t;

                        hitPoint.X = collisiumX;
                        hitPoint.Y = collisiumY;

                        found = true;

                        if (direction.X > 0)
                        {
                            hitNormal = new CustomVector2(-1, 0);
                        }
                        else
                        {
                            hitNormal = new CustomVector2(1, 0);
                        }
                    }
                }
            }
            return found;
        }

        public static CustomVector2 Reflect(CustomVector2 direction, CustomVector2 normal)
        {
            float directionNormalDot = CustomVector2.Dot(direction, normal);

            float rX = direction.X - 2 * directionNormalDot * normal.X;
            float rY = direction.Y - 2 * directionNormalDot * normal.Y;

            return new CustomVector2(rX, rY);
        }

        public static bool TryFindFirstBallCollision(
            CustomVector2 origin,
            CustomVector2 direction,
            float maxDistance,
            IReadOnlyList<Ball> balls,
            Ball cueBall,
            out CustomVector2 hitPoint,
            out Ball hitBall)
        {
            hitPoint = CustomVector2.Zero;
            hitBall = null;

            float nearestT = float.MaxValue;
            bool found = false;

            foreach (var ball in balls)
            {
                if (ball == cueBall) continue;

                CustomVector2 m = origin - ball.Position;

                float b = CustomVector2.Dot(m, direction);

                float collisionRadius = cueBall.Radius + ball.Radius;
                float c = CustomVector2.Dot(m, m) - collisionRadius * collisionRadius;

                float D = b * b - c;

                if (D < 0)
                {
                    continue;
                }

                float t = -b - (float)Math.Sqrt(D);

                if (t < 0f || t > maxDistance)
                {
                    continue;
                }

                if (t < nearestT)
                {
                    nearestT = t;

                    hitPoint = origin + direction * t;
                    hitBall = ball;

                    found = true;
                }
            }
            return found;
        }
    }
}
