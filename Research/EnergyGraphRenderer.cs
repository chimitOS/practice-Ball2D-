using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace billiards_wpf_.Research
{
    internal class EnergyGraphRenderer
    {
        private readonly Canvas _chartCanvas;
        private readonly Canvas _gridCanvas;

        private readonly Line _axisX;
        private readonly Line _axisY;

        private readonly Polyline _energyCurve;

        private readonly Path _ballCollisionMarkers;
        private readonly Path _wallCollisionMarkers;

        private readonly TextBlock _scaleText;

        private readonly Panel _legendPanel;

        private readonly Dictionary<EnergyExperiment, Polyline> _experimentCurves = 
            new Dictionary<EnergyExperiment, Polyline>();

        private readonly Brush[] _experimentColors =
        {
            Brushes.OrangeRed,
            Brushes.ForestGreen,
            Brushes.DarkViolet,
            Brushes.DarkOrange,
            Brushes.Teal
        };

        public EnergyGraphRenderer(
            Canvas chartCanvas,
            Canvas gridCanvas,
            Line axisX,
            Line axisY,
            Polyline energyCurve,
            Path ballCollisionMarkers,
            Path wallCollisionMarkers,
            TextBlock scaleText,
            Panel legendPanel)
        {
            _chartCanvas = chartCanvas;
            _gridCanvas = gridCanvas;

            _axisX = axisX;
            _axisY = axisY;

            _energyCurve = energyCurve;

            _ballCollisionMarkers = ballCollisionMarkers;
            _wallCollisionMarkers = wallCollisionMarkers;

            _scaleText = scaleText;
            _legendPanel = legendPanel;
        }

        private double GetNiceStep(double maxValue)
        {
            double rawStep = maxValue / 4.0;
            double power = Math.Pow(10, Math.Floor(Math.Log10(rawStep)));
            double normalized = rawStep / power;
            double step;

            if (normalized <= 1)
                step = 1;
            else if (normalized <= 2)
                step = 2;
            else if (normalized <= 5)
                step = 5;
            else
                step = 10;

            return step * power;
        }

        private PointCollection BuildGraphPoints(
            IReadOnlyList<ResearchSample> samples,
            double maxTime,
            double maxEnergy,
            double width,
            double height,
            double left,
            double top)
        {
            var points = new PointCollection();

            foreach (var sample in samples)
            {
                double x = left + sample.Time / maxTime * width;
                double y = top + height - sample.Energy / maxEnergy * height;

                points.Add(new Point(x, y));
            }

            return points;
        }

        //линии сетки
        private void AddEnergyGridLine(double x1, double y1, double x2, double y2)
        {
            var line = new System.Windows.Shapes.Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,

                Stroke = Brushes.LightGray,
                StrokeThickness = 0.7,
                IsHitTestVisible = false
            };

            _gridCanvas.Children.Add(line);
        }

        //численные подписи
        private void AddEnergyGridLabel(string text, double x, double y, double width, TextAlignment alignment)
        {
            var label = new TextBlock
            {
                Text = text,
                FontSize = 10,
                Foreground = Brushes.Gray,
                Width = width,
                TextAlignment = alignment,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(label, x);
            Canvas.SetTop(label, y);

            _gridCanvas.Children.Add(label);
        }

        //координатная сетка
        private void DrawEnergyGrid(double left, double top, double width,
            double height, double maxTime, double maxEnergy, double timeStep, double energyStep)
        {
            _gridCanvas.Children.Clear();

            int timeTicks = (int)Math.Round(maxTime / timeStep);
            int energyTicks = (int)Math.Round(maxEnergy / energyStep);

            //вертикальные линии
            for (int i = 0; i <= timeTicks; i++)
            {
                double t = i * timeStep;
                double x = left + t / maxTime * width;

                AddEnergyGridLine(x, top, x, top + height);

                double labelX = Math.Max(0, Math.Min(x - 20, _chartCanvas.ActualWidth - 40));

                AddEnergyGridLabel($"{t:0.##}", labelX, top + height + 3, 40, TextAlignment.Center);
            }

            //горизонтальные линии
            for (int i = 0; i <= energyTicks; i++)
            {
                double energy = i * energyStep;
                double y = top + height - energy / maxEnergy * height;

                AddEnergyGridLine(left, y, left + width, y);

                AddEnergyGridLabel($"{energy:0.##}", 0, y - 6, left - 5, TextAlignment.Right);
            }
        }

        public void Redraw(IReadOnlyList<ResearchSample> samples,
            IReadOnlyList<EnergyExperiment> savedExperiments)
        {
            if (_energyCurve == null ||
                _axisX == null ||
                _axisY == null ||
                _scaleText == null ||
                _gridCanvas == null ||
                _ballCollisionMarkers == null ||
                _wallCollisionMarkers == null)
            {
                return;
            }

            const double left = 44;
            const double top = 10;
            const double right = 12;
            const double bottom = 22;

            double width = _chartCanvas.ActualWidth - left - right;

            double height = _chartCanvas.ActualHeight - top - bottom;

            if (width <= 0 || height <= 0)
                return;

            _axisX.X1 = left;
            _axisX.Y1 = top + height;
            _axisX.X2 = left + width;
            _axisX.Y2 = top + height;

            _axisY.X1 = left;
            _axisY.Y1 = top;
            _axisY.X2 = left;
            _axisY.Y2 = top + height;

            double maxTime = 1;
            double maxEnergy = 1;

            //масштаб с учётом текущего эксперимента
            foreach (var sample in samples)
            {
                maxTime = Math.Max(maxTime, sample.Time);
                maxEnergy = Math.Max(maxEnergy, sample.Energy);
            }

            //масштаб с учётом сохранённых экспериментов
            foreach (var experiment in savedExperiments)
            {
                foreach (var sample in experiment.Samples)
                {
                    maxTime = Math.Max(maxTime, sample.Time);
                    maxEnergy = Math.Max(maxEnergy, sample.Energy);
                }
            }

            double timeStep = GetNiceStep(maxTime);
            double energyStep = GetNiceStep(maxEnergy);

            maxTime = Math.Ceiling(maxTime / timeStep) * timeStep;

            maxEnergy = Math.Ceiling(maxEnergy / energyStep) * energyStep;

            DrawEnergyGrid(
                left,
                top,
                width,
                height,
                maxTime,
                maxEnergy,
                timeStep,
                energyStep);

            //отрисовка текущего графика
            _energyCurve.Points = BuildGraphPoints(
                samples,
                maxTime,
                maxEnergy,
                width,
                height,
                left,
                top);

            //отрисовка сохранённых графиков
            foreach (var experiment in savedExperiments)
            {
                _experimentCurves[experiment].Points = BuildGraphPoints(
                    experiment.Samples,
                    maxTime,
                    maxEnergy,
                    width,
                    height,
                    left,
                    top);
            }

            _scaleText.Text = $"Emax: {maxEnergy:F1}\n" + $"tmax: {maxTime:F1} с";

            var ballMarkers = new GeometryGroup();
            var wallMarkers = new GeometryGroup();

            foreach (var sample in samples)
            {
                double x = left + sample.Time / maxTime * width;

                double y = top + height - sample.Energy / maxEnergy * height;

                var center = new Point(x, y);

                if (sample.BallCollisions > 0)
                {
                    ballMarkers.Children.Add(new EllipseGeometry(center, 2.5, 2.5));
                }

                if (sample.WallCollisions > 0)
                {
                    wallMarkers.Children.Add(new EllipseGeometry(center, 3.5, 3.5));
                }
            }

            _ballCollisionMarkers.Data = ballMarkers;
            _wallCollisionMarkers.Data = wallMarkers;
        }

        public void AddExperiment(EnergyExperiment experiment, int index)
        {
            Brush color = _experimentColors[index % _experimentColors.Length];

            var curve = new Polyline
            {
                Stroke = color,
                StrokeThickness = 1.5,
                IsHitTestVisible = false
            };

            _experimentCurves.Add(experiment, curve);

            _chartCanvas.Children.Add(curve);

            var legend = new TextBlock
            {
                Text = experiment.Name,
                Foreground = color,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 4)
            };

            _legendPanel.Children.Add(legend);
        }

        public void ClearExperiments()
        {
            foreach (var curve in _experimentCurves.Values)
            {
                _chartCanvas.Children.Remove(curve);
            }

            _experimentCurves.Clear();

            _legendPanel.Children.Clear();
        }
    }
}