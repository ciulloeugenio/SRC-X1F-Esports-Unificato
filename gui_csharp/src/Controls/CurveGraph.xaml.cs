using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PedalCalibrator3Axis.Controls
{
    public partial class CurveGraph : UserControl
    {
        public byte Mode { get; private set; } = 0; // 0=Linear, 1=Gamma, 2=S-Curve, 3=Inv S-Curve, 4=Custom LUT
        public float Gamma { get; private set; } = 1.0f;
        public ushort[] Lut { get; private set; } = new ushort[11];

        private double _currentInput = 0; // 0.0 to 1.0
        private double _currentOutput;
        private int _draggingIdx = -1;

        public event Action<ushort[]>? LutChanged;

        public CurveGraph()
        {
            InitializeComponent();
            for (int i = 0; i <= 10; i++)
            {
                Lut[i] = (ushort)((i * 32767) / 10);
            }
        }

        public void SetParams(byte mode, float gamma, ushort[]? lut)
        {
            Mode = mode;
            Gamma = gamma <= 0.01f ? 1.0f : gamma;
            if (lut != null && lut.Length == 11)
            {
                Array.Copy(lut, Lut, 11);
            }
            InvalidateVisual();
        }

        public void UpdateTelemetry(double input, ushort output)
        {
            _currentInput = Math.Clamp(input, 0, 1);
            _currentOutput = Math.Clamp(output / 32767.0, 0, 1);
            InvalidateVisual();
        }

        public double CalculateY(double x)
        {
            if (Mode == 0 || Mode == 4) return ExactY(x);
            int segment = Math.Min((int)(x * 10), 9);
            double y0 = Math.Floor(ExactY(segment / 10.0) * 32767) / 32767;
            double y1 = Math.Floor(ExactY((segment + 1) / 10.0) * 32767) / 32767;
            return y0 + (y1 - y0) * (x * 10 - segment);
        }

        private double ExactY(double x)
        {
            double g = Gamma <= 0.01 ? 1.0 : Gamma;

            if (Mode == 0) // Linear
            {
                return x;
            }
            if (Mode == 1) // Gamma
            {
                return Math.Pow(x, g);
            }
            if (Mode == 2) // S-Curve
            {
                if (x < 0.5) return 0.5 * Math.Pow(2.0 * x, g);
                return 1.0 - 0.5 * Math.Pow(2.0 * (1.0 - x), g);
            }
            if (Mode == 3) // Inv S-Curve
            {
                double invG = 1.0 / g;
                if (x < 0.5) return 0.5 * Math.Pow(2.0 * x, invG);
                return 1.0 - 0.5 * Math.Pow(2.0 * (1.0 - x), invG);
            }
            if (Mode == 4) // Custom LUT (11-pt, 15-bit)
            {
                int idx = (int)(x * 10.0);
                if (idx >= 10) return Lut[10] / 32767.0;
                double y0 = Lut[idx] / 32767.0;
                double y1 = Lut[idx + 1] / 32767.0;
                double frac = (x * 10.0) - idx;
                return y0 + (y1 - y0) * frac;
            }
            return x;
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 0 || h <= 0) return;

            // Sfondo grafico con bordo scuro elegante
            var bgBrush = new SolidColorBrush(Color.FromRgb(15, 17, 24));
            var borderPen = new Pen(new SolidColorBrush(Color.FromRgb(46, 53, 71)), 1.5);
            dc.DrawRoundedRectangle(bgBrush, borderPen, new Rect(0, 0, w, h), 6, 6);

            // Linee griglia
            var gridPen = new Pen(new SolidColorBrush(Color.FromRgb(28, 33, 48)), 1);
            for (int i = 1; i <= 4; i++)
            {
                dc.DrawLine(gridPen, new Point(0, h * i / 5.0), new Point(w, h * i / 5.0));
                dc.DrawLine(gridPen, new Point(w * i / 5.0, 0), new Point(w * i / 5.0, h));
            }

            // Linea diagonale 1:1 di riferimento
            var diagPen = new Pen(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), 1)
            {
                DashStyle = DashStyles.Dash
            };
            dc.DrawLine(diagPen, new Point(0, h), new Point(w, 0));

            // Disegna curva di risposta
            var curveGeometry = new StreamGeometry();
            using (var ctx = curveGeometry.Open())
            {
                ctx.BeginFigure(new Point(0, h - Math.Clamp(CalculateY(0), 0, 1) * h), isFilled: false, isClosed: false);
                int steps = 100;
                for (int i = 1; i <= steps; i++)
                {
                    double xNorm = (double)i / steps;
                    double yNorm = Math.Clamp(CalculateY(xNorm), 0.0, 1.0);
                    ctx.LineTo(new Point(xNorm * w, h - (yNorm * h)), isStroked: true, isSmoothJoin: true);
                }
            }
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromRgb(255, 60, 0)), 2.5), curveGeometry);

            // In modalità Custom LUT (Mode 4), disegna maniglie circolari trascinabili
            if (Mode == 4)
            {
                var ptBrush = new SolidColorBrush(Color.FromRgb(0, 229, 255));
                var ptPen = new Pen(new SolidColorBrush(Colors.White), 1.5);
                for (int i = 0; i <= 10; i++)
                {
                    double px = (i / 10.0) * w;
                    double py = h - ((Lut[i] / 32767.0) * h);
                    dc.DrawEllipse(ptBrush, ptPen, new Point(px, py), 4.5, 4.5);
                }
            }

            // Punto telemetria live in tempo reale (verde brillante con aura)
            if (_currentInput > 0.001)
            {
                double inX = _currentInput * w;
                double outY = _currentOutput;
                double inY = h - (outY * h);

                // Aura sfumata
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(60, 0, 255, 120)), null, new Point(inX, inY), 9.0, 9.0);

                // Punto centrale
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0, 255, 120)),
                    new Pen(new SolidColorBrush(Colors.White), 1.5),
                    new Point(inX, inY), 5.0, 5.0);
            }
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (Mode != 4) return;
            Point p = e.GetPosition(this);
            double w = ActualWidth;
            double h = ActualHeight;

            for (int i = 0; i <= 10; i++)
            {
                double px = (i / 10.0) * w;
                double py = h - ((Lut[i] / 32767.0) * h);
                if (Math.Abs(p.X - px) < 14 && Math.Abs(p.Y - py) < 14)
                {
                    _draggingIdx = i;
                    CaptureMouse();
                    e.Handled = true;
                    break;
                }
            }
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_draggingIdx < 0) return;
            Point p = e.GetPosition(this);
            double h = ActualHeight;
            double normY = Math.Clamp((h - p.Y) / h, 0.0, 1.0);
            Lut[_draggingIdx] = (ushort)(normY * 32767);

            InvalidateVisual();
            LutChanged?.Invoke(Lut);
            e.Handled = true;
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_draggingIdx >= 0)
            {
                _draggingIdx = -1;
                ReleaseMouseCapture();
                e.Handled = true;
            }
        }
    }
}
