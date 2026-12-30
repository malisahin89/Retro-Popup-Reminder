using System.Media;
using System.Runtime.InteropServices;
using System.Text;

namespace RetroPopup.Services;

/// <summary>
/// Bildirim sesi çalar. WAV dosyaları SoundPlayer ile, MP3 (ve MCI'nin desteklediği
/// diğer biçimler) Windows'un yerleşik MCI arayüzü (winmm) ile çalınır.
/// Ek paket gerektirmez.
/// </summary>
public static class NotificationSound
{
    private static readonly object Gate = new();
    private static string? _currentAlias;

    public static void Play(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || LaunchPolicy.IsNetworkPath(path)) return;

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path.Trim());
        }
        catch
        {
            return;
        }

        if (!File.Exists(fullPath)) return;

        string extension = Path.GetExtension(fullPath);
        if (extension.Equals(".wav", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                new SoundPlayer(fullPath).Play();
                return;
            }
            catch
            {
                // SoundPlayer başarısız olursa MCI ile denenir.
            }
        }

        PlayWithMci(fullPath, extension);
    }

    public static void Stop()
    {
        lock (Gate)
            CloseCurrent();
    }

    private static void PlayWithMci(string fullPath, string extension)
    {
        lock (Gate)
        {
            CloseCurrent();

            string alias = "retropopsnd" + Guid.NewGuid().ToString("N");
            string type = extension.Equals(".wav", StringComparison.OrdinalIgnoreCase) ? "waveaudio" : "mpegvideo";

            if (SendCommand($"open \"{fullPath}\" type {type} alias {alias}") != 0)
            {
                // Tür belirtmeden (uzantıdan otomatik cihaz seçimi) bir kez daha dene.
                if (SendCommand($"open \"{fullPath}\" alias {alias}") != 0)
                    return;
            }

            if (SendCommand($"play {alias}") != 0)
            {
                SendCommand($"close {alias}");
                return;
            }

            _currentAlias = alias;
        }
    }

    private static void CloseCurrent()
    {
        if (_currentAlias == null) return;
        SendCommand($"stop {_currentAlias}");
        SendCommand($"close {_currentAlias}");
        _currentAlias = null;
    }

    private static int SendCommand(string command)
    {
        try
        {
            return MciSendString(command, null, 0, IntPtr.Zero);
        }
        catch
        {
            return -1;
        }
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern int MciSendString(string lpstrCommand, StringBuilder? lpstrReturnString, int uReturnLength, IntPtr hwndCallback);
}
