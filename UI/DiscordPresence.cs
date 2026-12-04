using System.IO.Pipes;
using System.Net.Sockets;
using System.Text.Json;

namespace ByteGPU.UI;

/// <summary>
/// Discord Rich Presence over Discord's local IPC socket: friends see "Playing ByteGPU" plus what the
/// player is doing. Does nothing when Discord isn't running or no application id is set.
/// </summary>
static class DiscordPresence
{
    /// <summary>Application id from discord.com/developers/applications; its name is what follows "Playing".</summary>
    const string ClientId = "1578440923379933367";

    static readonly long Started = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    static readonly object Gate = new();
    static Stream? ipc;
    static string latest = "";

    public static void Set(string details)
    {
        if (ClientId.Length == 0) return;
        latest = details;
        // Every send reads `latest` under the lock, so out-of-order tasks still leave the newest status.
        _ = Task.Run(() =>
        {
            lock (Gate)
            {
                try
                {
                    ipc ??= Connect();
                    if (ipc is null) return;
                    Frame(ipc, 1, new
                    {
                        cmd = "SET_ACTIVITY",
                        nonce = Guid.NewGuid().ToString(),
                        args = new { pid = Environment.ProcessId, activity = new { details = latest, timestamps = new { start = Started } } },
                    });
                }
                catch
                {
                    // Discord quit or refused us: drop the connection and try again on the next change.
                    ipc?.Dispose();
                    ipc = null;
                }
            }
        });
    }

    static Stream? Connect()
    {
        for (int i = 0; i < 10; i++)
        {
            var s = OperatingSystem.IsWindows() ? Pipe(i) : Socket(i);
            if (s is null) continue;
            Frame(s, 0, new { v = 1, client_id = ClientId });
            return s;
        }
        return null;
    }

    static Stream? Pipe(int i)
    {
        var p = new NamedPipeClientStream(".", $"discord-ipc-{i}", PipeDirection.InOut);
        try { p.Connect(200); return p; }
        catch { p.Dispose(); return null; }
    }

    static Stream? Socket(int i)
    {
        string?[] dirs = [Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR"), Path.GetTempPath(), "/tmp"];
        string[] subs = ["", "app/com.discordapp.Discord", "snap.discord"]; // native, Flatpak, Snap
        foreach (var dir in dirs)
            foreach (var sub in subs)
            {
                if (dir is null) continue;
                var path = Path.Combine(dir, sub, $"discord-ipc-{i}");
                if (!File.Exists(path)) continue;
                var s = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified) { ReceiveTimeout = 2000 };
                try { s.Connect(new UnixDomainSocketEndPoint(path)); return new NetworkStream(s, ownsSocket: true); }
                catch { s.Dispose(); }
            }
        return null;
    }

    /// <summary>Sends one frame (opcode, length, JSON; little-endian) and reads Discord's reply so its buffer never fills.</summary>
    static void Frame(Stream s, int op, object payload)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(payload);
        var buf = new byte[8 + json.Length];
        BitConverter.TryWriteBytes(buf.AsSpan(0), op);
        BitConverter.TryWriteBytes(buf.AsSpan(4), json.Length);
        json.CopyTo(buf, 8);
        s.Write(buf);
        s.Flush();

        var head = new byte[8];
        s.ReadExactly(head);
        if (BitConverter.ToInt32(head, 0) == 2) throw new IOException("Discord closed the connection"); // e.g. unknown client id
        s.ReadExactly(new byte[BitConverter.ToInt32(head, 4)]);
    }
}
