using Ball2D;
using System.Collections.Generic;

namespace billiards_wpf_.Physics
{
    public class BilliardTable
    {
        //игровое поле
        public float Left = 36;
        public float Top = 36;
        public float Width = 680;
        public float Height = 320;
        public float PocketOffset = 10f;
        public float Right => Left + Width;
        public float Bottom => Top + Height;

        //лузы
        public float PocketRadius = 22;
        public float CenterX => Left + Width / 2;

        public List<CustomVector2> Pockets = new List<CustomVector2>();

        public BilliardTable()
        {
            Pockets.Add(new CustomVector2(
                Left - PocketOffset, Top - PocketOffset));

            Pockets.Add(new CustomVector2(
                CenterX, Top - PocketOffset));

            Pockets.Add(new CustomVector2(
                Right + PocketOffset, Top - PocketOffset));

            Pockets.Add(new CustomVector2(
                Left - PocketOffset, Bottom + PocketOffset));

            Pockets.Add(new CustomVector2(
                CenterX, Bottom + PocketOffset));

            Pockets.Add(new CustomVector2(
                Right + PocketOffset, Bottom + PocketOffset));
        }

        /// <summary>
        /// Проверка, попал ли шар в лузу
        /// </summary>
        public bool IsBallPocketed(Ball ball)
        {
            foreach (var pocket in Pockets)
            {
                float dx = ball.Position.X - pocket.X;
                float dy = ball.Position.Y - pocket.Y;

                float disntace = dx * dx + dy * dy;

                if (disntace <=  PocketRadius * PocketRadius)
                {
                    return true;
                }
            }
            return false;
        }

    }
}
