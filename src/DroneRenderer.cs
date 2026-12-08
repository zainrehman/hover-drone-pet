using System;
using System.Windows;
using System.Windows.Media;

namespace HoverDronePet
{
    public class DroneRenderState
    {
        public PetState State;
        public double Time;
        public double StateElapsed;
        public double VelX;
        public double VelY;
        public double LookX;       // -1..1 normalized cursor look direction
        public double LookY;       // -1..1 normalized cursor look direction
        public double Blink;       // 0 = open, 1 = closed
        public double Energy;      // 0..100
        public double SquashX;     // spring squash/stretch
        public double SquashY;
        public double BodyTilt;    // degrees
        public double BobY;        // vertical hover offset
        public double AntennaBend; // spring lag bend
        public double SpinAngle;   // for victory/thrown 360 spins (radians)
    }

    public class DroneRigView : FrameworkElement
    {
        private readonly DroneRenderState _s = new DroneRenderState();

        // Cached brushes & pens for buttery 60-FPS zero-GC rendering
        private static readonly SolidColorBrush OutlineBrush = Freeze(new SolidColorBrush(Color.FromRgb(28, 31, 38)));
        private static readonly SolidColorBrush DarkMetal = Freeze(new SolidColorBrush(Color.FromRgb(56, 62, 74)));
        private static readonly SolidColorBrush MidMetal = Freeze(new SolidColorBrush(Color.FromRgb(86, 94, 110)));
        private static readonly SolidColorBrush LightMetal = Freeze(new SolidColorBrush(Color.FromRgb(125, 134, 150)));
        private static readonly SolidColorBrush VisorBg = Freeze(new SolidColorBrush(Color.FromRgb(22, 25, 33)));
        private static readonly SolidColorBrush YellowHighlight = Freeze(new SolidColorBrush(Color.FromRgb(255, 224, 115)));
        private static readonly SolidColorBrush YellowShadow = Freeze(new SolidColorBrush(Color.FromRgb(186, 122, 24)));
        private static readonly SolidColorBrush DockBase = Freeze(new SolidColorBrush(Color.FromRgb(48, 54, 66)));
        private static readonly SolidColorBrush DockTrim = Freeze(new SolidColorBrush(Color.FromRgb(92, 102, 118)));

        private static readonly LinearGradientBrush ChassisGrad;
        private static readonly LinearGradientBrush RotorRingGrad;
        private static readonly RadialGradientBrush RedEyeGrad;
        private static readonly RadialGradientBrush CyanEyeGrad;

        private static readonly Pen ThickOutline = Freeze(new Pen(OutlineBrush, 2.4) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        private static readonly Pen ThinOutline = Freeze(new Pen(OutlineBrush, 1.5) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        private static readonly Pen PanelLinePen = Freeze(new Pen(new SolidColorBrush(Color.FromArgb(110, 40, 32, 18)), 1.2));
        private static readonly Pen SpecularPen = Freeze(new Pen(new SolidColorBrush(Color.FromArgb(140, 255, 245, 200)), 1.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });

        static DroneRigView()
        {
            ChassisGrad = new LinearGradientBrush();
            ChassisGrad.StartPoint = new Point(0.15, 0.0);
            ChassisGrad.EndPoint = new Point(0.85, 1.0);
            ChassisGrad.GradientStops.Add(new GradientStop(Color.FromRgb(252, 204, 78), 0.0));
            ChassisGrad.GradientStops.Add(new GradientStop(Color.FromRgb(234, 168, 42), 0.55));
            ChassisGrad.GradientStops.Add(new GradientStop(Color.FromRgb(192, 124, 24), 1.0));
            ChassisGrad.Freeze();

            RotorRingGrad = new LinearGradientBrush();
            RotorRingGrad.StartPoint = new Point(0.0, 0.0);
            RotorRingGrad.EndPoint = new Point(0.0, 1.0);
            RotorRingGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 212, 92), 0.0));
            RotorRingGrad.GradientStops.Add(new GradientStop(Color.FromRgb(220, 152, 34), 0.6));
            RotorRingGrad.GradientStops.Add(new GradientStop(Color.FromRgb(166, 102, 20), 1.0));
            RotorRingGrad.Freeze();

