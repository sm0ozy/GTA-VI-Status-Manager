using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GtaViStatusManager;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    private const string AppId = "1575935178990158026";
    private const string AssetKey = "grandtheftautovi";
    private readonly TextBox details = new() { Text = "Играет в Grand Theft Auto VI" };
    private readonly TextBox state = new() { Text = "На PlayStation 5" };
    private readonly Label status = new() { Text = "Статус выключен", AutoSize = true };
    private readonly Label elapsed = new() { Text = "00:00:00", AutoSize = true };
    private readonly Button startButton = new() { Text = "ВКЛЮЧИТЬ СТАТУС", Width = 220, Height = 42 };
    private readonly Button stopButton = new() { Text = "ВЫКЛЮЧИТЬ", Width = 160, Height = 42 };
    private readonly CheckBox autostart = new() { Text = "Запускать программу вместе с Windows", AutoSize = true };
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 500 };
    private DiscordIpc? ipc;
    private DateTimeOffset? startedAt;
    private bool active;
    private bool allowClose;
    
    public MainForm()
    {
        Text = "GTA VI Status Manager";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 440);
        MinimumSize = new Size(560, 440);
        BackColor = Color.FromArgb(17, 19, 24);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        BuildUi();
        autostart.Checked = IsAutostartEnabled();
        autostart.CheckedChanged += (_, _) => SetAutostart(autostart.Checked);
        startButton.Click += async (_, _) => await StartPresenceAsync();
stopButton.Click += async (_, _) => await StopPresenceAsync();
timer.Tick += (_, _) => UpdateTimer();
timer.Start();

FormClosing += async (_, e) =>
{
    if (allowClose) return;

    e.Cancel = true;
    allowClose = true;

    await StopPresenceAsync();

    Close();
};
    }

    private void BuildUi()
    {
        var title = new Label { Text = "GRAND THEFT AUTO VI", Font = new Font("Segoe UI", 19, FontStyle.Bold), AutoSize = true, Location = new Point(24, 20) };
        var subtitle = new Label { Text = "DISCORD RICH PRESENCE  •  WINDOWS 11", ForeColor = Color.Silver, AutoSize = true, Location = new Point(27, 58) };
        var statusPanel = new Panel { BackColor = Color.FromArgb(28, 31, 40), Location = new Point(24, 92), Size = new Size(500, 94) };
        var statusTitle = new Label { Text = "СТАТУС DISCORD", ForeColor = Color.Silver, AutoSize = true, Location = new Point(16, 12) };
        status.Location = new Point(16, 36);
        status.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        elapsed.Location = new Point(16, 58);
        elapsed.Font = new Font("Segoe UI", 18, FontStyle.Bold);
        statusPanel.Controls.AddRange(new Control[] { statusTitle, status, elapsed });

        var detailsLabel = new Label { Text = "Верхняя строка", AutoSize = true, Location = new Point(25, 205) };
        details.SetBounds(25, 228, 500, 28);
        StyleTextBox(details);
        var stateLabel = new Label { Text = "Нижняя строка", AutoSize = true, Location = new Point(25, 270) };
        state.SetBounds(25, 293, 500, 28);
        StyleTextBox(state);

        startButton.Location = new Point(25, 342);
        startButton.BackColor = Color.FromArgb(88, 101, 242);
        startButton.ForeColor = Color.White;
        startButton.FlatStyle = FlatStyle.Flat;
        startButton.FlatAppearance.BorderSize = 0;
        stopButton.Location = new Point(265, 342);
        stopButton.BackColor = Color.FromArgb(52, 56, 66);
        stopButton.ForeColor = Color.White;
        stopButton.FlatStyle = FlatStyle.Flat;
        stopButton.FlatAppearance.BorderSize = 0;
        autostart.Location = new Point(27, 400);

        Controls.AddRange(new Control[] { title, subtitle, statusPanel, detailsLabel, details, stateLabel, state, startButton, stopButton, autostart });
    }

    private static void StyleTextBox(TextBox box)
    {
        box.BackColor = Color.FromArgb(32, 35, 43);
        box.ForeColor = Color.White;
        box.BorderStyle = BorderStyle.FixedSingle;
    }

    private async Task StartPresenceAsync()
    {
        if (active) return;
        try
        {
            status.Text = "Подключение к Discord…";
            startButton.Enabled = false;
            ipc = new DiscordIpc();
            await ipc.ConnectAsync(AppId);
            startedAt = DateTimeOffset.UtcNow;
            await SendActivityAsync();
            active = true;
            status.Text = "АКТИВНО — статус отправлен в Discord";
        }
        catch (Exception ex)
        {
            ipc?.Dispose();
            ipc = null;
            startedAt = null;
            status.Text = "Не удалось подключиться";
            MessageBox.Show(
                "Убедись, что обычный Discord запущен на этом компьютере.\n\n" +
                "Проверь Application ID и попробуй ещё раз.\n\n" + ex.Message,
                "GTA VI Status Manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { startButton.Enabled = true; }
    }

    private async Task SendActivityAsync()
    {
        if (ipc is null || startedAt is null) return;
        var activity = new System.Collections.Generic.Dictionary<string, object?>();

if (!string.IsNullOrWhiteSpace(details.Text))
    activity["details"] = details.Text.Trim();

if (!string.IsNullOrWhiteSpace(state.Text))
    activity["state"] = state.Text.Trim();

activity["timestamps"] = new
{
    start = startedAt.Value.ToUnixTimeMilliseconds()
};

activity["assets"] = new
{
    large_image = AssetKey,
    large_text = "Grand Theft Auto VI"
};

await ipc.SetActivityAsync(activity);
    }

    private async Task StopPresenceAsync()
{
    stopButton.Enabled = false;

    try
    {
        if (ipc is not null)
        {
            try
            {
                await ipc.ClearActivityAsync().WaitAsync(
                    TimeSpan.FromSeconds(3));
            }
            catch { }
        }
    }
    finally
    {
        ipc?.Dispose();
        ipc = null;
        active = false;
        startedAt = null;
        elapsed.Text = "00:00:00";
        status.Text = "Статус выключен";
        stopButton.Enabled = true;
    }
}

    private void UpdateTimer()
    {
        if (!active || startedAt is null) return;
        var span = DateTimeOffset.UtcNow - startedAt.Value;
        elapsed.Text = $"{(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}";
    }

    private static string StartupShortcutPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "GTA VI Status Manager.bat");
    }

    private static bool IsAutostartEnabled() => File.Exists(StartupShortcutPath());

    private static void SetAutostart(bool enabled)
    {
        var path = StartupShortcutPath();
        if (enabled)
        {
            var exe = Application.ExecutablePath;
            File.WriteAllText(path, $"@echo off\r\nstart \"\" \"{exe}\"\r\n", Encoding.Default);
        }
        else if (File.Exists(path)) File.Delete(path);
    }
}

