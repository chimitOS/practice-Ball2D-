using Ball2D;
using billiards_wpf_.Physics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;

namespace billiards_wpf_
{
    public partial class MainWindow : Window
    {
        private readonly Simulation _simulation = new Simulation();
        private readonly Dictionary<Ball, Ellipse> _ballVisuals =
                        new Dictionary<Ball, Ellipse>();
        private readonly Stopwatch _stopwatch = new Stopwatch();

        private System.Windows.Shapes.Line _aimLine;
        private System.Windows.Shapes.Line _bounceLine;

        private Ellipse _ghostBall;

        private double _previousFrameTime;
        private bool _isCharging = false; //показывает, удерживает ли игрок кнопку для накопления силы удара
        private double _chargeStartTime; //момент, когда игрок начал удерживать кнопку
        private float _shotPower; //текущая сила удара
        private const float MaxShotPower = 1000f;
        private const float ChargeDuration = 2f;
        private Rectangle _tableVisual;

        private ImageBrush _feltBrush;
        private ImageBrush _iceBrush;
        private ImageBrush _sandBrush;

        private CustomVector2 _shotDirection; //направление, зафиксированное при начале зарядки удара
        private CustomVector2 _aimDirection;  //текущее направление прицеливания

        private int _fpsFrameCount = 0;
        private double _fpsLastUpdateTime = 0;
        private int _upsUpdateCount = 0;

        private const float FixedPhysicsDeltaTime = 1f / 240f;
        private double _physicsAccumulator = 0;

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

        private void HideAimVisuals()
        {
            if (_aimLine != null)
                _aimLine.Visibility = Visibility.Collapsed;

            if (_bounceLine != null)
                _bounceLine.Visibility = Visibility.Collapsed;

            if (_ghostBall != null)
                _ghostBall.Visibility = Visibility.Collapsed;
        }

        private void DrawAimSegment(
            System.Windows.Shapes.Line visualLine,
            CustomVector2 start,
            CustomVector2 end)
        {
            visualLine.X1 = start.X;
            visualLine.Y1 = start.Y;
            visualLine.X2 = end.X;
            visualLine.Y2 = end.Y;

            visualLine.Visibility = Visibility.Visible;
        }

        private void ShowGhostBall(CustomVector2 position)
        {
            Canvas.SetLeft(_ghostBall, position.X - _simulation.CueBall.Radius);
            Canvas.SetTop(_ghostBall, position.Y - _simulation.CueBall.Radius);

            _ghostBall.Visibility = Visibility.Visible;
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
            UpdateTableAppearance();
        }

        private void UpdateTableAppearance()
        {
            if (_tableVisual == null)
            {
                return;
            }

            switch (_simulation.Settings.Material)
            {
                case SurfaceMaterial.Felt:
                    _tableVisual.Fill = _feltBrush;
                    break;

                case SurfaceMaterial.Ice:
                    _tableVisual.Fill = _iceBrush;
                    break;

                case SurfaceMaterial.Sand:
                    _tableVisual.Fill = _sandBrush;
                    break;
            }
        }

        private ImageBrush CreateTextureBrush(string uri)
        {
            return new ImageBrush
            {
                ImageSource = new BitmapImage(new Uri(uri, UriKind.Absolute)),
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 200, 200),
                ViewportUnits = BrushMappingMode.Absolute,
                Stretch = Stretch.Fill
            };
        }

        private void InitializeTableBrushes()
        {
            _feltBrush = CreateTextureBrush("pack://application:,,,/Assets/Textures/cloth.jpg");
            _iceBrush = CreateTextureBrush("pack://application:,,,/Assets/Textures/ice.jpg");
            _sandBrush = CreateTextureBrush("pack://application:,,,/Assets/Textures/sand.jpg");
        }

