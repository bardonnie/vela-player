using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Vela.Core;

namespace Vela.Platform;

/// <summary>单实例：后启动的进程把参数通过命名管道交给已运行的窗口。管道仅限当前用户访问。</summary>
public static class SingleInstance
{
    static string Name => "vela-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Environment.UserName + "|" + AppPaths.Root)))[..16];

    public static bool TrySend(string[] args)
    {
        try
        {
            using var c = new NamedPipeClientStream(".", Name, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            c.Connect(300);
            c.Write(JsonSerializer.SerializeToUtf8Bytes(args));
            return true;
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException) { return false; }
    }

    public static void Listen(Action<string[]> onArgs)
    {
        new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using var s = new NamedPipeServerStream(Name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly);
                    s.WaitForConnection();
                    using var ms = new MemoryStream();
                    s.CopyTo(ms);
                    if (JsonSerializer.Deserialize<string[]>(ms.ToArray()) is { } a) onArgs(a);
                }
                catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Thread.Sleep(500); }
            }
        }) { IsBackground = true, Name = "single-instance" }.Start();
    }
}
