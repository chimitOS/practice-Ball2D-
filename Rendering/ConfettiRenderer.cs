using Ball2D;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace billiards_wpf_.Rendering
{
    internal class ConfettiRenderer
    {
        private readonly Canvas _canvas;

        private readonly List<ConfettiParticle> _confettiParticles =
            new List<ConfettiParticle>();

        private readonly Random _random = new Random();

        private readonly Brush[] _confettiColors =
        {
            Brushes.Gold,
            Brushes.OrangeRed,
            Brushes.DeepSkyBlue,
            Brushes.MediumOrchid,
            Brushes.White,
            Brushes.LimeGreen
        };

        private class ConfettiParticle
        {
            public Rectangle Visual;

            public CustomVector2 Position;
            public CustomVector2 Velocity;
            public RotateTransform Rotation;

            public float Life;
            public float Spin;
        }

        public ConfettiRenderer(Canvas canvas)
        {
            _canvas = canvas;
        }

        public void Emit(CustomVector2 position)
        {
            const int particleCount = 24;

            for (int i = 0; i < particleCount; i++)
            {
                double angle = _random.NextDouble() * 2 * Math.PI;

                float speed = 60f + (float)_random.NextDouble() * 100f;

                var rotation = new RotateTransform(_random.NextDouble() * 360);

                var visual = new Rectangle
                {
                    Width = 4,
                    Height = 6,

                    Fill = _confettiColors[_random.Next(_confettiColors.Length)],

                    RenderTransform = rotation,
                    RenderTransformOrigin = new Point(0.5, 0.5),

                    IsHitTestVisible = false
                };

                Panel.SetZIndex(visual, 30);

                var particle = new ConfettiParticle
                {
                    Visual = visual,
                    Position = position,
                    Velocity = new CustomVector2((float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed),
                    Rotation = rotation,
                    Life = 0.6f + (float)_random.NextDouble() * 0.4f,
                    Spin = (float)_random.NextDouble() * 720 - 360
                };

                _confettiParticles.Add(particle);
                _canvas.Children.Add(visual);
            }
        }

        public void Update(float deltaTime)
        {
            for (int i = _confettiParticles.Count - 1; i >= 0; i--)
            {
                var particle = _confettiParticles[i];

                particle.Life -= deltaTime;

                if (particle.Life <= 0)
                {
                    _canvas.Children.Remove(particle.Visual);
                    _confettiParticles.RemoveAt(i);

                    continue;
                }

                particle.Position += particle.Velocity * deltaTime;

                particle.Velocity *= (float)Math.Pow(0.35, deltaTime);

                particle.Rotation.Angle += particle.Spin * deltaTime;

                particle.Visual.Opacity = Math.Min(1f, particle.Life / 0.25f);

                Canvas.SetLeft(particle.Visual, particle.Position.X - particle.Visual.Width / 2);
                Canvas.SetTop(particle.Visual, particle.Position.Y - particle.Visual.Height / 2);
            }
        }
        public void Clear()
        {
            foreach (var particle in _confettiParticles)
            {
                _canvas.Children.Remove(particle.Visual);
            }

            _confettiParticles.Clear();
        }
    }
}