            RedEyeGrad = new RadialGradientBrush();
            RedEyeGrad.GradientOrigin = new Point(0.35, 0.35);
            RedEyeGrad.Center = new Point(0.5, 0.5);
            RedEyeGrad.RadiusX = 0.55;
            RedEyeGrad.RadiusY = 0.55;
            RedEyeGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 225, 210), 0.0));
            RedEyeGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 72, 54), 0.42));
            RedEyeGrad.GradientStops.Add(new GradientStop(Color.FromRgb(165, 18, 22), 1.0));
            RedEyeGrad.Freeze();

            CyanEyeGrad = new RadialGradientBrush();
            CyanEyeGrad.GradientOrigin = new Point(0.35, 0.35);
            CyanEyeGrad.Center = new Point(0.5, 0.5);
            CyanEyeGrad.RadiusX = 0.55;
            CyanEyeGrad.RadiusY = 0.55;
            CyanEyeGrad.GradientStops.Add(new GradientStop(Color.FromRgb(230, 255, 255), 0.0));
            CyanEyeGrad.GradientStops.Add(new GradientStop(Color.FromRgb(64, 235, 255), 0.45));
            CyanEyeGrad.GradientStops.Add(new GradientStop(Color.FromRgb(16, 118, 165), 1.0));
            CyanEyeGrad.Freeze();
        }

        private static T Freeze<T>(T obj) where T : Freezable
        {
            obj.Freeze();
            return obj;
        }

        public DroneRenderState RenderState { get { return _s; } }

        public void Redraw()
        {
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 0 || h <= 0) return;

            // Design coordinate space is 200x200 centered at (100, 100)
            double scale = Math.Min(w, h) / 200.0;
            dc.PushTransform(new TranslateTransform(w * 0.5, h * 0.5));
            dc.PushTransform(new ScaleTransform(scale, scale));

            // 1. Ground shadow / charging dock (does not bob with the drone)
            if (_s.State == PetState.Recharging)
            {
                DrawChargingDock(dc);
            }
            else if (_s.State == PetState.Crashed)
            {
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(75, 0, 0, 0)), null, new Point(0, 44), 46, 10);
            }
            else
            {
                double shadowScale = Math.Max(0.65, 1.0 - (_s.BobY * -0.015));
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(45, 0, 0, 0)), null, new Point(0, 62), 36 * shadowScale, 8 * shadowScale);
            }

            // 2. Apply body bob, squash-and-stretch, and tilt
            double bobOffset = (_s.State == PetState.Recharging) ? 14.0 : _s.BobY;
            dc.PushTransform(new TranslateTransform(0, bobOffset));
            dc.PushTransform(new RotateTransform(_s.BodyTilt));
            dc.PushTransform(new ScaleTransform(_s.SquashX, _s.SquashY));

            // Compute articulated arm & thruster parameters from state
            bool thrustersOn = (_s.State != PetState.Recharging && _s.State != PetState.Sleeping
                && _s.State != PetState.Crashed && _s.State != PetState.Damaged);
            double thrustPower = 1.0;
            if (_s.State == PetState.SpeedDash) thrustPower = 1.75;
            else if (_s.State == PetState.Happy || _s.State == PetState.Victory) thrustPower = 1.3;
            else if (_s.State == PetState.GoingToDock) thrustPower = 0.7;
            else if (_s.VelY < -25) thrustPower = 1.35;

            // Smooth velocity-driven arm sway
            double velBank = Math.Max(-18.0, Math.Min(18.0, _s.VelX * 0.06));
            double leftArmAngle = 14.0 + velBank * 0.6 + Math.Sin(_s.Time * 3.8) * 3.5;
            double rightArmAngle = -14.0 + velBank * 0.6 - Math.Sin(_s.Time * 3.8) * 3.5;

            if (_s.State == PetState.Wave)
            {
                // Right arm lifts high and waves smoothly at 60 FPS!
                rightArmAngle = -128.0 + Math.Sin(_s.StateElapsed * 12.0) * 26.0;
                leftArmAngle = 18.0 + Math.Sin(_s.StateElapsed * 6.0) * 4.0;
            }
            else if (_s.State == PetState.Happy || _s.State == PetState.Victory)
            {
                double flutter = Math.Sin(_s.StateElapsed * 15.0) * 16.0;
                leftArmAngle = 26.0 + flutter;
                rightArmAngle = -26.0 - flutter;
            }
            else if (_s.State == PetState.Sleeping || _s.State == PetState.Recharging)
            {
                leftArmAngle = 32.0;
                rightArmAngle = -32.0;
            }
            else if (_s.State == PetState.Dragged)
            {
                double dangle = Math.Sin(_s.Time * 11.0) * 14.0;
                leftArmAngle = 42.0 + dangle;
                rightArmAngle = -42.0 + dangle;
            }
            else if (_s.State == PetState.Crashed)
            {
                leftArmAngle = 65.0;
                rightArmAngle = -78.0;
            }
            else if (_s.State == PetState.SpeedDash)
            {
                // Tuck rotors back for aerodynamic dash!
                double dir = (_s.VelX < 0) ? -1.0 : 1.0;
                leftArmAngle = 28.0 * dir;
                rightArmAngle = 28.0 * dir;
            }

            // 3. Draw Scan Beam behind/from eye when scanning
            if (_s.State == PetState.Scanning)
            {
                DrawScanBeam(dc);
            }

            // 4. Draw Flexible Spring Antenna on top-left of chassis
            DrawAntenna(dc);

            // 5. Draw Left & Right Articulated Rotor Arms + Spinning Blades + Live Volumetric Flames
            DrawRotorArm(dc, -1, leftArmAngle, thrustersOn, thrustPower, velBank);
            DrawRotorArm(dc, 1, rightArmAngle, thrustersOn && _s.State != PetState.Wave, thrustPower, velBank);

            // 6. Draw Lower Landing Feet / Thruster Belly Pod
            DrawBellyPod(dc);

            // 7. Draw Main Armored Yellow Chassis
            DrawChassis(dc);

            // 8. Draw Expressive Face Visor & Animated Eye
            DrawFaceVisor(dc);

            // 9. Floating Vector Emotes (?, !, Zzz, Dizzy stars)
            DrawEmoteOverlay(dc);

            dc.Pop(); // squash
            dc.Pop(); // tilt
            dc.Pop(); // bob
            dc.Pop(); // scale
            dc.Pop(); // center
        }

        private void DrawChargingDock(DrawingContext dc)
        {
            // Sleek industrial charging pad with glowing green energy strip
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(65, 0, 0, 0)), null, new Point(0, 56), 54, 12);
            Rect baseRect = new Rect(-44, 34, 88, 22);
            dc.DrawRoundedRectangle(DockBase, ThickOutline, baseRect, 8, 8);
            dc.DrawRoundedRectangle(DockTrim, null, new Rect(-38, 37, 76, 5), 2, 2);

            // Animated green battery charge bars on the front of the dock
            int bars = 1 + ((int)(_s.Time * 3.0) % 4);
            double chargeFrac = _s.Energy / 100.0;
            int activeBars = Math.Max(bars, (int)Math.Ceiling(chargeFrac * 4.0));
            for (int i = 0; i < 4; i++)
            {
                double bx = -24 + i * 13;
                bool lit = (i < activeBars);
                Brush b = lit
                    ? new SolidColorBrush(Color.FromRgb(75, 245, 130))
                    : new SolidColorBrush(Color.FromRgb(32, 42, 40));
                dc.DrawRoundedRectangle(b, ThinOutline, new Rect(bx, 44, 10, 7), 2, 2);
            }
        }

        private void DrawAntenna(DrawingContext dc)
        {
            double bend = _s.AntennaBend + Math.Sin(_s.Time * 5.0) * 2.5;
            Point p0 = new Point(-18, -32);
            Point ctrl = new Point(-20 + bend * 0.6, -48);
            Point tip = new Point(-22 + bend, -60);

            PathFigure fig = new PathFigure(p0, new PathSegment[] { new QuadraticBezierSegment(ctrl, tip, true) }, false);
            PathGeometry geo = new PathGeometry(new PathFigure[] { fig });
            dc.DrawGeometry(null, new Pen(DarkMetal, 3.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, geo);
            dc.DrawGeometry(null, new Pen(LightMetal, 1.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, geo);

            // Antenna tip LED (blinks based on state!)
            Color ledCol = Color.FromRgb(255, 195, 65);
            double pulse = 0.55 + 0.45 * Math.Sin(_s.Time * 4.0);
            if (_s.State == PetState.Alert) { ledCol = Color.FromRgb(255, 50, 50); pulse = 0.5 + 0.5 * Math.Sin(_s.Time * 20.0); }
            else if (_s.State == PetState.Scanning) { ledCol = Color.FromRgb(70, 240, 255); pulse = 0.6 + 0.4 * Math.Sin(_s.Time * 12.0); }
            else if (_s.State == PetState.Recharging) { ledCol = Color.FromRgb(80, 250, 135); }
            else if (_s.State == PetState.Sleeping) { ledCol = Color.FromRgb(100, 140, 210); pulse = 0.35 + 0.25 * Math.Sin(_s.Time * 1.8); }

            // Soft LED halo
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(120 * pulse), ledCol.R, ledCol.G, ledCol.B)), null, tip, 7.5, 7.5);
            dc.DrawEllipse(new SolidColorBrush(ledCol), ThinOutline, tip, 3.5, 3.5);
        }

        private void DrawRotorArm(DrawingContext dc, int side, double angleDeg, bool thrusterOn, double thrustPower, double velBank)
        {
            // Shoulder joint sits on left (-32, -4) or right (+32, -4)
            Point shoulder = new Point(side * 30.0, -4.0);

            dc.PushTransform(new TranslateTransform(shoulder.X, shoulder.Y));
            dc.PushTransform(new RotateTransform(angleDeg));

            // Shoulder armor cap
            dc.DrawRoundedRectangle(ChassisGrad, ThickOutline, new Rect(side < 0 ? -12 : -4, -10, 16, 14), 5, 5);

            // Hydraulic arm strut extending outward and slightly down
            Point elbow = new Point(side * 24.0, 18.0);
            dc.DrawLine(new Pen(OutlineBrush, 9.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(0, 0), elbow);
            dc.DrawLine(new Pen(MidMetal, 5.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(0, 0), elbow);
            dc.DrawLine(new Pen(LightMetal, 1.8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new Point(0, -1), new Point(elbow.X, elbow.Y - 1));

            // Rotor pod counter-rotates slightly to stay level with horizon while hovering
            dc.PushTransform(new TranslateTransform(elbow.X, elbow.Y));
            double counterRot = (_s.State == PetState.Wave && side > 0) ? 0.0 : (-angleDeg * 0.72 - velBank * 0.35);
            dc.PushTransform(new RotateTransform(counterRot));

            // Volumetric 60-FPS Thruster Flame beneath rotor
            if (thrusterOn)
            {
                DrawThrusterFlame(dc, thrustPower, side);
            }

            // Rotor housing (3D perspective oval ring)
            dc.DrawEllipse(DarkMetal, ThickOutline, new Point(0, 4), 21, 9.5);
            dc.DrawEllipse(RotorRingGrad, ThickOutline, new Point(0, 0), 22, 10);
            dc.DrawEllipse(VisorBg, ThinOutline, new Point(0, -0.5), 16.5, 6.2);

            // Spinning 60-FPS turbine blades inside the ring!
            double bladePhase = _s.Time * (thrusterOn ? 24.0 : 2.0) * side;
            Pen bladePen = new Pen(new SolidColorBrush(Color.FromArgb(thrusterOn ? (byte)165 : (byte)220, 170, 182, 200)), thrusterOn ? 2.2 : 2.6);
            for (int b = 0; b < 3; b++)
            {
                double a = bladePhase + (b * Math.PI / 3.0);
                double bx = Math.Cos(a) * 15.0;
                double by = Math.Sin(a) * 5.2;
                dc.DrawLine(bladePen, new Point(-bx, -by - 0.5), new Point(bx, by - 0.5));
            }
            // Center rotor hub cap
            dc.DrawEllipse(MidMetal, ThinOutline, new Point(0, -0.5), 4.2, 2.2);

            dc.Pop(); // counterRot
            dc.Pop(); // elbow
            dc.Pop(); // angleDeg
            dc.Pop(); // shoulder
        }

        private void DrawThrusterFlame(DrawingContext dc, double power, int side)
        {
            double flicker = 0.85 + 0.25 * Math.Sin(_s.Time * 38.0 + side * 1.7) + 0.12 * Math.Cos(_s.Time * 61.0);
            double len = (24.0 * power) * flicker;
            double width = (11.5 * Math.Min(1.3, power)) * (0.92 + 0.08 * flicker);

            // Outer soft orange glow
            LinearGradientBrush outerGrad = new LinearGradientBrush(
                Color.FromArgb(215, 255, 115, 28),
                Color.FromArgb(0, 255, 60, 10),
                new Point(0.5, 0.0), new Point(0.5, 1.0));
            DrawFlameTeardrop(dc, outerGrad, 0, 9, width * 1.25, len * 1.18);

            // Mid golden flame
            LinearGradientBrush midGrad = new LinearGradientBrush(
                Color.FromArgb(245, 255, 215, 75),
                Color.FromArgb(30, 255, 130, 25),
                new Point(0.5, 0.0), new Point(0.5, 1.0));
            DrawFlameTeardrop(dc, midGrad, 0, 9, width * 0.78, len * 0.82);

            // White-hot inner core
            LinearGradientBrush coreGrad = new LinearGradientBrush(
                Color.FromArgb(255, 255, 252, 235),
                Color.FromArgb(0, 255, 225, 120),
                new Point(0.5, 0.0), new Point(0.5, 1.0));
            DrawFlameTeardrop(dc, coreGrad, 0, 9, width * 0.42, len * 0.48);
        }

        private void DrawFlameTeardrop(DrawingContext dc, Brush brush, double x, double topY, double halfW, double len)
        {
            PathFigure fig = new PathFigure(new Point(x - halfW, topY), new PathSegment[]
            {
                new QuadraticBezierSegment(new Point(x - halfW * 0.85, topY + len * 0.55), new Point(x, topY + len), true),
                new QuadraticBezierSegment(new Point(x + halfW * 0.85, topY + len * 0.55), new Point(x + halfW, topY), true)
            }, true);
            PathGeometry geo = new PathGeometry(new PathFigure[] { fig });
            dc.DrawGeometry(brush, null, geo);
        }

        private void DrawBellyPod(DrawingContext dc)
        {
            // Industrial lower chin/chassis pod
            dc.DrawRoundedRectangle(DarkMetal, ThickOutline, new Rect(-18, 22, 36, 15), 5, 5);
            dc.DrawRoundedRectangle(MidMetal, ThinOutline, new Rect(-11, 25, 22, 9), 3, 3);
            // Tiny vent slots
            dc.DrawLine(ThinOutline, new Point(-6, 29.5), new Point(6, 29.5));
        }

        private void DrawChassis(DrawingContext dc)
        {
            // Main beveled octagonal-rounded yellow industrial body
            Rect body = new Rect(-33, -34, 66, 60);
            dc.DrawRoundedRectangle(ChassisGrad, ThickOutline, body, 15, 15);

            // Side recessed metallic cheek plates
            dc.DrawRoundedRectangle(DarkMetal, ThinOutline, new Rect(-33, -14, 6, 24), 2, 2);
            dc.DrawRoundedRectangle(DarkMetal, ThinOutline, new Rect(27, -14, 6, 24), 2, 2);

            // Top metallic hatch plate
            dc.DrawRoundedRectangle(MidMetal, ThinOutline, new Rect(-14, -33, 28, 9), 3, 3);
            dc.DrawLine(SpecularPen, new Point(-18, -28), new Point(18, -28));

            // Subtle armor panel seams & rivets
            dc.DrawLine(PanelLinePen, new Point(-26, -18), new Point(26, -18));
            dc.DrawLine(PanelLinePen, new Point(-24, 18), new Point(24, 18));

            // Corner bolts
            dc.DrawEllipse(YellowShadow, null, new Point(-24, -24), 2.0, 2.0);
            dc.DrawEllipse(YellowShadow, null, new Point(24, -24), 2.0, 2.0);
            dc.DrawEllipse(YellowShadow, null, new Point(-24, 16), 2.0, 2.0);
            dc.DrawEllipse(YellowShadow, null, new Point(24, 16), 2.0, 2.0);

            // Specular highlight along upper-left armor bevel
            dc.DrawLine(SpecularPen, new Point(-26, -22), new Point(-26, -4));
        }

        private void DrawFaceVisor(DrawingContext dc)
        {
            // Recessed dark visor housing in the center of the chassis
            Rect visorOuter = new Rect(-21, -17, 42, 34);
            dc.DrawRoundedRectangle(DarkMetal, ThickOutline, visorOuter, 10, 10);

            Rect visorInner = new Rect(-17.5, -13.5, 35, 27);
            dc.DrawRoundedRectangle(VisorBg, ThinOutline, visorInner, 7, 7);

            // Cursor-tracking eye offset inside visor
            double ex = _s.LookX * 5.2;
            double ey = _s.LookY * 3.8;
            Point eyeCenter = new Point(ex, ey);

            if (_s.State == PetState.Happy || _s.State == PetState.Victory)
            {
                // Glowing curved ^^ happy eyes!
                Pen glowPen = new Pen(new SolidColorBrush(Color.FromArgb(110, 255, 110, 75)), 5.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                Pen eyePen = new Pen(new SolidColorBrush(Color.FromRgb(255, 185, 120)), 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

                DrawHappyArc(dc, glowPen, -7.5 + ex * 0.4, 1.5 + ey * 0.4);
                DrawHappyArc(dc, glowPen, 7.5 + ex * 0.4, 1.5 + ey * 0.4);
                DrawHappyArc(dc, eyePen, -7.5 + ex * 0.4, 1.5 + ey * 0.4);
                DrawHappyArc(dc, eyePen, 7.5 + ex * 0.4, 1.5 + ey * 0.4);
            }
            else if (_s.State == PetState.Sleeping)
            {
                // Peaceful closed sleeping eye line + dim blue standby dot
                Pen sleepPen = new Pen(new SolidColorBrush(Color.FromRgb(120, 165, 225)), 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                dc.DrawLine(sleepPen, new Point(-8, 1), new Point(8, 1));
            }
            else if (_s.State == PetState.Dizzy || _s.State == PetState.Crashed)
            {
                // Spinning dizzy spiral / X eye
                dc.PushTransform(new TranslateTransform(0, 0));
                dc.PushTransform(new RotateTransform((_s.Time * 320.0) % 360.0));
                Pen spinPen = new Pen(new SolidColorBrush(Color.FromRgb(255, 140, 75)), 2.4) { StartLineCap = PenLineCap.Round };
                dc.DrawEllipse(null, spinPen, new Point(0, 0), 8, 8);
                dc.DrawLine(spinPen, new Point(-5, -5), new Point(5, 5));
                dc.DrawLine(spinPen, new Point(5, -5), new Point(-5, 5));
                dc.Pop();
                dc.Pop();
            }
            else
            {
                // Iconic glowing circular camera lens eye with smooth cursor tracking & real eyelid blink!
                bool isScan = (_s.State == PetState.Scanning);
                Brush lensBrush = isScan ? CyanEyeGrad : RedEyeGrad;
                Color glowCol = isScan ? Color.FromRgb(64, 235, 255) : Color.FromRgb(255, 70, 50);

                double eyeRadius = (_s.State == PetState.Curious || _s.State == PetState.Alert) ? 10.2 : 9.0;
                double openFactor = Math.Max(0.08, 1.0 - _s.Blink);

                // Outer lens glow
                double glowAlpha = (_s.State == PetState.Alert) ? (120 + 90 * Math.Sin(_s.Time * 22.0)) : 95;
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)glowAlpha, glowCol.R, glowCol.G, glowCol.B)), null, eyeCenter, eyeRadius + 4.5, (eyeRadius + 4.5) * openFactor);

                // Lens bezel ring
                dc.DrawEllipse(MidMetal, ThinOutline, eyeCenter, eyeRadius + 1.8, eyeRadius + 1.8);

                // Glowing optical pupil (squashes vertically when blinking!)
                dc.DrawEllipse(lensBrush, ThinOutline, eyeCenter, eyeRadius, eyeRadius * openFactor);

                // Crisp glossy catchlight dot
                if (openFactor > 0.35)
                {
                    dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)), null,
                        new Point(eyeCenter.X - 3.0, eyeCenter.Y - 3.0 * openFactor), 2.3, 2.3 * openFactor);
                }
            }

            // Tiny status LED on lower-right of visor bezel
            Color dotCol = (_s.Energy < 25) ? Color.FromRgb(255, 65, 55) : Color.FromRgb(80, 240, 130);
            dc.DrawEllipse(new SolidColorBrush(dotCol), null, new Point(14.5, 11.5), 1.8, 1.8);
        }

        private void DrawHappyArc(DrawingContext dc, Pen pen, double cx, double cy)
        {
            PathFigure fig = new PathFigure(new Point(cx - 5, cy + 2), new PathSegment[]
            {
                new QuadraticBezierSegment(new Point(cx, cy - 6), new Point(cx + 5, cy + 2), true)
            }, false);
            dc.DrawGeometry(null, pen, new PathGeometry(new PathFigure[] { fig }));
        }

        private void DrawScanBeam(DrawingContext dc)
        {
            double sweep = Math.Sin(_s.StateElapsed * 3.4) * 26.0;
            Point origin = new Point(0, 2);
            Point leftEnd = new Point(-32 + sweep, 88);
            Point rightEnd = new Point(32 + sweep, 88);

            LinearGradientBrush beamGrad = new LinearGradientBrush(
                Color.FromArgb(155, 64, 240, 255),
                Color.FromArgb(15, 64, 240, 255),
                new Point(0.5, 0.0), new Point(0.5, 1.0));

            PathFigure fig = new PathFigure(origin, new PathSegment[]
            {
                new LineSegment(leftEnd, true),
                new LineSegment(rightEnd, true)
            }, true);
            dc.DrawGeometry(beamGrad, null, new PathGeometry(new PathFigure[] { fig }));

            // Animated horizontal holographic scanline sweeping down the cone!
            double t = (_s.Time * 1.8) % 1.0;
            double sy = origin.Y + (86.0 * t);
            double lx = origin.X + (leftEnd.X - origin.X) * t;
            double rx = origin.X + (rightEnd.X - origin.X) * t;
            dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(210, 180, 255, 255)), 2.0), new Point(lx, sy), new Point(rx, sy));
        }

        private void DrawEmoteOverlay(DrawingContext dc)
        {
            if (_s.State == PetState.Confused)
            {
                // Crisp vector ? speech bubble floating top-right
                double floatY = Math.Sin(_s.Time * 5.0) * 3.0;
                Rect bubble = new Rect(26, -58 + floatY, 24, 24);
                dc.DrawRoundedRectangle(Brushes.White, ThickOutline, bubble, 6, 6);
                double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
                FormattedText ft = new FormattedText("?", System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.ExtraBold, FontStretches.Normal),
                    16, OutlineBrush, dpi);
                dc.DrawText(ft, new Point(33.5, -56 + floatY));
            }
            else if (_s.State == PetState.Alert)
            {
                double floatY = Math.Sin(_s.Time * 18.0) * 2.5;
                Rect bubble = new Rect(26, -58 + floatY, 22, 24);
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(255, 70, 55)), ThickOutline, bubble, 6, 6);
                double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
                FormattedText ft = new FormattedText("!", System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.ExtraBold, FontStretches.Normal),
                    16, Brushes.White, dpi);
                dc.DrawText(ft, new Point(34.5, -56 + floatY));
            }
        }
    }
}
