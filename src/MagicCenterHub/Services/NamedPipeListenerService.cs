using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace MagicCenterHub.Services;

public class HookMessage
{
    public int LedMode { get; set; } = -1;
}

/// <summary>
/// 每条连接接收一行 JSON，慢客户端不阻塞下一条 Hook
/// </summary>
public class NamedPipeListenerService : IDisposable
{
    private readonly string _pipeName;
    private CancellationTokenSource? _cts;
    private Task _workers = Task.CompletedTask;

    public event Action<HookMessage>? HookMessageReceived;

    public NamedPipeListenerService() : this("ClaudeCodeMagicCenterHub")
    {
    }

    internal NamedPipeListenerService(string pipeName)
    {
        _pipeName = pipeName;
    }

    public void Start()
    {
        if (_cts != null)
            return;

        _cts = new CancellationTokenSource();
        CancellationToken token = _cts.Token;
        _workers = Task.Run(() => Task.WhenAll(ListenAsync(token), ListenAsync(token)));
    }

    public void Stop()
    {
        if (_cts == null)
            return;

        using CancellationTokenSource cts = _cts;
        _cts = null;
        cts.Cancel();
        try
        {
            // 后台监听不等待 UI，返回前关闭旧实例，防止快速重启时接到旧连接。
            _workers.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            AppLog.Warn($"停止管道监听失败：{error.Message}");
        }
    }

    private async Task ListenAsync(CancellationToken token)
    {
        PipeSecurity security = new();
        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.WorldSid, null),
            PipeAccessRights.ReadWrite, AccessControlType.Allow));

        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        security.AddAccessRule(new PipeAccessRule(identity.User!,
            PipeAccessRights.CreateNewInstance, AccessControlType.Allow));

        while (!token.IsCancellationRequested)
        {
            try
            {
                await using NamedPipeServerStream pipe = NamedPipeServerStreamAcl.Create(
                    _pipeName, PipeDirection.In, NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, security);
                await pipe.WaitForConnectionAsync(token);
                using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(500);
                string? line = await ReadMessageAsync(pipe, timeout.Token);
                if (!token.IsCancellationRequested && ParseMessage(line) is HookMessage message)
                    HookMessageReceived?.Invoke(message);
            }
            catch (OperationCanceledException)
            {
                // 读取超时只关闭当前连接，停止监听时由循环退出。
            }
            catch (Exception error)
            {
                AppLog.Warn($"管道监听失败：{error.Message}");
                await Task.Delay(250, token);
            }
        }
    }

    private static async Task<string?> ReadMessageAsync(Stream pipe, CancellationToken token)
    {
        using StreamReader reader = new(pipe, Encoding.UTF8, leaveOpen: true);
        char[] buffer = new char[1024];
        int length = 0;
        while (length < buffer.Length)
        {
            int read = await reader.ReadAsync(buffer.AsMemory(length), token);
            if (read == 0)
                return new string(buffer, 0, length);

            int end = Array.IndexOf(buffer, '\n', length, read);
            if (end >= 0)
                return new string(buffer, 0, end);

            length += read;
        }

        return null;
    }

    internal static HookMessage? ParseMessage(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("ledMode", out JsonElement element) ||
                element.ValueKind != JsonValueKind.Number ||
                !element.TryGetInt32(out int mode) || mode is < 0 or > 19)
                return null;

            return new HookMessage { LedMode = mode };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Dispose()
    {
        Stop();
        GC.SuppressFinalize(this);
    }
}