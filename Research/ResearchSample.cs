using System;

namespace billiards_wpf_.Research
{
    internal class ResearchSample
    {
        public double Time { get; set; }
        public double Energy { get; set; }

        public double MomentumX { get; set; }
        public double MomentumY { get; set; }

        public int BallCollisions { get; set; }
        public int WallCollisions { get; set; }

        public double MomentumMagnitude => Math.Sqrt(MomentumX * MomentumX + MomentumY * MomentumY);
    }


}