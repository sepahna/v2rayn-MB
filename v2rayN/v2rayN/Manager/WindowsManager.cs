using System.Drawing;
using System.Windows.Media.Imaging;

namespace v2rayN.Manager;

public sealed class WindowsManager
{
    private static readonly Lazy<WindowsManager> instance = new(() => new());
    public static WindowsManager Instance => instance.Value;
    private static readonly string _tag = "WindowsHandler";

    // Both states use the original Barani mark, not unrelated system icons.
    private static readonly Lazy<Icon> ConnectedIcon = new(CreateConnectedIcon);
    private static readonly Lazy<System.Windows.Media.ImageSource> ConnectedWindowIcon = new(() =>
        ToWindowIcon(ConnectedIcon.Value));
    private static readonly Lazy<System.Windows.Media.ImageSource> DisconnectedWindowIcon = new(() =>
        ToWindowIcon(Properties.Resources.NotifyIcon1));

    private static bool IsEnabled(Config config) =>
        config.TunModeItem.EnableTun ||
        config.SystemProxyItem.SysProxyType is ESysProxyType.ForcedChange or ESysProxyType.Pac;

    public Task<Icon> GetNotifyIcon(Config config) =>
        Task.FromResult(IsEnabled(config) ? ConnectedIcon.Value : Properties.Resources.NotifyIcon1);

    public System.Windows.Media.ImageSource GetAppIcon(Config config) =>
        IsEnabled(config) ? ConnectedWindowIcon.Value : DisconnectedWindowIcon.Value;

    private static System.Windows.Media.ImageSource ToWindowIcon(Icon icon)
    {
        var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
            icon.Handle, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        source.Freeze();
        return source;
    }

    private static Icon CreateConnectedIcon()
    {
        using var bitmap = Properties.Resources.NotifyIcon1.ToBitmap();
        for (var y = 0; y < bitmap.Height; y++)
        for (var x = 0; x < bitmap.Width; x++)
        {
            var pixel = bitmap.GetPixel(x, y);
            if (pixel.A == 0 || pixel.R <= pixel.G + 12 || pixel.R <= pixel.B + 12) continue;
            // Swap the red accent to green; retain alpha, neutral details and shading.
            bitmap.SetPixel(x, y, Color.FromArgb(pixel.A, pixel.G, pixel.R, pixel.B));
        }
        var handle = bitmap.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);

    public void RegisterGlobalHotkey(Config config, Action<EGlobalHotkey> handler, Action<bool, string>? update)
    {
        HotkeyManager.Instance.UpdateViewEvent += update;
        HotkeyManager.Instance.HotkeyTriggerEvent += handler;
        HotkeyManager.Instance.Load();
    }
}
