using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PedalCalibrator3Axis.Models;

namespace PedalCalibrator3Axis.Controls
{
    public partial class PedalCardControl : UserControl
    {
        public byte PedalIndex { get; private set; }
        public PedalCalibration Calibration { get; private set; } = new PedalCalibration();

        public event Action<byte, PedalCalibration>? CalibrationChanged;
        public event Action<string>? CalibrationError;

        private int _latestRaw = 0;
        private bool _isAutoCalibrating = false;
        private int _autoStartRaw;
        private int _autoCalibMin = int.MaxValue;
        private int _autoCalibMax = int.MinValue;
        private bool _suppressEvents = true;

        public PedalCardControl()
        {
            _suppressEvents = true;
            InitializeComponent();

            SldDzMin.ValueChanged += OnDeadzoneChanged;
            SldDzMax.ValueChanged += OnDeadzoneChanged;
            CmbMode.SelectionChanged += OnModeChanged;
            SldEma.ValueChanged += OnParamsChanged;
            Graph.LutChanged += OnGraphLutChanged;

            _suppressEvents = false;
        }

        public void Init(string title, string axis, byte pedalIndex, Color themeColor)
        {
            PedalIndex = pedalIndex;
            SetCalibration(PedalCalibration.Defaults(pedalIndex));
            TxtTitle.Text = title;
            TxtAxis.Text = axis;

            var brush = new SolidColorBrush(themeColor);
            TxtAxis.Foreground = brush;
            BadgeAxis.BorderBrush = brush;
            BarOutput.Foreground = brush;


        }

        public void SetCalibration(PedalCalibration calib)
        {
            _suppressEvents = true;
            try
            {
                Calibration = calib.Clone();

                TxtMin.Text = Calibration.RawMin.ToString();
                TxtMax.Text = Calibration.RawMax.ToString();

                double dzMinPct = (Calibration.DeadzoneMin / 32767.0) * 100.0;
                double dzMaxPct = (Calibration.DeadzoneMax / 32767.0) * 100.0;

                SldDzMin.Value = Math.Clamp(dzMinPct, 0.0, 20.0);
                SldDzMax.Value = Math.Clamp(dzMaxPct, 0.0, 20.0);
                TxtDzMinVal.Text = $"{SldDzMin.Value:F1}%";
                TxtDzMaxVal.Text = $"{SldDzMax.Value:F1}%";

                CmbMode.SelectedIndex = Math.Clamp((int)Calibration.Mode, 0, 4);
                TxtGamma.Text = Calibration.Gamma.ToString("0.00", CultureInfo.InvariantCulture);

                ChkInvert.IsChecked = Calibration.Invert;
                ChkEma.IsChecked = Calibration.EmaEnabled;
                SldEma.Value = Math.Clamp(Calibration.EmaAlpha * 100.0, 1.0, 100.0);

                Graph.SetParams(Calibration.Mode, Calibration.Gamma, Calibration.Lut);
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        public void UpdateTelemetry(int raw, ushort processed)
        {
            _latestRaw = raw;

            TxtRaw.Text = $"RAW: {raw:N0}";
            double pct = Math.Clamp(processed / 327.67, 0.0, 100.0);
            TxtOutPct.Text = $"{pct:F1}%";
            BarOutput.Value = processed;
            TxtMeterPct.Text = $"{(int)pct}%";

            double range = (double)Calibration.RawMax - Calibration.RawMin;
            double x = range == 0 ? 0 : Math.Clamp((raw - (double)Calibration.RawMin) / range, 0, 1);
            x = Math.Clamp((x * 32767 - Calibration.DeadzoneMin) / (32767 - Calibration.DeadzoneMin - Calibration.DeadzoneMax), 0, 1);
            if (Calibration.Invert) x = 1 - x;
            Graph.UpdateTelemetry(x, processed);

            if (_isAutoCalibrating)
            {
                if (raw < _autoCalibMin) _autoCalibMin = raw;
                if (raw > _autoCalibMax) _autoCalibMax = raw;
            }
        }

        public void ShowSensorFault() => TxtRaw.Text = L.T("Sensore freno: campioni assenti (uscita a zero)");

        private void OnSetMinCurrent(object sender, RoutedEventArgs e)
        {
            var candidate=Calibration.Clone();candidate.RawMin=_latestRaw;
            ApplyLimits(candidate);
        }

        private void OnSetMaxCurrent(object sender, RoutedEventArgs e)
        {
            var candidate=Calibration.Clone();candidate.RawMax=_latestRaw;
            ApplyLimits(candidate);
        }

        private void OnMinMaxEdited(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;

            if(!int.TryParse(TxtMin.Text,out int minVal)||!int.TryParse(TxtMax.Text,out int maxVal)) {
                SetCalibration(Calibration);CalibrationError?.Invoke("MIN/MAX devono essere numeri interi. Ripristinati gli ultimi valori validi.");return;
            }
            var candidate=Calibration.Clone();candidate.RawMin=minVal;candidate.RawMax=maxVal;
            ApplyLimits(candidate);
        }
        private void ApplyLimits(PedalCalibration candidate)
        {
            try {candidate.Validate(PedalIndex);}
            catch(ArgumentException ex) {SetCalibration(Calibration);CalibrationError?.Invoke(ex.Message+" Ripristinati gli ultimi valori validi.");return;}
            SetCalibration(candidate);NotifyChanged();
        }

        private void OnDeadzoneChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_suppressEvents || TxtDzMinVal == null || TxtDzMaxVal == null || SldDzMin == null || SldDzMax == null) return;

            TxtDzMinVal.Text = $"{SldDzMin.Value:F1}%";
            TxtDzMaxVal.Text = $"{SldDzMax.Value:F1}%";

            Calibration.DeadzoneMin = (ushort)((SldDzMin.Value / 100.0) * 32767.0);
            Calibration.DeadzoneMax = (ushort)((SldDzMax.Value / 100.0) * 32767.0);

            NotifyChanged();
        }

