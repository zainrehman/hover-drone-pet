using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace HoverDronePet
{
    public enum PetState
    {
        Idle,
        Patrol,
        SpeedDash,
        FollowCursor,
        Curious,
        Scanning,
        Happy,
        PlayfulShake,
        Wave,
        Victory,
        Alert,
        Confused,
        Dragged,
        Thrown,
        Crashed,
        Damaged,
        Dizzy,
        Sleeping,
        GoingToDock,
        Recharging
    }

    internal class FxParticle
    {
        public UIElement Visual;
        public double X;
        public double Y;
        public double Vx;
        public double Vy;
        public double Life;
        public double MaxLife;
        public double StartScale;
        public double EndScale;
        public double Gravity;
    }

    public class PetWindow : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        private readonly Random _rng = new Random();
        private readonly DispatcherTimer _tickTimer;
        private readonly List<FxParticle> _particles = new List<FxParticle>();

        private Canvas _fxCanvas;
        private DroneRigView _droneRig;
        private Border _hudBadge;
        private TextBlock _hudText;

        private Forms.NotifyIcon _trayIcon;
        private IntPtr _trayIconHandle = IntPtr.Zero;

        // Physics & Position
        private double _posX;
        private double _posY;
        private double _velX;
        private double _velY;
        private double _targetX;
        private double _targetY;
        private double _petSize = 155.0;
        private double _animTime = 0.0;
        private double _stateElapsed = 0.0;

        // Procedural rig springs (squash, tilt, eye tracking, blink, antenna whip)
        private double _squashX = 1.0;
        private double _squashY = 1.0;
        private double _squashVelX = 0.0;
        private double _squashVelY = 0.0;
        private double _smoothTilt = 0.0;
        private double _lookX = 0.0;
        private double _lookY = 0.0;
        private double _antennaBend = 0.0;
        private double _antennaVel = 0.0;

        // Natural blinking timer
        private double _nextBlinkIn = 2.8;
        private double _blinkPhase = -1.0; // -1 = not blinking, 0..1 = blink cycle

        // Particle timers
        private double _particleTimer = 0.0;
        private double _thrusterTimer = 0.0;

        // State & AI
        private PetState _state = PetState.Wave;
        private double _stateTimer = 2.6;
        private double _energy = 96.0;
        private double _happiness = 88.0;
        private bool _followCursorMode = false;

        // Interaction tracking
        private bool _isDragging = false;
        private System.Windows.Point _dragOffset;
        private double _lastMouseX;
        private double _lastMouseY;
        private double _dragVelX;
        private double _dragVelY;
        private double _shakeAccum = 0.0;
        private double _lastShakeSign = 0.0;
        private DateTime _lastClickTime = DateTime.MinValue;
        private bool _movedDuringDrag = false;
        private double _petRubAccum = 0.0;
        private System.Windows.Point _lastHoverPt;
        private DateTime _lastPetReact = DateTime.MinValue;

        public PetWindow()
        {
            Title = "Hover Drone Pet";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            Width = _petSize + 90;
            Height = _petSize + 96;

            BuildVisualTree();
            SetupTrayIcon();

            Rect work = SystemParameters.WorkArea;
            _posX = work.Right - Width - 60;
            _posY = work.Bottom - Height - 100;
            Left = _posX;
            Top = _posY;

            EnterState(PetState.Wave, 2.5);
            SoundEffects.PlayWave();

            _tickTimer = new DispatcherTimer();
            _tickTimer.Interval = TimeSpan.FromMilliseconds(16);
            _tickTimer.Tick += OnTick;
            _tickTimer.Start();

            MouseLeftButtonDown += OnMouseLeftDown;
            MouseLeftButtonUp += OnMouseLeftUp;
            MouseMove += OnMouseMove;
            MouseRightButtonUp += OnMouseRightUp;
            MouseEnter += OnMouseEnter;
            MouseLeave += OnMouseLeave;
            Closed += OnWindowClosed;
        }

        private void BuildVisualTree()
        {
            Grid root = new Grid();
            root.Background = System.Windows.Media.Brushes.Transparent;

            _fxCanvas = new Canvas();
            _fxCanvas.IsHitTestVisible = false;
            _fxCanvas.Background = System.Windows.Media.Brushes.Transparent;

            _droneRig = new DroneRigView();
            _droneRig.Width = _petSize + 50;
            _droneRig.Height = _petSize + 50;
            _droneRig.HorizontalAlignment = HorizontalAlignment.Center;
            _droneRig.VerticalAlignment = VerticalAlignment.Center;
            _droneRig.Cursor = Cursors.Hand;

            _hudText = new TextBlock();
            _hudText.Foreground = System.Windows.Media.Brushes.White;
            _hudText.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            _hudText.FontSize = 10.5;
            _hudText.FontWeight = FontWeights.SemiBold;
            _hudText.Text = "BAT 96%  |  Wave";

            _hudBadge = new Border();
            _hudBadge.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(195, 24, 28, 36));
            _hudBadge.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, 245, 185, 58));
            _hudBadge.BorderThickness = new Thickness(1);
            _hudBadge.CornerRadius = new CornerRadius(10);
            _hudBadge.Padding = new Thickness(8, 2, 8, 2);
            _hudBadge.HorizontalAlignment = HorizontalAlignment.Center;
            _hudBadge.VerticalAlignment = VerticalAlignment.Top;
            _hudBadge.Margin = new Thickness(0, 6, 0, 0);
            _hudBadge.Opacity = 0.0;
            _hudBadge.IsHitTestVisible = false;
            _hudBadge.Child = _hudText;

            root.Children.Add(_fxCanvas);
            root.Children.Add(_droneRig);
            root.Children.Add(_hudBadge);
            Content = root;
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon();
            _trayIcon.Text = "Hover Drone Pet (Double-click to summon)";
            _trayIcon.Visible = true;

            try
            {
                // Draw a crisp mini yellow drone icon programmatically for the system tray!
                using (Bitmap bmp = new Bitmap(32, 32))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.Clear(System.Drawing.Color.Transparent);
                    using (SolidBrush body = new SolidBrush(System.Drawing.Color.FromArgb(242, 182, 46)))
                    using (SolidBrush visor = new SolidBrush(System.Drawing.Color.FromArgb(28, 32, 42)))
                    using (SolidBrush eye = new SolidBrush(System.Drawing.Color.FromArgb(255, 72, 54)))
                    using (System.Drawing.Pen pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(28, 31, 38), 2f))
                    {
                        g.FillEllipse(body, 2, 14, 8, 6);
                        g.FillEllipse(body, 22, 14, 8, 6);
                        g.FillRectangle(body, 7, 6, 18, 18);
                        g.DrawRectangle(pen, 7, 6, 18, 18);
                        g.FillRectangle(visor, 10, 10, 12, 10);
                        g.FillEllipse(eye, 13, 12, 6, 6);
                    }
                    _trayIconHandle = bmp.GetHicon();
                    _trayIcon.Icon = System.Drawing.Icon.FromHandle(_trayIconHandle);
                }
            }
            catch
            {
                _trayIcon.Icon = SystemIcons.Application;
            }

            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Summon & Wave", null, delegate { Dispatcher.Invoke(new Action(SummonToCenter)); });
            menu.Items.Add("Dock & Recharge", null, delegate { Dispatcher.Invoke(new Action(StartDocking)); });
            menu.Items.Add("Toggle Mute", null, delegate { SoundEffects.Muted = !SoundEffects.Muted; });
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { Dispatcher.Invoke(new Action(Close)); });
            _trayIcon.ContextMenuStrip = menu;

            _trayIcon.DoubleClick += delegate { Dispatcher.Invoke(new Action(SummonToCenter)); };
        }

        private void TriggerSquash(double sx, double sy)
        {
            _squashX = sx;
            _squashY = sy;
        }

        private void SetPetSize(double newSize)
        {
            _petSize = newSize;
            Width = _petSize + 90;
            Height = _petSize + 96;
            _droneRig.Width = _petSize + 50;
            _droneRig.Height = _petSize + 50;
            ClampToScreen();
        }

        private void SummonToCenter()
        {
            Rect work = SystemParameters.WorkArea;
            _posX = work.Left + (work.Width - Width) / 2.0;
            _posY = work.Top + (work.Height - Height) / 2.0;
            _velX = 0;
            _velY = 0;
            Left = _posX;
            Top = _posY;
            Activate();
            EnterState(PetState.Wave, 2.5);
            SoundEffects.PlayWave();
            SpawnBurst(10, Colors.Gold);
        }

        private void StartDocking()
        {
            Rect work = SystemParameters.WorkArea;
            _targetX = Math.Max(work.Left + 10, Math.Min(work.Right - Width - 10, _posX));
            _targetY = work.Bottom - Height + 38;
            EnterState(PetState.GoingToDock, 12.0);
        }

        private void EnterState(PetState next, double duration)
        {
            _state = next;
            _stateTimer = duration;
            _stateElapsed = 0.0;

            switch (next)
            {
                case PetState.Patrol:
                    PickRandomTarget();
                    TriggerSquash(0.92, 1.08);
                    break;
                case PetState.SpeedDash:
                    PickDashTarget();
                    TriggerSquash(1.24, 0.80);
                    break;
                case PetState.Curious:
                    TriggerSquash(1.06, 0.94);
                    break;
                case PetState.Scanning:
                    SoundEffects.PlayScan();
                    break;
                case PetState.Happy:
                    _happiness = Math.Min(100.0, _happiness + 8.0);
                    TriggerSquash(1.16, 0.85);
                    SpawnBurst(8, System.Windows.Media.Color.FromRgb(255, 215, 70));
                    break;
                case PetState.PlayfulShake:
                    _happiness = Math.Min(100.0, _happiness + 5.0);
                    TriggerSquash(1.10, 0.90);
                    break;
                case PetState.Wave:
                    TriggerSquash(0.94, 1.08);
                    break;
                case PetState.Victory:
                    _happiness = Math.Min(100.0, _happiness + 10.0);
                    TriggerSquash(0.88, 1.16);
                    SoundEffects.PlayHappy();
                    SpawnBurst(12, System.Windows.Media.Color.FromRgb(255, 230, 90));
                    break;
                case PetState.Alert:
                    TriggerSquash(0.86, 1.16);
                    SoundEffects.PlayAlert();
                    break;
                case PetState.Confused:
                    TriggerSquash(1.05, 0.95);
                    break;
                case PetState.Dragged:
                    TriggerSquash(0.90, 1.12);
                    break;
                case PetState.Crashed:
                    TriggerSquash(1.28, 0.72);
                    SoundEffects.PlayCrash();
                    SpawnBurst(12, System.Windows.Media.Color.FromRgb(255, 140, 50));
                    break;
                case PetState.Dizzy:
                    SoundEffects.PlayDizzy();
                    break;
                case PetState.Recharging:
                    TriggerSquash(1.14, 0.86);
                    SoundEffects.PlayDock();
                    break;
            }
        }

        private void PickRandomTarget()
        {
            Rect work = SystemParameters.WorkArea;
            double pad = 20.0;
            _targetX = work.Left + pad + _rng.NextDouble() * Math.Max(10, work.Width - Width - pad * 2);
            _targetY = work.Top + pad + _rng.NextDouble() * Math.Max(10, work.Height - Height - pad * 2);
        }

        private void PickDashTarget()
        {
            Rect work = SystemParameters.WorkArea;
            if (_posX < work.Left + work.Width * 0.5)
                _targetX = work.Right - Width - 30;
            else
                _targetX = work.Left + 30;
            _targetY = Math.Max(work.Top + 30, Math.Min(work.Bottom - Height - 40, _posY + (_rng.NextDouble() - 0.5) * 140));
        }

        private void ClampToScreen()
        {
            Rect work = SystemParameters.WorkArea;
            if (_posX < work.Left - 30) _posX = work.Left - 30;
            if (_posX > work.Right - Width + 30) _posX = work.Right - Width + 30;
            if (_posY < work.Top - 30) _posY = work.Top - 30;
            if (_posY > work.Bottom - Height + 42) _posY = work.Bottom - Height + 42;
        }

        private System.Windows.Point GetGlobalCursorWpf()
        {
            POINT pt;
            GetCursorPos(out pt);
            PresentationSource src = PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                Matrix m = src.CompositionTarget.TransformFromDevice;
                return m.Transform(new System.Windows.Point(pt.X, pt.Y));
            }
            return new System.Windows.Point(pt.X, pt.Y);
        }

        // --- Particle VFX Helpers ---
        private void SpawnCircleParticle(double x, double y, double vx, double vy, double size, System.Windows.Media.Color color, double life, double gravity)
        {
            if (_particles.Count > 50) return;
            Ellipse el = new Ellipse();
            el.Width = size;
            el.Height = size;
            el.Fill = new SolidColorBrush(color);
            el.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
            el.RenderTransform = new ScaleTransform(1.0, 1.0);
            Canvas.SetLeft(el, x - size * 0.5);
            Canvas.SetTop(el, y - size * 0.5);
            _fxCanvas.Children.Add(el);

            _particles.Add(new FxParticle
            {
                Visual = el,
                X = x,
                Y = y,
                Vx = vx,
                Vy = vy,
                Life = life,
                MaxLife = life,
                StartScale = 1.0,
                EndScale = 0.15,
                Gravity = gravity
            });
        }

        private void SpawnTextParticle(double x, double y, double vx, double vy, string text, System.Windows.Media.Color color, double fontSize, double life)
        {
            if (_particles.Count > 50) return;
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            tb.FontWeight = FontWeights.Bold;
            tb.FontSize = fontSize;
            tb.Foreground = new SolidColorBrush(color);
            tb.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
            tb.RenderTransform = new ScaleTransform(0.7, 0.7);
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            _fxCanvas.Children.Add(tb);

            _particles.Add(new FxParticle
            {
                Visual = tb,
                X = x,
                Y = y,
                Vx = vx,
                Vy = vy,
                Life = life,
                MaxLife = life,
                StartScale = 0.7,
                EndScale = 1.25,
                Gravity = -8.0
            });
        }

        private void SpawnBurst(int count, System.Windows.Media.Color baseColor)
        {
            double cx = Width * 0.5;
            double cy = Height * 0.5;
            for (int i = 0; i < count; i++)
            {
                double ang = (Math.PI * 2.0 * i / count) + (_rng.NextDouble() - 0.5) * 0.4;
                double spd = 55.0 + _rng.NextDouble() * 85.0;
                double size = 4.0 + _rng.NextDouble() * 4.0;
                SpawnCircleParticle(cx, cy, Math.Cos(ang) * spd, Math.Sin(ang) * spd - 20.0, size, baseColor, 0.45 + _rng.NextDouble() * 0.3, 120.0);
            }
        }

        private void UpdateParticles(double dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                FxParticle p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _fxCanvas.Children.Remove(p.Visual);
                    _particles.RemoveAt(i);
                    continue;
                }

                p.Vy += p.Gravity * dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;

                double t = 1.0 - (p.Life / p.MaxLife);
                double scale = p.StartScale + (p.EndScale - p.StartScale) * t;
                double alpha = Math.Max(0.0, Math.Min(1.0, (p.Life / p.MaxLife) * 1.4));

                Canvas.SetLeft(p.Visual, p.X);
                Canvas.SetTop(p.Visual, p.Y);
                p.Visual.Opacity = alpha;
                ScaleTransform st = p.Visual.RenderTransform as ScaleTransform;
                if (st != null)
                {
                    st.ScaleX = scale;
                    st.ScaleY = scale;
                }
            }
        }

        private void EmitAmbientParticles(double dt, double bobY)
        {
            double cx = Width * 0.5;
            double cy = Height * 0.5 + bobY;

            bool thrustersOn = (_state != PetState.Recharging && _state != PetState.Sleeping
                && _state != PetState.Crashed && _state != PetState.Damaged);

            if (thrustersOn)
            {
                double interval = (_state == PetState.SpeedDash) ? 0.025 : 0.075;
                _thrusterTimer += dt;
                if (_thrusterTimer >= interval)
                {
                    _thrusterTimer = 0.0;
                    double rotorOffset = _petSize * 0.30;
                    double rotorY = cy + _petSize * 0.24;

                    if (_state == PetState.SpeedDash)
                    {
                        double dir = (_velX < 0) ? -1.0 : 1.0;
                        double trailX = cx - dir * (_petSize * 0.24);
                        double trailY = cy + (_rng.NextDouble() - 0.5) * 18.0;
                        System.Windows.Media.Color flame = (_rng.Next(2) == 0)
                            ? System.Windows.Media.Color.FromRgb(255, 175, 55)
                            : System.Windows.Media.Color.FromRgb(255, 95, 45);
                        SpawnCircleParticle(trailX, trailY, -dir * (130 + _rng.NextDouble() * 60), (_rng.NextDouble() - 0.5) * 20, 6.0 + _rng.NextDouble() * 4.0, flame, 0.28, 0);
                    }
                    else
                    {
                        double side = (_state == PetState.Wave) ? -1.0 : ((_rng.Next(2) == 0) ? -1.0 : 1.0);
                        double px = cx + side * rotorOffset + (_rng.NextDouble() - 0.5) * 6.0;
                        System.Windows.Media.Color ember = (_rng.Next(2) == 0)
                            ? System.Windows.Media.Color.FromRgb(255, 200, 85)
                            : System.Windows.Media.Color.FromRgb(255, 125, 50);
                        SpawnCircleParticle(px, rotorY, (_rng.NextDouble() - 0.5) * 14.0, 48.0 + _rng.NextDouble() * 28.0, 3.2 + _rng.NextDouble() * 2.2, ember, 0.28, 20.0);
                    }
                }
            }

            _particleTimer += dt;
            if (_state == PetState.Sleeping && _particleTimer >= 0.75)
            {
                _particleTimer = 0.0;
                SpawnTextParticle(cx + _petSize * 0.22, cy - _petSize * 0.22, 10.0, -24.0, "Z", System.Windows.Media.Color.FromRgb(170, 210, 255), 13.0, 1.3);
            }
            else if (_state == PetState.Recharging && _particleTimer >= 0.24)
            {
                _particleTimer = 0.0;
                double px = cx + (_rng.NextDouble() - 0.5) * _petSize * 0.45;
                double py = cy + _petSize * 0.16;
                SpawnCircleParticle(px, py, (_rng.NextDouble() - 0.5) * 10.0, -35.0 - _rng.NextDouble() * 20.0, 4.2, System.Windows.Media.Color.FromRgb(85, 245, 130), 0.72, -10.0);
            }
            else if ((_state == PetState.Damaged || _state == PetState.Crashed) && _particleTimer >= 0.16)
            {
                _particleTimer = 0.0;
                double px = cx + (_rng.NextDouble() - 0.5) * 24.0;
                double py = cy - _petSize * 0.18;
                if (_rng.Next(4) == 0)
                    SpawnCircleParticle(px, py, (_rng.NextDouble() - 0.5) * 55.0, -45.0, 3.5, System.Windows.Media.Color.FromRgb(110, 235, 255), 0.28, 120.0);
                else
                    SpawnCircleParticle(px, py, (_rng.NextDouble() - 0.5) * 14.0, -30.0, 8.0 + _rng.NextDouble() * 4.0, System.Windows.Media.Color.FromArgb(170, 150, 158, 170), 0.85, -12.0);
            }
            else if ((_state == PetState.Happy || _state == PetState.Victory) && _particleTimer >= 0.26)
            {
                _particleTimer = 0.0;
                double px = cx + (_rng.NextDouble() - 0.5) * _petSize * 0.6;
                double py = cy - _petSize * 0.15;
                SpawnTextParticle(px, py, (_rng.NextDouble() - 0.5) * 18.0, -32.0, "*", System.Windows.Media.Color.FromRgb(255, 230, 85), 14.0, 0.75);
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            const double dt = 0.016;
            _animTime += dt;
            _stateElapsed += dt;
            _stateTimer -= dt;

            // 1. Natural blinking cycle
            double blinkVal = 0.0;
            if (_blinkPhase >= 0.0)
            {
                _blinkPhase += dt * 5.8;
                if (_blinkPhase >= 1.0)
                {
                    _blinkPhase = -1.0;
                    _nextBlinkIn = 2.4 + _rng.NextDouble() * 3.8;
                }
                else
                {
                    blinkVal = Math.Sin(_blinkPhase * Math.PI);
                }
            }
            else
            {
                _nextBlinkIn -= dt;
                if (_nextBlinkIn <= 0.0) _blinkPhase = 0.0;
            }

            // 2. Smooth cursor eye-tracking (drone looks right at your mouse!)
            System.Windows.Point cur = GetGlobalCursorWpf();
            double cdx = cur.X - (_posX + Width * 0.5);
            double cdy = cur.Y - (_posY + Height * 0.5);
            double cdist = Math.Max(1.0, Math.Sqrt(cdx * cdx + cdy * cdy));
            double targetLookX = Math.Max(-1.0, Math.Min(1.0, cdx / Math.Max(160.0, cdist)));
            double targetLookY = Math.Max(-1.0, Math.Min(1.0, cdy / Math.Max(160.0, cdist)));
            if (_state == PetState.Patrol || _state == PetState.SpeedDash)
            {
                // Look in direction of flight when moving fast
                targetLookX = Math.Max(-1.0, Math.Min(1.0, _velX / 180.0));
                targetLookY = Math.Max(-1.0, Math.Min(1.0, _velY / 180.0));
            }
            _lookX += (targetLookX - _lookX) * Math.Min(1.0, dt * 8.0);
            _lookY += (targetLookY - _lookY) * Math.Min(1.0, dt * 8.0);

            // 3. Spring-damper squash & stretch
            const double stiffness = 190.0;
            const double damping = 14.0;
            _squashVelX += ((1.0 - _squashX) * stiffness - _squashVelX * damping) * dt;
            _squashVelY += ((1.0 - _squashY) * stiffness - _squashVelY * damping) * dt;
            _squashX += _squashVelX * dt;
            _squashY += _squashVelY * dt;

            // 4. Spring-physics flexible antenna whip
            double targetAntenna = Math.Max(-16.0, Math.Min(16.0, -(_isDragging ? _dragVelX * 1.4 : _velX * 0.045)));
            _antennaVel += ((targetAntenna - _antennaBend) * 140.0 - _antennaVel * 10.0) * dt;
            _antennaBend += _antennaVel * dt;

            // 5. Update energy
            if (_state == PetState.Recharging)
            {
                _energy = Math.Min(100.0, _energy + dt * 6.5);
                if (_energy >= 99.5)
                {
                    _energy = 100.0;
                    EnterState(PetState.Victory, 2.6);
                }
            }
            else if (_state == PetState.Sleeping)
            {
                _energy = Math.Min(100.0, _energy + dt * 2.2);
            }
            else if (_state == PetState.SpeedDash)
            {
                _energy = Math.Max(0.0, _energy - dt * 1.4);
            }
            else if (_state != PetState.Dragged)
            {
                _energy = Math.Max(0.0, _energy - dt * 0.16);
            }

            if (_energy < 14.0 && _state != PetState.Recharging && _state != PetState.GoingToDock
                && _state != PetState.Dragged && _state != PetState.Thrown && _state != PetState.Crashed)
            {
                StartDocking();
            }

            if (_hudBadge.Opacity > 0.01)
            {
                _hudText.Text = string.Format("BAT {0:0}%  |  {1}", _energy, _state.ToString());
            }

            double bobY = 0.0;
            double targetTilt = 0.0;
            double breathScale = 1.0 + Math.Sin(_animTime * 3.4) * 0.018;

            switch (_state)
            {
                case PetState.Idle:
                    bobY = Math.Sin(_animTime * 3.2) * 6.5;
                    targetTilt = _lookX * 5.0 + Math.Sin(_animTime * 1.6) * 2.0;
                    _velX *= 0.88;
                    _velY *= 0.88;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Wave:
                    bobY = Math.Sin(_animTime * 4.5) * 5.0;
                    targetTilt = -6.0 + Math.Sin(_stateElapsed * 6.0) * 3.0;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Happy:
                    bobY = -Math.Abs(Math.Sin(_stateElapsed * 7.8)) * 15.0;
                    targetTilt = Math.Sin(_stateElapsed * 7.8) * 9.0;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Victory:
                    if (_stateElapsed < 0.85)
                    {
                        bobY = -Math.Sin((_stateElapsed / 0.85) * Math.PI) * 20.0;
                        _smoothTilt = (_stateElapsed / 0.85) * 360.0;
                        targetTilt = _smoothTilt;
                    }
                    else
                    {
                        bobY = -Math.Abs(Math.Sin(_stateElapsed * 7.5)) * 10.0;
                        targetTilt = Math.Sin(_stateElapsed * 7.5) * 7.0;
                    }
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Dizzy:
                    bobY = Math.Sin(_animTime * 6.0) * 6.0;
                    targetTilt = Math.Sin(_animTime * 10.0) * 16.0;
                    if (_stateTimer <= 0) EnterState(PetState.PlayfulShake, 1.3);
                    break;

                case PetState.Scanning:
                    bobY = Math.Sin(_animTime * 3.0) * 4.0;
                    targetTilt = Math.Sin(_stateElapsed * 3.4) * 8.0;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Curious:
                    bobY = Math.Sin(_animTime * 3.4) * 5.5;
                    targetTilt = 11.0 + Math.Sin(_stateElapsed * 2.4) * 4.0;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Confused:
                    bobY = Math.Sin(_animTime * 3.4) * 5.0;
                    targetTilt = -12.0 + Math.Sin(_stateElapsed * 3.0) * 4.0;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Alert:
                    bobY = Math.Sin(_animTime * 16.0) * 4.0;
                    targetTilt = Math.Sin(_animTime * 22.0) * 6.0;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.PlayfulShake:
                    bobY = Math.Sin(_animTime * 5.0) * 4.5;
                    targetTilt = Math.Sin(_animTime * 18.0) * 12.0;
                    if (_stateTimer <= 0) ChooseNextAutonomousState();
                    break;

                case PetState.Sleeping:
                    bobY = Math.Sin(_animTime * 1.3) * 3.5;
                    breathScale = 1.0 + Math.Sin(_animTime * 1.6) * 0.032;
                    targetTilt = 4.0;
                    if (_stateTimer <= 0 && _energy > 50.0) ChooseNextAutonomousState();
                    break;

                case PetState.Recharging:
                    bobY = 0.0;
                    targetTilt = 0.0;
                    breathScale = 1.0 + Math.Sin(_animTime * 2.5) * 0.015;
                    break;

                case PetState.GoingToDock:
                    {
                        double dx = _targetX - _posX;
                        double dy = _targetY - _posY;
                        double dist = Math.Sqrt(dx * dx + dy * dy);
                        if (dist < 8.0)
                        {
                            _posX = _targetX;
                            _posY = _targetY;
                            _velX = 0;
                            _velY = 0;
                            EnterState(PetState.Recharging, 30.0);
                        }
                        else
                        {
                            double desiredSpeed = Math.Min(195.0, Math.Max(45.0, dist * 2.4));
                            double desiredVx = (dx / dist) * desiredSpeed;
                            double desiredVy = (dy / dist) * desiredSpeed;
                            _velX += (desiredVx - _velX) * Math.Min(1.0, dt * 6.0);
                            _velY += (desiredVy - _velY) * Math.Min(1.0, dt * 6.0);
                            _posX += _velX * dt;
                            _posY += _velY * dt;
                            targetTilt = Math.Max(-15.0, Math.Min(15.0, _velX * 0.07));
                            bobY = Math.Sin(_animTime * 4.0) * 2.5;
                        }
                        break;
                    }

                case PetState.Patrol:
                    {
                        double dx = _targetX - _posX;
                        double dy = _targetY - _posY;
                        double dist = Math.Sqrt(dx * dx + dy * dy);
                        if (dist < 14.0 || _stateTimer <= 0)
                        {
                            _velX *= 0.85;
                            _velY *= 0.85;
                            ChooseNextAutonomousState();
                        }
                        else
                        {
                            double desiredSpeed = Math.Min(210.0, Math.Max(40.0, dist * 2.0));
                            double desiredVx = (dx / dist) * desiredSpeed;
                            double desiredVy = (dy / dist) * desiredSpeed;
                            _velX += (desiredVx - _velX) * Math.Min(1.0, dt * 4.5);
                            _velY += (desiredVy - _velY) * Math.Min(1.0, dt * 4.5);
                            _posX += _velX * dt;
                            _posY += _velY * dt;
                            targetTilt = Math.Max(-18.0, Math.Min(18.0, _velX * 0.085));
                            bobY = Math.Sin(_animTime * 4.4) * 4.0;
                        }
                        break;
                    }

                case PetState.SpeedDash:
                    {
                        double dx = _targetX - _posX;
                        double dy = _targetY - _posY;
                        double dist = Math.Sqrt(dx * dx + dy * dy);
                        if (dist < 22.0 || _stateTimer <= 0)
                        {
                            _velX *= 0.35;
                            _velY *= 0.35;
                            TriggerSquash(0.84, 1.18);
                            EnterState(PetState.Idle, 1.8);
                        }
                        else
                        {
                            double speed = 540.0;
                            double desiredVx = (dx / dist) * speed;
                            double desiredVy = (dy / dist) * speed;
                            _velX += (desiredVx - _velX) * Math.Min(1.0, dt * 10.0);
                            _velY += (desiredVy - _velY) * Math.Min(1.0, dt * 10.0);
                            _posX += _velX * dt;
                            _posY += _velY * dt;
                            targetTilt = (_velX < 0 ? -24.0 : 24.0);
                            bobY = Math.Sin(_animTime * 16.0) * 2.5;
                        }
                        break;
                    }

                case PetState.FollowCursor:
                    {
                        double goalX = cur.X - Width * 0.5 + 65;
                        double goalY = cur.Y - Height * 0.5 - 45;
                        double dx = goalX - _posX;
                        double dy = goalY - _posY;
                        double dist = Math.Sqrt(dx * dx + dy * dy);

                        if (dist > 34.0)
                        {
                            double desiredSpeed = Math.Min(300.0, dist * 2.5);
                            double desiredVx = (dx / dist) * desiredSpeed;
                            double desiredVy = (dy / dist) * desiredSpeed;
                            _velX += (desiredVx - _velX) * Math.Min(1.0, dt * 6.5);
                            _velY += (desiredVy - _velY) * Math.Min(1.0, dt * 6.5);
                            _posX += _velX * dt;
                            _posY += _velY * dt;
                            targetTilt = Math.Max(-18.0, Math.Min(18.0, _velX * 0.075));
                        }
                        else
                        {
                            _velX *= 0.85;
                            _velY *= 0.85;
                            targetTilt = _lookX * 6.0;
                        }
                        bobY = Math.Sin(_animTime * 4.0) * 5.0;
                        if (!_followCursorMode && _stateTimer <= 0) ChooseNextAutonomousState();
                        break;
                    }

                case PetState.Dragged:
                    targetTilt = Math.Max(-28.0, Math.Min(28.0, _dragVelX * 0.9));
                    break;

                case PetState.Thrown:
                    {
                        Rect work = SystemParameters.WorkArea;
                        _velY += 1250.0 * dt;
                        _posX += _velX * dt;
                        _posY += _velY * dt;
                        _velX *= 0.992;

                        bool bouncedHard = false;
                        double speed = Math.Sqrt(_velX * _velX + _velY * _velY);

                        if (_posX < work.Left - 20)
                        {
                            _posX = work.Left - 20;
                            _velX = -_velX * 0.58;
                            TriggerSquash(0.74, 1.26);
                            if (speed > 420) bouncedHard = true;
                        }
                        else if (_posX > work.Right - Width + 20)
                        {
                            _posX = work.Right - Width + 20;
                            _velX = -_velX * 0.58;
                            TriggerSquash(0.74, 1.26);
                            if (speed > 420) bouncedHard = true;
                        }

                        if (_posY < work.Top - 20)
                        {
                            _posY = work.Top - 20;
                            _velY = -_velY * 0.55;
                            TriggerSquash(1.24, 0.76);
                            if (speed > 420) bouncedHard = true;
                        }
                        else if (_posY > work.Bottom - Height + 38)
                        {
                            _posY = work.Bottom - Height + 38;
                            if (Math.Abs(_velY) > 380)
                            {
                                bouncedHard = true;
                                _velY = -_velY * 0.42;
                                _velX *= 0.72;
                            }
                            else
                            {
                                _velY = 0;
                                _velX *= 0.82;
                            }
                        }

                        _smoothTilt = (_animTime * 540.0) % 360.0;
                        targetTilt = _smoothTilt;

                        if (bouncedHard)
                        {
                            EnterState(PetState.Crashed, 1.3);
                        }
                        else if (Math.Abs(_velX) < 35 && Math.Abs(_velY) < 35 && _posY >= work.Bottom - Height + 34)
                        {
                            EnterState(PetState.Dizzy, 2.0);
                        }
                        break;
                    }

                case PetState.Crashed:
                    {
                        Rect work = SystemParameters.WorkArea;
                        _velX *= 0.88;
                        _velY += 900.0 * dt;
                        _posX += _velX * dt;
                        _posY = Math.Min(work.Bottom - Height + 38, _posY + _velY * dt);
                        targetTilt = 26.0;
                        if (_stateTimer <= 0) EnterState(PetState.Damaged, 1.8);
                        break;
                    }

                case PetState.Damaged:
                    bobY = Math.Sin(_animTime * 2.8) * 2.5;
                    targetTilt = -10.0 + Math.Sin(_animTime * 5.0) * 4.0;
                    if (_stateTimer <= 0) EnterState(PetState.PlayfulShake, 1.3);
                    break;
            }

            if (_state != PetState.Thrown && !(_state == PetState.Victory && _stateElapsed < 0.85))
            {
                if (_smoothTilt > 180.0) _smoothTilt -= 360.0;
                _smoothTilt += (targetTilt - _smoothTilt) * Math.Min(1.0, dt * 10.0);
            }

            ClampToScreen();
            Left = _posX;
            Top = _posY;

            // Push live state to 60-FPS articulated vector drone rig!
            DroneRenderState rs = _droneRig.RenderState;
            rs.State = _state;
            rs.Time = _animTime;
            rs.StateElapsed = _stateElapsed;
            rs.VelX = _velX;
            rs.VelY = _velY;
            rs.LookX = _lookX;
            rs.LookY = _lookY;
            rs.Blink = blinkVal;
            rs.Energy = _energy;
            rs.SquashX = _squashX * breathScale;
            rs.SquashY = _squashY * (2.0 - breathScale);
            rs.BodyTilt = _smoothTilt;
            rs.BobY = bobY;
            rs.AntennaBend = _antennaBend;
            _droneRig.Redraw();

            EmitAmbientParticles(dt, bobY);
            UpdateParticles(dt);
        }

        private void ChooseNextAutonomousState()
        {
            if (_followCursorMode)
            {
                EnterState(PetState.FollowCursor, 5.0);
                return;
            }

            if (_energy < 22.0)
            {
                StartDocking();
                return;
            }

            int roll = _rng.Next(100);
            if (roll < 36)
                EnterState(PetState.Patrol, 3.5 + _rng.NextDouble() * 3.0);
            else if (roll < 56)
                EnterState(PetState.Idle, 2.5 + _rng.NextDouble() * 3.0);
            else if (roll < 66)
                EnterState(PetState.SpeedDash, 2.2);
            else if (roll < 76)
                EnterState(PetState.Scanning, 2.8);
            else if (roll < 84)
                EnterState(PetState.Curious, 2.4);
            else if (roll < 90)
                EnterState(PetState.Confused, 2.0);
            else if (roll < 95)
                EnterState(PetState.PlayfulShake, 1.8);
            else
                EnterState(PetState.Sleeping, 5.5);
        }

        private void OnMouseEnter(object sender, MouseEventArgs e)
        {
            _lastHoverPt = e.GetPosition(this);
            _petRubAccum = 0.0;
            _hudBadge.BeginAnimation(OpacityProperty, new DoubleAnimation(0.95, TimeSpan.FromMilliseconds(180)));
        }

        private void OnMouseLeave(object sender, MouseEventArgs e)
        {
            _hudBadge.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260)));
        }

        private void OnMouseLeftDown(object sender, MouseButtonEventArgs e)
        {
            _isDragging = true;
            _movedDuringDrag = false;
            _shakeAccum = 0.0;
            _dragOffset = e.GetPosition(this);
            System.Windows.Point cur = GetGlobalCursorWpf();
            _lastMouseX = cur.X;
            _lastMouseY = cur.Y;
            _dragVelX = 0;
            _dragVelY = 0;

            CaptureMouse();
            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging)
            {
                System.Windows.Point cur = GetGlobalCursorWpf();
                double dx = cur.X - _lastMouseX;
                double dy = cur.Y - _lastMouseY;

                if (Math.Abs(dx) > 2 || Math.Abs(dy) > 2)
                {
                    if (!_movedDuringDrag)
                    {
                        _movedDuringDrag = true;
                        EnterState(PetState.Dragged, 999);
                    }
                }

                _dragVelX = _dragVelX * 0.55 + dx * 0.45;
                _dragVelY = _dragVelY * 0.55 + dy * 0.45;

                if (Math.Abs(dx) > 8)
                {
                    double sign = Math.Sign(dx);
                    if (_lastShakeSign != 0 && sign != _lastShakeSign)
                    {
                        _shakeAccum += 1.0;
                        if (_shakeAccum >= 6.0 && _state != PetState.Dizzy)
                        {
                            _state = PetState.Dizzy;
                        }
                    }
                    _lastShakeSign = sign;
                }

                _posX = cur.X - _dragOffset.X;
                _posY = cur.Y - _dragOffset.Y;
                _lastMouseX = cur.X;
                _lastMouseY = cur.Y;
                Left = _posX;
                Top = _posY;
            }
            else
            {
                System.Windows.Point pt = e.GetPosition(this);
                double dist = Math.Sqrt(Math.Pow(pt.X - _lastHoverPt.X, 2) + Math.Pow(pt.Y - _lastHoverPt.Y, 2));
                _lastHoverPt = pt;
                _petRubAccum += dist;
                if (_petRubAccum > 220.0 && (DateTime.Now - _lastPetReact).TotalSeconds > 2.2
                    && _state != PetState.Recharging && _state != PetState.Thrown && _state != PetState.Crashed)
                {
                    _petRubAccum = 0.0;
                    _lastPetReact = DateTime.Now;
                    EnterState(PetState.Happy, 2.2);
                    SoundEffects.PlayHappy();
                }
            }
        }

        private void OnMouseLeftUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            ReleaseMouseCapture();

            if (!_movedDuringDrag)
            {
                DateTime now = DateTime.Now;
                if ((now - _lastClickTime).TotalMilliseconds < 360)
                {
                    if (_rng.Next(2) == 0)
                    {
                        EnterState(PetState.Wave, 2.5);
                        SoundEffects.PlayWave();
                    }
                    else
                    {
                        EnterState(PetState.Victory, 2.6);
                    }
                }
                else
                {
                    if (_state == PetState.Sleeping)
                    {
                        EnterState(PetState.Confused, 1.8);
                    }
                    else
                    {
                        EnterState(PetState.Happy, 2.2);
                        SoundEffects.PlayHappy();
                    }
                }
                _lastClickTime = now;
            }
            else
            {
                if (_shakeAccum >= 6.0)
                {
                    EnterState(PetState.Dizzy, 2.6);
                }
                else
                {
                    double throwSpeed = Math.Sqrt(_dragVelX * _dragVelX + _dragVelY * _dragVelY) * 45.0;
                    if (throwSpeed > 320.0)
                    {
                        _velX = _dragVelX * 45.0;
                        _velY = _dragVelY * 45.0;
                        EnterState(PetState.Thrown, 5.0);
                    }
                    else
                    {
                        TriggerSquash(1.12, 0.88);
                        EnterState(PetState.Idle, 2.0);
                    }
                }
            }
            e.Handled = true;
        }

        private void OnMouseRightUp(object sender, MouseButtonEventArgs e)
        {
            ContextMenu cm = new ContextMenu();

            MenuItem statusItem = new MenuItem();
            statusItem.Header = string.Format("Drone Status  |  Battery: {0:0}%  |  Mood: {1:0}%", _energy, _happiness);
            statusItem.IsEnabled = false;
            cm.Items.Add(statusItem);
            cm.Items.Add(new Separator());

            cm.Items.Add(MakeActionItem("Wave Hello", delegate { EnterState(PetState.Wave, 2.5); SoundEffects.PlayWave(); }));
            cm.Items.Add(MakeActionItem("Scan Area", delegate { EnterState(PetState.Scanning, 3.0); }));
            cm.Items.Add(MakeActionItem("Speed Dash!", delegate { EnterState(PetState.SpeedDash, 2.2); }));
            cm.Items.Add(MakeActionItem("Victory Spin", delegate { EnterState(PetState.Victory, 2.6); }));
            cm.Items.Add(MakeActionItem("Take a Nap", delegate { EnterState(PetState.Sleeping, 12.0); }));
            cm.Items.Add(MakeActionItem("Dock & Recharge", delegate { StartDocking(); }));
            cm.Items.Add(new Separator());

            MenuItem followItem = new MenuItem();
            followItem.Header = "Follow Cursor";
            followItem.IsCheckable = true;
            followItem.IsChecked = _followCursorMode;
            followItem.Click += delegate
            {
                _followCursorMode = !_followCursorMode;
                if (_followCursorMode) EnterState(PetState.FollowCursor, 10.0);
                else EnterState(PetState.Idle, 2.0);
            };
            cm.Items.Add(followItem);

            MenuItem topItem = new MenuItem();
            topItem.Header = "Always on Top";
            topItem.IsCheckable = true;
            topItem.IsChecked = Topmost;
            topItem.Click += delegate { Topmost = !Topmost; };
            cm.Items.Add(topItem);

            MenuItem muteItem = new MenuItem();
            muteItem.Header = "Sound Effects (Beeps)";
            muteItem.IsCheckable = true;
            muteItem.IsChecked = !SoundEffects.Muted;
            muteItem.Click += delegate { SoundEffects.Muted = !SoundEffects.Muted; };
            cm.Items.Add(muteItem);

            MenuItem sizeMenu = new MenuItem();
            sizeMenu.Header = "Drone Size";
            sizeMenu.Items.Add(MakeActionItem("Small (115px)", delegate { SetPetSize(115.0); }));
            sizeMenu.Items.Add(MakeActionItem("Medium (155px)", delegate { SetPetSize(155.0); }));
            sizeMenu.Items.Add(MakeActionItem("Large (210px)", delegate { SetPetSize(210.0); }));
            cm.Items.Add(sizeMenu);

            cm.Items.Add(new Separator());
            cm.Items.Add(MakeActionItem("Reset to Center", delegate { SummonToCenter(); }));
            cm.Items.Add(MakeActionItem("Exit Hover Drone Pet", delegate { Close(); }));

            cm.IsOpen = true;
            e.Handled = true;
        }

        private MenuItem MakeActionItem(string header, Action onClick)
        {
            MenuItem mi = new MenuItem();
            mi.Header = header;
            mi.Click += delegate { onClick(); };
            return mi;
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            _tickTimer.Stop();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            if (_trayIconHandle != IntPtr.Zero)
            {
                DestroyIcon(_trayIconHandle);
                _trayIconHandle = IntPtr.Zero;
            }
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application app = new Application();
            app.Run(new PetWindow());
        }
    }
}
