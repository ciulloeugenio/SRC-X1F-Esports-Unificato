namespace PedalCalibrator3Axis.Models;

public enum WindowCloseBehavior { Exit, HideToTray, KeepOpen }

public static class WindowLifecycle
{
    public static WindowCloseBehavior OnClose(bool firmwareBusy, bool closeToTray, bool trayAvailable, bool exitRequested, bool sessionEnding)
    {
        if (sessionEnding) return WindowCloseBehavior.Exit;
        if (firmwareBusy) return WindowCloseBehavior.KeepOpen;
        return closeToTray && trayAvailable && !exitRequested ? WindowCloseBehavior.HideToTray : WindowCloseBehavior.Exit;
    }
}
