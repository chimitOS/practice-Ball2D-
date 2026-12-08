namespace billiards_wpf_.Physics
{
    public class SimulationSettings
    {
        public float Friction = 25.0f;
        public float BallRestitution = 0.95f; //упругость столкновений между шарами
        public float WallRestitution = 0.85f; //упругость столкновений с бортами
        public SurfaceMaterial Material { get; private set; } = SurfaceMaterial.Felt;

        public void ApplyMaterial(SurfaceMaterial material)
        {
            Material = material;

            switch(material)
            {
                case SurfaceMaterial.Felt:
                    Friction = 25.0f;
                    break;
                case SurfaceMaterial.Ice:
                    Friction = 3.0f;
                    break;
                case SurfaceMaterial.Sand:
                    Friction = 100.0f;
                    break;
            }
        }
    }
}
