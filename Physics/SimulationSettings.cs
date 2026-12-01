using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace billiards_wpf_.Physics
{
    public class SimulationSettings
    {
        public float Friction = 25.0f;
        public float BallRestitution = 1.0f; //упругость столкновений между шарами
        public float WallRestitution = 1.0f; //упругость столкновений с бортами
    }
}