        private void OnModeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressEvents || CmbMode == null || Graph == null) return;

            Calibration.Mode = (byte)CmbMode.SelectedIndex;
            Graph.SetParams(Calibration.Mode, Calibration.Gamma, Calibration.Lut);
            NotifyChanged();
        }

        private void OnGammaEdited(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents || TxtGamma == null || Graph == null) return;

            if (float.TryParse(TxtGamma.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out float g) && float.IsFinite(g))
            {
                if (g < 0.1f) g = 0.1f;
                if (g > 5.0f) g = 5.0f;
                Calibration.Gamma = g;
                TxtGamma.Text = g.ToString("0.00", CultureInfo.InvariantCulture);
                Graph.SetParams(Calibration.Mode, Calibration.Gamma, Calibration.Lut);
                NotifyChanged();
            }
        }

        private void OnParamsChanged(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents || ChkInvert == null || ChkEma == null || SldEma == null) return;

            Calibration.Invert = ChkInvert.IsChecked == true;
            Calibration.EmaEnabled = ChkEma.IsChecked == true;
            Calibration.EmaAlpha = (float)(SldEma.Value / 100.0);

            NotifyChanged();
        }

        private void OnGraphLutChanged(ushort[] lut)
        {
            if (_suppressEvents) return;
            Array.Copy(lut, Calibration.Lut, 11);
            NotifyChanged();
        }

        private void OnAutoCalibClicked(object sender, RoutedEventArgs e)
        {
            if (!_isAutoCalibrating)
            {
                // Avvia registrazione
                _isAutoCalibrating = true;
                _autoCalibMin = _latestRaw;
                _autoStartRaw = _latestRaw;
                _autoCalibMax = _latestRaw;

                BtnAutoCalib.Content = L.T("🔴 PREMI A FONDO E CLICCA QUI PER CONCLUDERE");
                BtnAutoCalib.Background = new SolidColorBrush(Color.FromRgb(200, 30, 0));
            }
            else
            {
                // Termina registrazione
                _isAutoCalibrating = false;
                BtnAutoCalib.Content = L.T("⚡ AUTO-CALIBRATE 1-CLICK");
                BtnAutoCalib.Background = new SolidColorBrush(Color.FromRgb(139, 29, 0));

                if (_autoCalibMax > _autoCalibMin + 50)
                {
                    bool decreasing = Math.Abs((long)_autoStartRaw - _autoCalibMax) < Math.Abs((long)_autoStartRaw - _autoCalibMin);
                    var candidate=Calibration.Clone();
                    candidate.RawMin = decreasing ? _autoCalibMax : _autoCalibMin;
                    candidate.RawMax = decreasing ? _autoCalibMin : _autoCalibMax;
                    // Ordered rest/full endpoints already encode sensor polarity.
                    candidate.Invert=false;

                    // Imposta deadzone prudenziale al 2.5%
                    _suppressEvents = true;
                    SldDzMin.Value = 2.5;
                    SldDzMax.Value = 2.5;
                    TxtDzMinVal.Text = "2.5%";
                    TxtDzMaxVal.Text = "2.5%";
                    candidate.DeadzoneMin = (ushort)(0.025 * 32767.0);
                    candidate.DeadzoneMax = (ushort)(0.025 * 32767.0);

                    _suppressEvents = false;
                    ApplyLimits(candidate);
                }
                else CalibrationError?.Invoke("Escursione insufficiente: taratura precedente conservata. Ripeti muovendo il pedale dal riposo al fondo corsa.");
            }
        }

        private void NotifyChanged()
        {
            CalibrationChanged?.Invoke(PedalIndex, Calibration);
        }
    }
}
