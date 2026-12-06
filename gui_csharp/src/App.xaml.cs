using System;
using System.IO;
using System.Windows;
using System.IO.Pipes;
using System.Security.Principal;

namespace PedalCalibrator3Axis
{
    public partial class App : Application
    {
        private System.Threading.Mutex? _instance;
        private readonly System.Threading.CancellationTokenSource _instanceCancel = new();
        private bool _ownsInstance;
        private readonly bool _createMainWindow;
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            if (!_createMainWindow) return;
            if (!e.Args.Contains("--offline"))
            {
                string identity = WindowsIdentity.GetCurrent().User!.Value.Replace('-', '_');
                string name = "SRC_X1F_Unified_" + identity + "_" + System.Diagnostics.Process.GetCurrentProcess().SessionId;
                _instance = new System.Threading.Mutex(true, @"Local\" + name, out _ownsInstance);
                if (!_ownsInstance)
                {
                    if (!e.Args.Contains("--autostart"))
                        try
                        {
                            using var client = new NamedPipeClientStream(".", name, PipeDirection.Out, PipeOptions.CurrentUserOnly);
                            client.Connect(1500); client.WriteByte(1);
                        }
                        catch (IOException) { }
                        catch (TimeoutException) { }
                    Shutdown(); return;
                }
                _ = ListenForOpen(name);
            }
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
        private async System.Threading.Tasks.Task ListenForOpen(string name)
        {
            while (!_instanceCancel.IsCancellationRequested)
            {
                try
                {
                    using var server = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await server.WaitForConnectionAsync(_instanceCancel.Token);
                    byte[] message = new byte[1];
                    if (await server.ReadAsync(message, _instanceCancel.Token) == 1 && message[0] == 1)
                        await Dispatcher.InvokeAsync(() => (MainWindow as MainWindow)?.OpenWindow());
                }
                catch (OperationCanceledException) { break; }
                catch (IOException) { await System.Threading.Tasks.Task.Delay(250); }
            }
        }
        protected override void OnExit(ExitEventArgs e)
        {
            _instanceCancel.Cancel();
            if (_ownsInstance) _instance?.ReleaseMutex();
            _instance?.Dispose();
            base.OnExit(e);
        }
        private static readonly string LogPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRC-X1F-Unified", "crash.log");
        private static void WriteLog(string text)
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!); File.AppendAllText(LogPath, text); } catch { }
        }
        public App() : this(true) { }
        public App(bool createMainWindow)
        {
            _createMainWindow = createMainWindow;
            DispatcherUnhandledException += (s, e) =>
            {
                string log = $"[{DateTime.Now}] Errore non gestito: {e.Exception.Message}\n{e.Exception.StackTrace}\n";
                WriteLog(log);
                MessageBox.Show(L.F($"Si è verificato un errore inatteso:\n\n{e.Exception.Message}\n\nDettagli nel registro locale PedalCalibrator"), 
                                L.T("Errore GUI PedalCalibrator"), MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    string log = $"[{DateTime.Now}] Errore critico: {ex.Message}\n{ex.StackTrace}\n";
                    WriteLog(log);
                    MessageBox.Show(L.F($"Errore critico:\n\n{ex.Message}\n\nDettagli nel registro locale PedalCalibrator"), 
                                    L.T("Errore Critico"), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
        }
    }
}
