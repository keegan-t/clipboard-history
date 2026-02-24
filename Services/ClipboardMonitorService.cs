using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using ClipboardHistory.Helpers;

namespace ClipboardHistory.Services;

public class ClipboardMonitorService : IDisposable
{
    private readonly ClipboardStorageService _storageService;
    private HwndSource? _hwndSource;
    private DateTime _suppressUntil = DateTime.MinValue;

    public event EventHandler<ClipboardEntry_Args>? EntryAdded;

    public ClipboardMonitorService(ClipboardStorageService storageService)
    {
        _storageService = storageService;
    }

    public void Start()
    {
        var parameters = new HwndSourceParameters("ClipboardMonitorHelper")
        {
            Width = 0,
            Height = 0,
            WindowStyle = unchecked((int)0x80000000) // WS_POPUP
        };
        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);
        NativeMethods.AddClipboardFormatListener(_hwndSource.Handle);
    }

    public void Stop()
    {
        if (_hwndSource != null)
        {
            NativeMethods.RemoveClipboardFormatListener(_hwndSource.Handle);
            _hwndSource.RemoveHook(WndProc);
            _hwndSource.Dispose();
            _hwndSource = null;
        }
    }

    public void SuppressNextUpdate() => _suppressUntil = DateTime.UtcNow.AddMilliseconds(500);

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_CLIPBOARDUPDATE)
        {
            if (DateTime.UtcNow < _suppressUntil)
            {
                handled = true;
                return IntPtr.Zero;
            }

            OnClipboardChanged();
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void OnClipboardChanged()
    {
        var sourceApp = GetSourceAppName();
        _ = ProcessClipboardAsync(sourceApp);
    }

    private async Task ProcessClipboardAsync(string? sourceApp)
    {
        // Must read clipboard on UI thread (already on it via WndProc), then store async
        BitmapSource? image = null;
        string? text = null;

        try
        {
            if (Clipboard.ContainsImage())
            {
                image = Clipboard.GetImage();
                image?.Freeze(); // makes it thread-safe and allows WPF to release the backing store sooner
            }
            else if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList();
                var imageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".tiff", ".ico" };

                foreach (string? file in files)
                {
                    if (file == null) continue;
                    var ext = System.IO.Path.GetExtension(file);
                    if (!imageExtensions.Contains(ext)) continue;

                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.UriSource = new Uri(file, UriKind.Absolute);
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.EndInit();
                        bmp.Freeze();
                        image = bmp;
                    }
                    catch
                    {
                        // skip unreadable files
                    }

                    break;
                }

                // If no image found in drop list, treat as text path list
                if (image == null && Clipboard.ContainsText())
                    text = Clipboard.GetText();
            }
            else if (Clipboard.ContainsText())
            {
                text = Clipboard.GetText();
            }
        }
        catch
        {
            // Clipboard can throw if another app holds it; silently skip
            return;
        }

        Data.ClipboardEntry? newEntry = null;

        if (image != null)
            newEntry = await _storageService.AddImageEntryAsync(image, sourceApp);
        else if (text != null)
            newEntry = await _storageService.AddTextEntryAsync(text, sourceApp);

        if (newEntry != null)
        {
            Application.Current.Dispatcher.Invoke(() =>
                EntryAdded?.Invoke(this, new ClipboardEntry_Args(newEntry)));
        }
    }

    private static string? GetSourceAppName()
    {
        try
        {
            // GetClipboardOwner returns zero for OLE/COM clipboard (e.g. Electron apps like Discord)
            var hwnd = NativeMethods.GetClipboardOwner();
            if (hwnd == IntPtr.Zero)
                hwnd = NativeMethods.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return null;

            NativeMethods.GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == 0) return null;

            using var process = Process.GetProcessById((int)pid);

            // MainModule can throw Win32Exception (e.g. 32/64-bit mismatch) - keep ProcessName as fallback
            try
            {
                var description = process.MainModule?.FileVersionInfo.FileDescription;
                if (!string.IsNullOrWhiteSpace(description))
                    return description;
            }
            catch
            {
                // fall through to ProcessName
            }

            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose() => Stop();
}

public class ClipboardEntry_Args : EventArgs
{
    public Data.ClipboardEntry Entry { get; }
    public ClipboardEntry_Args(Data.ClipboardEntry entry) => Entry = entry;
}