internal sealed class DiscordIpc : IDisposable
{
    private NamedPipeClientStream? pipe;
    private int nonce;

    public async Task ConnectAsync(string clientId)
    {
        Exception? last = null;
        for (int i = 0; i < 10; i++)
        {
            var candidate = new NamedPipeClientStream(".", $"discord-ipc-{i}", PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                await candidate.ConnectAsync(1200);
                pipe = candidate;
                var hello = JsonSerializer.Serialize(new { v = 1, client_id = clientId });
                await WriteFrameAsync(0, hello);
                var response = await ReadFrameAsync();
                using var doc = JsonDocument.Parse(response);
                if (!doc.RootElement.TryGetProperty("evt", out var evt) || evt.GetString() != "READY")
                    throw new IOException("Discord IPC handshake did not return READY.");
                return;
            }
            catch (Exception ex)
            {
                last = ex;
                candidate.Dispose();
                pipe = null;
            }
        }
        throw new IOException("Не найден локальный Discord IPC. Запусти Discord для ПК и повтори попытку.", last);
    }

    public async Task SetActivityAsync(object activity)
    {
        var payload = JsonSerializer.Serialize(new
        {
            cmd = "SET_ACTIVITY",
            args = new { pid = Environment.ProcessId, activity },
            nonce = Interlocked.Increment(ref nonce).ToString()
        });
        await WriteFrameAsync(1, payload);
        _ = await ReadFrameAsync();
    }

    public async Task ClearActivityAsync()
    {
        if (pipe is null || !pipe.IsConnected) return;
        var payload = JsonSerializer.Serialize(new
        {
            cmd = "SET_ACTIVITY",
            args = new { pid = Environment.ProcessId, activity = (object?)null },
            nonce = Interlocked.Increment(ref nonce).ToString()
        });
        await WriteFrameAsync(1, payload);
        _ = await ReadFrameAsync();
    }

    private async Task WriteFrameAsync(int opcode, string json)
    {
        if (pipe is null) throw new IOException("Discord IPC is not connected.");
        var bytes = Encoding.UTF8.GetBytes(json);
        var header = new byte[8];
        BitConverter.GetBytes(opcode).CopyTo(header, 0);
        BitConverter.GetBytes(bytes.Length).CopyTo(header, 4);
        await pipe.WriteAsync(header);
        await pipe.WriteAsync(bytes);
        await pipe.FlushAsync();
    }

    private async Task<string> ReadFrameAsync()
    {
        if (pipe is null) throw new IOException("Discord IPC is not connected.");
        var header = new byte[8];
        await ReadExactlyAsync(pipe, header);
        int length = BitConverter.ToInt32(header, 4);
        if (length < 0 || length > 1024 * 1024) throw new IOException("Invalid Discord IPC frame.");
        var data = new byte[length];
        await ReadExactlyAsync(pipe, data);
        return Encoding.UTF8.GetString(data);
    }

    private static async Task ReadExactlyAsync(Stream stream, byte[] buffer)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset));
            if (read == 0) throw new EndOfStreamException("Discord IPC connection closed.");
            offset += read;
        }
    }

    public void Dispose()
    {
        pipe?.Dispose();
        pipe = null;
    }
}
