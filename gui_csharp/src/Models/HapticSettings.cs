using System;

namespace PedalCalibrator3Axis.Models;

public sealed class HapticSettings
{
    public bool AbsEnabled { get; set; }
    public bool LockEnabled { get; set; }
    public double AbsIntensity { get; set; } = 65;
    public double LockIntensity { get; set; } = 75;
    public double LockThreshold { get; set; } = 20;
    public string Source { get; set; } = "Auto";
    public string Game { get; set; } = "Automatico";
    public void Validate()
    {
        foreach (double value in new[] { AbsIntensity, LockIntensity, LockThreshold })
            if (!double.IsFinite(value) || value < 0 || value > 100) throw new ArgumentException(L.T("Regolazioni vibrazione non valide."));
        if (Array.IndexOf(GameCatalog.Names, Game) < 0) throw new ArgumentException(L.T("Gioco non riconosciuto."));
        if (LockThreshold < 1 || LockThreshold > 95 || Source is not ("Auto" or "iRacing" or "SimHub"))
            throw new ArgumentException(L.T("Sorgente o soglia vibrazione non valida."));
    }
    public HapticSettings Clone() => (HapticSettings)MemberwiseClone();
}
