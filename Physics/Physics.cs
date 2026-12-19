using System;

namespace Ball2D
{
    public static class Physics
    {
        public static void ResolveScreenBounds(Ball ball, int screenWidth, int screenHeight)
        {

            //левая стена
            if (ball.Position.X - ball.Radius < 0)
            {
                ball.Position.X = ball.Radius;
                ball.Velocity.X = -ball.Velocity.X;
            }

            //правая стена
            else if (ball.Position.X + ball.Radius > screenWidth)
            {
                ball.Position.X = screenWidth - ball.Radius;
                ball.Velocity.X = -ball.Velocity.X;
            }

            //верхняя стена
            if (ball.Position.Y - ball.Radius < 0)
            {
                ball.Position.Y = ball.Radius;
                ball.Velocity.Y = -ball.Velocity.Y;
            }

            //нижняя стена
            else if (ball.Position.Y + ball.Radius > screenHeight)
            {
                ball.Position.Y = screenHeight - ball.Radius;
                ball.Velocity.Y = -ball.Velocity.Y;
            }
        }
        public static bool ResolveBallCollision(Ball b1, Ball b2, float restitution)
        {
            CustomVector2 delta = b2.Position - b1.Position; //вектор смещения между центрами
            
            float distance = delta.Length();                 //длина вектора в пикселях
            float minDistance = b1.Radius + b2.Radius;

            if (distance > minDistance)
                return false;

            const float epsilon = 0.000001f;

            CustomVector2 normal;

            //определяем нормаль столкновения
            if (distance > epsilon)
            {
                normal = delta / distance;
            }
            else
            {
                //центры шаров практически совпали.
                //используем направление относительного движения.
                CustomVector2 relativeDirection = b1.Velocity - b2.Velocity;

                if (relativeDirection.LengthSquared() > epsilon * epsilon)
                {
                    normal = relativeDirection.Normalized();
                }
                else
                {
                    //если скорости тоже совпадают, выбираем
                    //произвольное безопасное направление.
                    normal = new CustomVector2(1f, 0f);
                }
            }

            //разрешение проникновения
            float penetration = minDistance - distance;

            CustomVector2 separation = normal * (penetration / 2.0f);
            b1.Position -= separation;
            b2.Position += separation;

            //расчет импульса
            CustomVector2 relativeVelocity = b2.Velocity - b1.Velocity;

            //скорость сближения
            float velAlongNormal = CustomVector2.Dot(relativeVelocity, normal);
            
            if (velAlongNormal < 0)
            {
                float impulseMagnitude = -(1 + restitution) * velAlongNormal / (1 / b1.mass + 1 / b2.mass);

                b1.Velocity -= normal * (impulseMagnitude / b1.mass);
                b2.Velocity += normal * (impulseMagnitude / b2.mass);

                return true;
            }

            return false;
        }

        public static bool ResolveStickCollision(Ball ball, Line line, float restitution)
        {
            CustomVector2 ab = line.End - line.Start;       //вектор стенки
            CustomVector2 ap = ball.Position - line.Start;  //вектор от центра шара до начала стенки

            float abLenSq = ab.LengthSquared();

            if (abLenSq < 0.000000000001f)
                return false;

            float t = CustomVector2.Dot(ap, ab) / abLenSq;
            if (t < 0.0f) t = 0.0f;
            if (t > 1.0f) t = 1.0f;

            CustomVector2 closesPoint = line.Start + ab * t; //точные координаты проекции шара

            CustomVector2 delta = ball.Position - closesPoint;
            float distance = delta.Length();

            if (distance >= ball.Radius)
                return false;

            const float epsilon = 0.000001f;

            CustomVector2 normal;

            if (distance > epsilon)
            {
                normal = delta / distance;
            }
            else
            {
                CustomVector2 tangent = ab / (float)Math.Sqrt(abLenSq);

                normal = new CustomVector2(-tangent.Y, tangent.X);

                //направляем нормаль против движения шара.
                if (CustomVector2.Dot(ball.Velocity, normal) > 0)
                {
                    normal = normal * -1f;
                }
            }

            float penetration = ball.Radius - distance;
            ball.Position += normal * penetration;

            float velAlongNormal = CustomVector2.Dot(ball.Velocity, normal);

            if (velAlongNormal < 0)
            {
                ball.Velocity -= normal * ((1 + restitution) * velAlongNormal);

                return true;
            }

            return false;
        }
    }
}