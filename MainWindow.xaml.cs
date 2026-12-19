using Ball2D;
using billiards_wpf_.Physics;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

using billiards_wpf_.Rendering;
using billiards_wpf_.Research;

namespace billiards_wpf_
{
    public partial class MainWindow : Window
    {
        private readonly Simulation _simulation = new Simulation();
        private readonly Stopwatch _stopwatch = new Stopwatch();

        private double _previousFrameTime;
        private bool _isCharging = false; //показывает, удерживает ли игрок кнопку для накопления силы удара
        private double _chargeStartTime; //момент, когда игрок начал удерживать кнопку
        private float _shotPower; //текущая сила удара
        private const float MaxShotPower = 1000f;
        private const float ChargeDuration = 2f;

        private CustomVector2 _shotDirection; //направление, зафиксированное при начале зарядки удара
        private CustomVector2 _aimDirection;  //текущее направление прицеливания

        private int _fpsFrameCount = 0;
        private double _fpsLastUpdateTime = 0;
        private int _upsUpdateCount = 0;

        private const float FixedPhysicsDeltaTime = 1f / 240f;
        private double _physicsAccumulator = 0;

        //кий
        private const float CueGap = 5f;          //расстояние между кием и битком
        private const float MaxCuePullback = 45f; //максимальное отведение кия назад

        //состояния удара
        private bool _isStriking = false;
        private double _strikeStartTime;
        private float _strikeStartGap;

        private const double StrikeDuration = 0.1;

        //состояние паузы
        private bool _isPaused = false;

        private readonly List<EnergyExperiment> _savedExperiments =
            new List<EnergyExperiment>();

        private readonly TableRenderer _tableRenderer;
        private readonly BallRenderer _ballRenderer;
        private readonly CueRenderer _cueRenderer;
        private readonly AimRenderer _aimRenderer;
        private readonly ConfettiRenderer _confettiRenderer;

        private readonly ExperimentRecorder _experimentRecorder;
        private readonly EnergyGraphRenderer _energyGraphRenderer;

        private void FrictionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            _simulation.Settings.Friction = (float)e.NewValue;
        }