        //Кисть для шара
        private RadialGradientBrush CreateBallBrush(bool isCueBall)
        {
            RadialGradientBrush brush = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),          //центр радиального градиента 
                GradientOrigin = new Point(0.3, 0.25), //точка, из которой расходится градиент
                RadiusX = 0.7,                         //радиусы градиента
                RadiusY = 0.7
            };

            if (isCueBall)
            {
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 255), 0.0));

                brush.GradientStops.Add(new GradientStop(Color.FromRgb(230, 230, 230), 0.45));

                brush.GradientStops.Add(new GradientStop(Color.FromRgb(110, 110, 110), 1.0));

            }
            else
            {
                brush.GradientStops.Add(new GradientStop(Color.FromRgb(255, 190, 190), 0.0));

                brush.GradientStops.Add(new GradientStop(Color.FromRgb(220, 35, 45), 0.45));

                brush.GradientStops.Add(new GradientStop(Color.FromRgb(85, 5, 15), 1.0));
            }

            brush.Freeze();
            return brush;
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
            InitializeComponent();
            InitializeTableBrushes();
            SurfaceMaterialComboBox.SelectionChanged += SurfaceMaterialComboBox_SelectionChanged;
            CreateVisuals();

            FrictionSlider.Value = _simulation.Settings.Friction;
            BallRestitutionSlider.Value = _simulation.Settings.BallRestitution;
            WallRestitutionSlider.Value = _simulation.Settings.WallRestitution;

            FrictionSlider.ValueChanged += FrictionSlider_ValueChanged;
            BallRestitutionSlider.ValueChanged += BallRestitutionSlider_ValueChanged;
            WallRestitutionSlider.ValueChanged += WallRestitutionSlider_ValueChanged;

            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        private void CreateVisuals()
        {
            var table = _simulation.billiardTable;
            const float frameThickness = 24f;

            var frameVisual = new Rectangle
            {
                Width = table.Width + frameThickness * 2,
                Height = table.Height + frameThickness * 2,
                Fill = Brushes.SaddleBrown,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(frameVisual, table.Left - frameThickness);
            Canvas.SetTop(frameVisual, table.Top - frameThickness);

            WorldCanvas.Children.Add(frameVisual);

            _tableVisual = new Rectangle
            {
                Width = _simulation.billiardTable.Width,
                Height = _simulation.billiardTable.Height,
                Fill = Brushes.DarkGreen
            };

            Canvas.SetLeft(_tableVisual, _simulation.billiardTable.Left);
            Canvas.SetTop(_tableVisual, _simulation.billiardTable.Top);

            WorldCanvas.Children.Add(_tableVisual);


            foreach (var line in _simulation.Lines)
            {
                float offsetX = 0f;
                float offsetY = 0f;

                if (line.Start.Y == line.End.Y)
                {
                    if (line.Start.Y == _simulation.billiardTable.Top)
                    {
                        offsetY = -1f;
                    }
                    else if (line.Start.Y == _simulation.billiardTable.Bottom)
                    {
                        offsetY = 1f;
                    }
                }
                else if (line.Start.X == line.End.X)
                {
                    if (line.Start.X == _simulation.billiardTable.Left)
                    {
                        offsetX = -1f;
                    }
                    else if (line.Start.X == _simulation.billiardTable.Right)
                    {
                        offsetX = 1f;
                    }
                }

                var woodRail = new System.Windows.Shapes.Line
                {
                    X1 = line.Start.X + offsetX * 12f,
                    Y1 = line.Start.Y + offsetY * 12f,
                    X2 = line.End.X + offsetX * 12f,
                    Y2 = line.End.Y + offsetY * 12f,

                    Stroke = Brushes.SaddleBrown,
                    StrokeThickness = 24,

                    StrokeStartLineCap = PenLineCap.Flat,
                    StrokeEndLineCap = PenLineCap.Flat,

                    IsHitTestVisible = false
                };

                WorldCanvas.Children.Add(woodRail);

                var rubberRail = new System.Windows.Shapes.Line
                {
                    X1 = line.Start.X + offsetX * 4.5f,
                    Y1 = line.Start.Y + offsetY * 4.5f,
                    X2 = line.End.X + offsetX * 4.5f,
                    Y2 = line.End.Y + offsetY * 4.5f,

                    Stroke = Brushes.DarkSlateGray,
                    StrokeThickness = 9,

                    StrokeStartLineCap = PenLineCap.Flat,
                    StrokeEndLineCap = PenLineCap.Flat,

                    IsHitTestVisible = false
                };

                WorldCanvas.Children.Add(rubberRail);

                var railHighlight = new System.Windows.Shapes.Line
                {
                    X1 = line.Start.X + offsetX * 1f,
                    Y1 = line.Start.Y + offsetY * 1f,
                    X2 = line.End.X + offsetX * 1f,
                    Y2 = line.End.Y + offsetY * 1f,

                    Stroke = Brushes.DarkSeaGreen,
                    StrokeThickness = 2,

                    StrokeStartLineCap = PenLineCap.Flat,
                    StrokeEndLineCap = PenLineCap.Flat,

                    IsHitTestVisible = false
                };

                WorldCanvas.Children.Add(railHighlight);
            }

            foreach (var pocketsPos in _simulation.billiardTable.Pockets)
            {
                float radius = _simulation.billiardTable.PocketRadius;

                var pocketRim = new Ellipse
                {
                    Width = radius * 2 + 8,
                    Height = radius * 2 + 8,

                    Fill = Brushes.DarkSlateGray,
                    Stroke = Brushes.Silver,
                    StrokeThickness = 2,
                    IsHitTestVisible = false
                };

                Canvas.SetLeft(pocketRim, pocketsPos.X - pocketRim.Width / 2);
                Canvas.SetTop(pocketRim, pocketsPos.Y - pocketRim.Height / 2);

                WorldCanvas.Children.Add(pocketRim);

                var pocketDepthBrush = new RadialGradientBrush
                {
                    Center = new Point(0.5, 0.5),
                    GradientOrigin = new Point(0.4, 0.3),
                    RadiusX = 0.7,
                    RadiusY = 0.7
                };

                pocketDepthBrush.GradientStops.Add(new GradientStop(Color.FromRgb(32, 32, 32), 0.0));

                pocketDepthBrush.GradientStops.Add(new GradientStop(Color.FromRgb(9, 9, 9), 0.5));

                pocketDepthBrush.GradientStops.Add(new GradientStop(Colors.Black, 1.0));

                pocketDepthBrush.Freeze();

                var pocket = new Ellipse
                {
                    Width = radius * 2,
                    Height = radius * 2,

                    Fill = pocketDepthBrush,
                    Stroke = Brushes.Black,
                    StrokeThickness = 1,

                    IsHitTestVisible = false
                };

                Canvas.SetLeft(pocket, pocketsPos.X - radius);
                Canvas.SetTop(pocket, pocketsPos.Y - radius);

                WorldCanvas.Children.Add(pocket);
            }

            //создаем кисти
            var whiteBrush = CreateBallBrush(true);
            var redBrush = CreateBallBrush(false);

            //реализация теней (DropShadowEffect)
            var ballShadow = new DropShadowEffect
            {
                Color = Colors.Black,
                Direction = 315,
                ShadowDepth = 2,
                BlurRadius = 4,
                Opacity = 0.4
            };

            ballShadow.Freeze();

            foreach (var ball in _simulation.Balls)
            {
                var visual = new Ellipse
                {
                    Width = ball.Radius * 2,
                    Height = ball.Radius * 2,
                    Stroke = Brushes.Black,
                    StrokeThickness = 2,
                    Fill = ball == _simulation.CueBall
                        ? whiteBrush
                        : redBrush,
                    Effect = ballShadow
                };

                _ballVisuals.Add(ball, visual);
                WorldCanvas.Children.Add(visual);
            }

            _aimLine = new System.Windows.Shapes.Line
            {
                Stroke = Brushes.White,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            _bounceLine = new System.Windows.Shapes.Line
            {
                Stroke = Brushes.Yellow,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            _ghostBall = new Ellipse
            {
                Width = _simulation.CueBall.Radius * 2,
                Height = _simulation.CueBall.Radius * 2,
                Stroke = Brushes.White,
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection { 3, 3 },
                Fill = Brushes.Transparent,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            WorldCanvas.Children.Add(_aimLine);
            WorldCanvas.Children.Add(_bounceLine);
            WorldCanvas.Children.Add(_ghostBall);

            UpdateBallVisuals();
            UpdateTableAppearance();
        }

        private void UpdateAimLine()
        {

            if (_aimLine == null || _bounceLine == null || _ghostBall == null)
            {
                return;
            }

            _aimLine.Stroke = Brushes.White;
            _bounceLine.Stroke = Brushes.Yellow;

            if (_isCharging || !_simulation.AreAllBallsStopped() || !_ballVisuals.ContainsKey(_simulation.CueBall) ||
                _aimDirection.LengthSquared() < 0.00000001f)
            {
                HideAimVisuals();
                return;
            }

            _ghostBall.Visibility = Visibility.Collapsed;
            _bounceLine.Visibility = Visibility.Collapsed;

            float aimLength = 150f;

            if (Trajectory.SelectedIndex == 1 || Trajectory.SelectedIndex == 2)
            {
                aimLength = 400f;
            }

            if (Trajectory.SelectedIndex == 2)
            {
                CustomVector2 origin = _simulation.CueBall.Position;

                bool ballFound = TrajectoryPredictor.TryFindFirstBallCollision(
                    origin,
                    _aimDirection,
                    aimLength,
                    _simulation.Balls,
                    _simulation.CueBall,
                    out CustomVector2 firstBallHitPoint,
                    out Ball firstHitBall
                );

                bool wallFound = TrajectoryPredictor.TryFindWallIntersection(
                    origin,
                    _aimDirection,
                    _simulation.CueBall.Radius,
                    _simulation.Lines,
                    out CustomVector2 wallHitPoint,
                    out CustomVector2 hitNormal
                );

                float distanceToBall = ballFound
                    ? (firstBallHitPoint - origin).Length()
                    : float.MaxValue;

                float distanceToWall = wallFound
                    ? (wallHitPoint - origin).Length()
                    : float.MaxValue;

                //ситуация 1: шар находится ближе борта
                if (ballFound && distanceToBall <= distanceToWall)
                {
                    DrawAimSegment(_aimLine, origin, firstBallHitPoint);

                    ShowGhostBall(firstBallHitPoint);

                    _bounceLine.Visibility = Visibility.Collapsed;

                    return;
                }

                //борт находится ближе шара
                if (wallFound && distanceToWall < aimLength)
                {
                    CustomVector2 reflectedDirection =
                        TrajectoryPredictor.Reflect(_aimDirection, hitNormal);

                    float remainingLength = aimLength - distanceToWall;

                    CustomVector2 bounceEndPoint =
                        wallHitPoint + reflectedDirection * remainingLength;

                    bool bounceBallFound = TrajectoryPredictor.TryFindFirstBallCollision(
                        wallHitPoint,
                        reflectedDirection,
                        remainingLength,
                        _simulation.Balls,
                        _simulation.CueBall,
                        out CustomVector2 bounceBallHitPoint,
                        out Ball bounceHitBall);

                    if (bounceBallFound)
                    {
                        bounceEndPoint = bounceBallHitPoint;

                        ShowGhostBall(bounceBallHitPoint);
                    }

                    DrawAimSegment(_aimLine, origin, wallHitPoint);
                    DrawAimSegment(_bounceLine, wallHitPoint, bounceEndPoint);

                    return;
                }
            }

            CustomVector2 endPoint = _simulation.CueBall.Position + _aimDirection * aimLength;

            if (TrajectoryPredictor.TryFindFirstBallCollision(
                _simulation.CueBall.Position,
                _aimDirection,
                aimLength,
                _simulation.Balls,
                _simulation.CueBall,
                out CustomVector2 ballHitPoint,
                out Ball hitBall))
            {
                endPoint = ballHitPoint;

                ShowGhostBall(ballHitPoint);
            }

            DrawAimSegment(_aimLine, _simulation.CueBall.Position, endPoint);
        }

        private void WorldCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isCharging)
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
            if (_isCharging)
            {
                return;
            }

            if (!_simulation.AreAllBallsStopped())
            {
                return;
            }

            if (!_ballVisuals.ContainsKey(_simulation.CueBall))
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

            _isCharging = false;

            _simulation.CueBall.Velocity = _shotDirection * _shotPower;

            ShotPowerBar.Value = 0;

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

            float deltaTime = (float)Math.Min(
                Math.Max(now - _previousFrameTime, 0.0),
                1.0 / 30.0
            );
            _previousFrameTime = now;

            _physicsAccumulator += deltaTime;

            while (_physicsAccumulator >= FixedPhysicsDeltaTime)
            {
                _simulation.Update(FixedPhysicsDeltaTime);
                _physicsAccumulator -= FixedPhysicsDeltaTime;

                _upsUpdateCount++;
            }

            if (!_simulation.AreAllBallsStopped())
            {
                HideAimVisuals();
            }

            UpdateBallVisuals();
        }

        private void UpdateBallVisuals()
        {
            var activeBalls = new HashSet<Ball>(_simulation.Balls);

            foreach (var ball in _simulation.Balls)
            {
                var visual = _ballVisuals[ball];

                Canvas.SetLeft(visual, ball.Position.X - ball.Radius);
                Canvas.SetTop(visual, ball.Position.Y - ball.Radius);
            }

            var ballsToRemove = new List<Ball>();

            foreach (var ball in _ballVisuals.Keys)
            {
                if (!activeBalls.Contains(ball))
                {
                    ballsToRemove.Add(ball);
                }
            }

            foreach (var ball in ballsToRemove)
            {
                var visual = _ballVisuals[ball];

                WorldCanvas.Children.Remove(visual);

                _ballVisuals.Remove(ball);
            }
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            CompositionTarget.Rendering -= OnRendering;
            _stopwatch.Stop();
        }
    }
}