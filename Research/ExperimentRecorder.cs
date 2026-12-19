using Ball2D;
using System;
using System.Collections.Generic;

namespace billiards_wpf_.Research
{
    internal class ExperimentRecorder
    {
        private readonly Simulation _simulation;

        private readonly List<ResearchSample> _researchSamples =
            new List<ResearchSample>();

        private bool _recordingEnergy;

        private double _energyElapsed;
        private double _nextEnergySample;

        private const double EnergySampleInterval = 0.1;

        private string _currentExperimentName = "";

        private ExperimentParameters _currentExperimentParameters =
            new ExperimentParameters();

        public int TotalBallCollisions { get; private set; }

        public int TotalWallCollisions { get; private set; }

        public IReadOnlyList<ResearchSample> Samples => _researchSamples;

        public ExperimentRecorder(Simulation simulation)
        {
            _simulation = simulation;
        }

        //метод записи измерения
        private void RecordResearchSample(int ballCollisions, int wallCollisions)
        {
            CustomVector2 momentum = _simulation.TotalMomentum;

            _researchSamples.Add(new ResearchSample
            {
                Time = _energyElapsed,
                Energy = _simulation.TotalKineticEnergy,

                MomentumX = momentum.X,
                MomentumY = momentum.Y,

                BallCollisions = ballCollisions,
                WallCollisions = wallCollisions
            });
        }

        public void Reset()
        {
            _recordingEnergy = false;

            _energyElapsed = 0;
            _nextEnergySample = 0;

            _researchSamples.Clear();

            TotalBallCollisions = 0;
            TotalWallCollisions = 0;

            _currentExperimentName = "";

            _currentExperimentParameters = new ExperimentParameters();
        }

        public void Start(float speed, CustomVector2 direction)
        {
            Reset();

            double angle = Math.Atan2(-direction.Y, direction.X) * 180.0 / Math.PI;

            if (angle < 0)
                angle += 360;

            _currentExperimentParameters = new ExperimentParameters
            {
                Speed = speed,
                Angle = angle,
                Friction = _simulation.Settings.Friction,
                BallRestitution = _simulation.Settings.BallRestitution,
                WallRestitution = _simulation.Settings.WallRestitution
            };

            var p = _currentExperimentParameters;

            _currentExperimentName =
                $"v={p.Speed:F1}; α={p.Angle:F1}°\n" +
                $"Трение={p.Friction:F1}; " +
                $"eш={p.BallRestitution:F2}; " +
                $"eб={p.WallRestitution:F2}";

            _nextEnergySample = EnergySampleInterval;

            _recordingEnergy = true;

            RecordResearchSample(0, 0);
        }

        public bool Advance(float deltaTime)
        {
            if (!_recordingEnergy)
                return false;

            _energyElapsed += deltaTime;

            int ballCollisions = _simulation.BallCollisionsThisStep;
            int wallCollisions = _simulation.WallCollisionsThisStep;

            TotalBallCollisions += ballCollisions;
            TotalWallCollisions += wallCollisions;

            bool collisionOccurred = ballCollisions > 0 || wallCollisions > 0;

            bool stopped = _simulation.AreAllBallsStopped();

            bool sampleDue = _energyElapsed >= _nextEnergySample;

            bool sampleRecorded = sampleDue || stopped || collisionOccurred;

            if (sampleRecorded)
            {
                RecordResearchSample(ballCollisions, wallCollisions);
            }

            if (sampleDue) _nextEnergySample += EnergySampleInterval;

            if (stopped) _recordingEnergy = false;

            return sampleRecorded;
        }

        public EnergyExperiment CreateSnapshot(int number)
        {
            return new EnergyExperiment
            {
                Name = $"{number}. {_currentExperimentName}",

                Samples = new List<ResearchSample>(_researchSamples),

                Parameters = _currentExperimentParameters
            };
        }
    }
}