        private void BallRestitutionSlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            _simulation.Settings.BallRestitution = (float)e.NewValue;
        }

        private void WallRestitutionSlider_ValueChanged(
            object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            _simulation.Settings.WallRestitution = (float)e.NewValue;
        }

        //состояние паузы (обработчик кнопки)
        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            _isPaused = !_isPaused;

            _physicsAccumulator = 0;

            PauseButton.Content = _isPaused
                ? "Продолжить"
                : "Пауза";

            StepButton.IsEnabled = _isPaused;
        }
        private void RedrawEnergyGraph()
        {
            _energyGraphRenderer?.Redraw(
                _experimentRecorder.Samples,
                _savedExperiments);
        }

        private void AdvancePhysicsStep()
        {
            _simulation.Update(FixedPhysicsDeltaTime);

            _upsUpdateCount++;

            if (_experimentRecorder.Advance(FixedPhysicsDeltaTime))
            {
                RedrawEnergyGraph();
            }
        }

        //пошаговое моделирование
        private void StepButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isPaused || _isCharging || _isStriking)
                return;

            AdvancePhysicsStep();

            UpdateBallVisuals();
            UpdateCueVisual();
            UpdateGameStatus();
        }

        private void SurfaceMaterialComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {

            SurfaceMaterial material = SurfaceMaterial.Felt;

            switch (SurfaceMaterialComboBox.SelectedIndex)
            {
                case 0:
                    material = SurfaceMaterial.Felt;
                    break;

                case 1:
                    material = SurfaceMaterial.Ice;
                    break;

                case 2:
                    material = SurfaceMaterial.Sand;
                    break;
            }

            _simulation.Settings.ApplyMaterial(material);
            FrictionSlider.Value = _simulation.Settings.Friction;

            _tableRenderer.UpdateAppearance(_simulation.Settings.Material);
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            if (WindowState != WindowState.Maximized)
                return;

            WindowState = WindowState.Normal;

            Rect workArea = SystemParameters.WorkArea;

            Width = Math.Min(2400, workArea.Width - 40);
            Height = Math.Min(1180, workArea.Height - 40);

            Left = workArea.Left + (workArea.Width - Width) / 2;
            Top = workArea.Top + (workArea.Height - Height) / 2;
        }

        public MainWindow()
        {
            _experimentRecorder = new ExperimentRecorder(_simulation);

            InitializeComponent();

            _energyGraphRenderer = new EnergyGraphRenderer(
                EnergyChartCanvas,
                EnergyGridCanvas,
                EnergyAxisX,
                EnergyAxisY,
                EnergyCurve,
                BallCollisionMarkers,
                WallCollisionMarkers,
                EnergyGraphScaleText,
                EnergyLegendPanel);

            _tableRenderer = new TableRenderer(WorldCanvas);
            _ballRenderer = new BallRenderer(WorldCanvas);
            _cueRenderer = new CueRenderer(WorldCanvas);
            _aimRenderer = new AimRenderer(WorldCanvas);
            _confettiRenderer = new ConfettiRenderer(WorldCanvas);

            SurfaceMaterialComboBox.SelectionChanged += SurfaceMaterialComboBox_SelectionChanged;
            CreateVisuals();

            _simulation.ObjectBallPocketed += _confettiRenderer.Emit;

            FrictionSlider.Value = _simulation.Settings.Friction;
            BallRestitutionSlider.Value = _simulation.Settings.BallRestitution;
            WallRestitutionSlider.Value = _simulation.Settings.WallRestitution;

            FrictionSlider.ValueChanged += FrictionSlider_ValueChanged;
            BallRestitutionSlider.ValueChanged += BallRestitutionSlider_ValueChanged;
            WallRestitutionSlider.ValueChanged += WallRestitutionSlider_ValueChanged;

            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        private void UpdateBallVisuals()
        {
            _ballRenderer.Update(
                _simulation.Balls,
                _simulation.CueBall,
                ShowVelocityVectors.IsChecked == true,
                ShowVelocityValues.IsChecked == true);
        }

        private void UpdateAimLine()
        {
            if (_aimRenderer == null || _ballRenderer == null)
                return;

            if (_simulation.IsGameOver ||
                _isCharging ||
                _isStriking ||
                !_simulation.AreAllBallsStopped() ||
                !_ballRenderer.Contains(_simulation.CueBall) ||
                _aimDirection.LengthSquared() < 0.00000001f)
            {
                _aimRenderer.Hide();
                return;
            }

            _aimRenderer.Update(
                _simulation.CueBall,
                _aimDirection,
                _simulation.Balls,
                _simulation.Lines,
                _simulation.billiardTable,
                Trajectory.SelectedIndex,
                ShowCollisionPrediction.IsChecked == true,
                _simulation.Settings.BallRestitution);
        }
        private void HideAimVisuals()
        {
            _aimRenderer?.Hide();
        }

        private void CreateBallVisuals()
        {
            _ballRenderer.Create(_simulation.Balls, _simulation.CueBall);
        }

        private void CreateVisuals()
        {
            _tableRenderer.Create(_simulation.billiardTable, _simulation.Lines);

            _aimRenderer.Initialize(_simulation.CueBall.Radius);

            _aimRenderer.AddCollisionVisuals();

            CreateBallVisuals();

            _aimRenderer.AddForegroundVisuals();

            _cueRenderer.Create();

            UpdateBallVisuals();

            _tableRenderer.UpdateAppearance(_simulation.Settings.Material);
        }

        //0 — кий начал двигаться к битку
        //0.5 — прошёл половину расстояния
        //1 — достиг битка
        private float GetStrikeProgress(double now)
        {
            return (float)Math.Min(
                1.0,
                Math.Max(
                    0.0,
                    (now - _strikeStartTime) / StrikeDuration
                )
            );
        }

        private void UpdateCueVisual()
        {
            if (!_simulation.AreAllBallsStopped() || _simulation.IsGameOver)
            {
                _cueRenderer.Hide();
                return;
            }

            CustomVector2 direction = (_isCharging || _isStriking)
                ? _shotDirection
                : _aimDirection;

            float gap = CueGap;

            if (_isCharging)
            {
                gap += (_shotPower / MaxShotPower) * MaxCuePullback;
            }
            else if (_isStriking)
            {
                float progress = GetStrikeProgress(_stopwatch.Elapsed.TotalSeconds);

                gap = _strikeStartGap * (1f - progress);
            }

            _cueRenderer.Update(_simulation.CueBall, direction, gap);
        }

        private void WorldCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isCharging || _isStriking)
            {
                return;
            }

            if (!_simulation.AreAllBallsStopped())
            {
                return;
            }

            Point mousePosition = e.GetPosition(WorldCanvas);

            CustomVector2 mouseVector = new CustomVector2(
                (float)mousePosition.X,
                (float)mousePosition.Y
            );

            CustomVector2 direction = (mouseVector - _simulation.CueBall.Position).Normalized();

            _aimDirection = direction;

            UpdateAimLine();
        }

        private void WorldCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_isCharging || _isStriking || _simulation.IsGameOver)
            {
                return;
            }

            if (!_simulation.AreAllBallsStopped())
            {
                return;
            }

            if (!_ballRenderer.Contains(_simulation.CueBall))
            {
                return;
            }

            Point clickPosition = e.GetPosition(WorldCanvas);

            CustomVector2 clickVector = new CustomVector2(
                (float)clickPosition.X,
                (float)clickPosition.Y
            );

            CustomVector2 direction = (clickVector - _simulation.CueBall.Position).Normalized();

            if (direction.LengthSquared() < 0.00000001f)
            {
                return;
            }

            _shotDirection = direction;

            _isCharging = true;

            _chargeStartTime = _stopwatch.Elapsed.TotalSeconds;
            _shotPower = 0;
            WorldCanvas.CaptureMouse();

            HideAimVisuals();
        }

        private void WorldCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isCharging)
            {
                return;
            }

            if (Mouse.Captured == WorldCanvas)
            {
                WorldCanvas.ReleaseMouseCapture();
            }

            BeginStrike(_shotDirection, _shotPower);

        }

        //обновление информации о партии
        private void UpdateGameStatus()
        {
            PocketedBallsText.Text =
                $"Забито шаров: {_simulation.PocketedBalls} / {_simulation.TotalObjectBalls}";

            GameOverText.Visibility = _simulation.IsGameOver
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void Trajectory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateAimLine();
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _stopwatch.Start();
            _fpsLastUpdateTime = _stopwatch.Elapsed.TotalSeconds;
            _previousFrameTime = _stopwatch.Elapsed.TotalSeconds;
            CompositionTarget.Rendering += OnRendering;
        }

        private void UpdateShotPowerColor()
        {
            if (_shotPower <= 329 && _shotPower >= 0)
            {
                ShotPowerBar.Foreground = Brushes.LimeGreen;
            }
            if (_shotPower <= 659 && _shotPower > 329)
            {
                ShotPowerBar.Foreground = Brushes.Orange;
            }
            if (_shotPower <= 1000 && _shotPower > 659)
            {
                ShotPowerBar.Foreground = Brushes.Red;
            }
        }

        private void OnRendering(object sender, EventArgs e)
        {
            double now = _stopwatch.Elapsed.TotalSeconds;

            //счетчик фпс
            _fpsFrameCount++;

            double elapsed = now - _fpsLastUpdateTime;

            if (elapsed >= 1.0)
            {
                double fps = _fpsFrameCount / elapsed;
                double ups = _upsUpdateCount / elapsed;

                FpsTextBlock.Text = $"Rendering/s: {fps:F0}";
                UpsTextBlock.Text = $"Physics UPS: {ups:F0}";

                _fpsFrameCount = 0;
                _upsUpdateCount = 0;
                _fpsLastUpdateTime = now;
            }

            if (_isCharging)
            {
                elapsed = now - _chargeStartTime;
                double cycleTime = elapsed % ChargeDuration;

                _shotPower = (float)(
                    cycleTime / ChargeDuration * MaxShotPower
                );
                ShotPowerBar.Value = _shotPower;
                UpdateShotPowerColor();
            }

            if (_isStriking && GetStrikeProgress(now) >= 1f)
            {
                _isStriking = false;

                _simulation.CueBall.Velocity =
                    _shotDirection * _shotPower;

                StartEnergyRecording();
            }

            float deltaTime = (float)Math.Min(
                Math.Max(now - _previousFrameTime, 0.0),
                1.0 / 30.0
            );
            _previousFrameTime = now;

            if (!_isPaused)
            {
                float timeScale = (float)TimeScaleSlider.Value;

                //замедление/ускорение
                _physicsAccumulator += deltaTime * timeScale;

                while (_physicsAccumulator >= FixedPhysicsDeltaTime)
                {
                    AdvancePhysicsStep();

                    _physicsAccumulator -= FixedPhysicsDeltaTime;
                }
            }

            if (!_simulation.AreAllBallsStopped())
            {
                HideAimVisuals();
            }

            UpdateBallVisuals();
            UpdateCueVisual();
            UpdateGameStatus();
            UpdateResearchValues();
            _confettiRenderer.Update(deltaTime);
        }

        //сбрасывает состояние управления после восстановления
        private void RefreshAfterRestore()
        {
            _experimentRecorder.Reset();

            RedrawEnergyGraph();

            _isCharging = false;
            _isStriking = false;
            _shotPower = 0;

            if (Mouse.Captured == WorldCanvas)
                WorldCanvas.ReleaseMouseCapture();

            ShotPowerBar.Value = 0;

            _physicsAccumulator = 0;
            _previousFrameTime = _stopwatch.Elapsed.TotalSeconds;

            _confettiRenderer.Clear();

            HideAimVisuals();

            UpdateBallVisuals();
            UpdateAimLine();
            UpdateCueVisual();
        }

        //обработка нажатия кнопок
        private void RestartButton_Click(object sender, RoutedEventArgs e)
        {
            _simulation.Restart();

            RefreshAfterRestore();
        }

        private void UndoButton_Click(object sender, RoutedEventArgs e)
        {
            if (_simulation.UndoLastShot())
            {
                RefreshAfterRestore();
            }
        }

        private void StartEnergyRecording()
        {
            _experimentRecorder.Start(_shotPower, _shotDirection);

            RedrawEnergyGraph();
        }
        private void BeginStrike(CustomVector2 direction, float power)
        {
            _shotDirection = direction.Normalized();
            _aimDirection = _shotDirection;
            _shotPower = power;

            _isCharging = false;

            _simulation.SaveBeforeShot();

            _isStriking = true;
            _strikeStartTime = _stopwatch.Elapsed.TotalSeconds;

            _strikeStartGap = CueGap +
                (_shotPower / MaxShotPower) * MaxCuePullback;

            ShotPowerBar.Value = 0;

            HideAimVisuals();
        }

        private void ExperimentShotButton_Click(object sender, RoutedEventArgs e)
        {
            ExperimentStatusText.Text = "";

            if (_simulation.IsGameOver)
            {
                ExperimentStatusText.Text = "Партия завершена.";
                return;
            }

            if (_isCharging || _isStriking || !_simulation.AreAllBallsStopped())
            {
                ExperimentStatusText.Text = "Дождитесь остановки шаров.";
                return;
            }

            bool speedValid = float.TryParse(
                ExperimentSpeedTextBox.Text.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out float speed);

            if (!speedValid || !(speed > 0 && speed <= MaxShotPower))
            {
                ExperimentStatusText.Text = $"Скорость должна быть больше 0 и не выше {MaxShotPower}.";
                return;
            }

            bool angleValid = double.TryParse(
                ExperimentAngleTextBox.Text.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double angle);

            if (!angleValid || !(angle >= 0 && angle <= 360))
            {
                ExperimentStatusText.Text = "Угол должен быть от 0 до 360 градусов.";
                return;
            }

            double radians = angle * Math.PI / 180.0;

            var direction = new CustomVector2((float)Math.Cos(radians), -(float)Math.Sin(radians));

            BeginStrike(direction, speed);
        }

        private void EnergyChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RedrawEnergyGraph();
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            CompositionTarget.Rendering -= OnRendering;

            _simulation.ObjectBallPocketed -= _confettiRenderer.Emit;

            _confettiRenderer.Clear();

            _stopwatch.Stop();
        }

        private void SaveExperimentButton_Click(object sender, RoutedEventArgs e)
        {
            if (_experimentRecorder.Samples.Count < 2)
            {
                EnergySaveStatus.Text = "Недостаточно данных для сохранения.";

                return;
            }

            int index = _savedExperiments.Count;

            var experiment = _experimentRecorder.CreateSnapshot(index + 1);

            _savedExperiments.Add(experiment);
            _energyGraphRenderer.AddExperiment(experiment, index);

            EnergySaveStatus.Text = $"Эксперимент №{index + 1} сохранён.";

            RedrawEnergyGraph();
        }

        private void ClearExperimentsButton_Click(object sender, RoutedEventArgs e)
        {
            _energyGraphRenderer.ClearExperiments();

            _savedExperiments.Clear();

            EnergySaveStatus.Text = "";

            RedrawEnergyGraph();
        }

        private void ExportExperimentsButton_Click(object sender, RoutedEventArgs e)
        {
            if (_savedExperiments.Count == 0)
            {
                EnergySaveStatus.Text ="Нет сохранённых экспериментов.";

                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "CSV-файл (*.csv)|*.csv",
                FileName = "experiments.csv",
                DefaultExt = ".csv",
                AddExtension = true
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                CsvExporter.Export(dialog.FileName, _savedExperiments);

                EnergySaveStatus.Text = "Эксперименты успешно экспортированы.";
            }
            catch (IOException ex)
            {
                EnergySaveStatus.Text = ex.Message;
            }
            catch (UnauthorizedAccessException ex)
            {
                EnergySaveStatus.Text = ex.Message;
            }
        }

        private void UpdateResearchValues()
        {
            KineticEnergyText.Text = $"{_simulation.TotalKineticEnergy:F2}";

            CustomVector2 momentum = _simulation.TotalMomentum;

            MomentumXText.Text = $"Px: {momentum.X:F2}";
            MomentumYText.Text = $"Py: {momentum.Y:F2}";

            MomentumMagnitudeText.Text = $"|P|: {momentum.Length():F2}";

            BallCollisionsText.Text = $"Шар — шар: {_experimentRecorder.TotalBallCollisions}";
            WallCollisionsText.Text = $"Шар — борт: {_experimentRecorder.TotalWallCollisions}";
        }

        private void CollisionPrediction_Changed(object sender, RoutedEventArgs e)
        {
            UpdateAimLine();
        }
    }
}