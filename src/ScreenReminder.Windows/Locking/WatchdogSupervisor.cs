using System.Diagnostics;
using System.IO.Pipes;
using ScreenReminder.Core;
using ScreenReminder.Windows.Persistence;

namespace ScreenReminder.Windows.Locking;

public sealed class WatchdogSupervisor : IDisposable
{
    private readonly object _sync = new();
    private NamedPipeClientStream? _client;
    private StreamWriter? _writer;
    private CancellationTokenSource? _heartbeatCancellation;
    private string? _sessionId;
    private string? _pipeName;

    public void Start(string sessionId)
    {
        lock (_sync)
        {
            if (_client?.IsConnected == true && _sessionId == sessionId) return;
            StopLocked();
            _sessionId = sessionId;
            _pipeName = $"ScreenReminder.Rest.{sessionId}";
            try
            {
                if (!WatchdogExists(sessionId))
                    LaunchWatchdog(sessionId, _pipeName);

                var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                try
                {
                    client.Connect(2000);
                    var writer = new StreamWriter(client) { AutoFlush = true };
                    var cancellation = new CancellationTokenSource();
                    _client = client;
                    _writer = writer;
                    _heartbeatCancellation = cancellation;
                    _ = HeartbeatAsync(cancellation);
                }
                catch
                {
                    client.Dispose();
                    throw;
                }
            }
            catch
            {
                DisconnectLocked();
                throw;
            }
        }
    }

    public void Stop()
    {
        lock (_sync)
            StopLocked();
    }

    private void StopLocked()
    {
        if (_writer is not null && _sessionId is not null)
        {
            try { _writer.WriteLine($"STOP|{_sessionId}"); } catch { }
        }
        DisconnectLocked();
    }

    private void DisconnectLocked()
    {
        try { _heartbeatCancellation?.Cancel(); } catch { }
        try { _writer?.Dispose(); } catch { }
        try { _client?.Dispose(); } catch { }
        try { _heartbeatCancellation?.Dispose(); } catch { }
        _writer = null;
        _client = null;
        _heartbeatCancellation = null;
        _sessionId = null;
        _pipeName = null;
    }

    private async Task HeartbeatAsync(CancellationTokenSource cancellation)
    {
        var cancellationToken = cancellation.Token;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                lock (_sync)
                {
                    if (cancellationToken.IsCancellationRequested || _writer is null || _sessionId is null) return;
                    _writer.WriteLine($"PING|{_sessionId}");
                }
                await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
            }
        }
        catch
        {
            lock (_sync)
            {
                if (ReferenceEquals(_heartbeatCancellation, cancellation))
                    DisconnectLocked();
            }
        }
    }

    public void Dispose() => Stop();

    private static bool WatchdogExists(string sessionId)
    {
        try { using var mutex = Mutex.OpenExisting($"Local\\ScreenReminder.Watchdog.{sessionId}"); return true; }
        catch (WaitHandleCannotBeOpenedException) { return false; }
    }

    private static void LaunchWatchdog(string sessionId, string pipeName)
    {
        string executable = Environment.ProcessPath ?? throw new InvalidOperationException("The program path could not be determined.");
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = executable,
            Arguments = $"--watchdog --pid {Environment.ProcessId} --session {sessionId} --pipe \"{pipeName}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory
        });
    }

    public static async Task<int> RunWatchdogAsync(string[] args)
    {
        int pid = ReadIntArgument(args, "--pid");
        string session = ReadArgument(args, "--session") ?? string.Empty;
        string pipe = ReadArgument(args, "--pipe") ?? string.Empty;
        if (pid <= 0 || string.IsNullOrWhiteSpace(session) || string.IsNullOrWhiteSpace(pipe)) return 2;

        using var mutex = new Mutex(false, $"Local\\ScreenReminder.Watchdog.{session}", out bool created);
        if (!created) return 0;
        Process? main = TryGetProcess(pid);
        int recoveryAttempts = 0;

        try
        {
            while (true)
            {
                var restStatus = ReadRestStatus(session);
                if (restStatus == RestStatus.Inactive) return 0;
                if (HasExited(main))
                {
                    main?.Dispose();
                    main = null;
                }

                using var server = new NamedPipeServerStream(pipe, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                if (main is null)
                {
                    if (restStatus != RestStatus.Active)
                    {
                        await Task.Delay(1000).ConfigureAwait(false);
                        continue;
                    }

                    main = await RecoverMainAsync(session, ++recoveryAttempts).ConfigureAwait(false);
                    if (main is null) continue;
                }

                try
                {
                    using var timeout = new CancellationTokenSource(1500);
                    await server.WaitForConnectionAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { continue; }

                using var reader = new StreamReader(server);
                while (server.IsConnected)
                {
                    restStatus = ReadRestStatus(session);
                    if (restStatus == RestStatus.Inactive) return 0;
                    if (HasExited(main)) break;

                    string? line;
                    try
                    {
                        using var timeout = new CancellationTokenSource(1000);
                        line = await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) { continue; }
                    catch (IOException) { break; }

                    if (line is null) break;
                    if (line == $"STOP|{session}") return 0;
                    if (line == $"PING|{session}") recoveryAttempts = 0;
                }
            }
        }
        catch
        {
            return 1;
        }
        finally
        {
            main?.Dispose();
        }
    }

    private static async Task<Process?> RecoverMainAsync(string session, int attempt)
    {
        int delay = (int)Math.Min(30000, Math.Pow(2, Math.Min(attempt, 5)) * 1000);
        await Task.Delay(delay).ConfigureAwait(false);
        if (ReadRestStatus(session) != RestStatus.Active) return null;
        string? executable = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executable)) return null;

        try
        {
            return Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                Arguments = "--recover-rest --minimized",
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory
            });
        }
        catch
        {
            return null;
        }
    }

    private static Process? TryGetProcess(int pid)
    {
        try { return Process.GetProcessById(pid); }
        catch (ArgumentException) { return null; }
    }

    private static bool HasExited(Process? process)
    {
        if (process is null) return true;
        try { return process.HasExited; }
        catch { return true; }
    }

    private static RestStatus ReadRestStatus(string session)
    {
        try
        {
            var state = JsonStorage.LoadOrThrow<PersistentState>(JsonStorage.StatePath);
            if (!Enum.IsDefined(state.Phase) || !Enum.IsDefined(state.ActiveRestLockMode))
                return RestStatus.Unknown;
            if (state.Phase != ReminderPhase.Resting)
                return RestStatus.Inactive;
            if (!Guid.TryParse(session, out Guid sessionId) || state.RestSessionId != sessionId)
                return RestStatus.Inactive;
            return state.RestEndsAtUtc is null ? RestStatus.Unknown : RestStatus.Active;
        }
        catch
        {
            return RestStatus.Unknown;
        }
    }

    private static string? ReadArgument(string[] args, string name)
    {
        int index = Array.FindIndex(args, value => value.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static int ReadIntArgument(string[] args, string name) =>
        int.TryParse(ReadArgument(args, name), out int value) ? value : 0;

    private enum RestStatus
    {
        Unknown,
        Active,
        Inactive
    }
}
