using System.Diagnostics;
using System.Runtime.InteropServices;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Services;

/// <summary>Меняет малую и большую иконки активного WinUI-окна без перезапуска.</summary>
internal static class KittenWindowIconManager
{
    private const uint WmSetIcon = 0x0080;
    private const uint ImageIcon = 1;
    private const uint LrLoadFromFile = 0x00000010;
    private const int GclpHicon = -14;
    private const int GclpHiconSm = -34;
    private const int SmCxIcon = 11;
    private const int SmCyIcon = 12;
    private const int SmCxSmIcon = 49;
    private const int SmCySmIcon = 50;

    private static readonly object Gate = new();
    private static readonly Dictionary<AssignmentKittenMood, (nint Big, nint Small)> Icons = new();
    private static nint _hwnd;
    private static AssignmentKittenMood _mood = AssignmentKittenMood.Happy;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint LoadImage(
        nint hInst,
        string name,
        uint type,
        int cx,
        int cy,
        uint fuLoad);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint SendMessage(nint hWnd, uint msg, nint wParam, nint lParam);

    [DllImport("user32.dll", EntryPoint = "SetClassLongPtrW", SetLastError = true)]
    private static extern nint SetClassLongPtr64(nint hWnd, int nIndex, nint dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetClassLongW", SetLastError = true)]
    private static extern uint SetClassLong32(nint hWnd, int nIndex, uint dwNewLong);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(nint hIcon);

    public static void Attach(Microsoft.UI.Xaml.Window window)
    {
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            _hwnd = hwnd;
            ApplyToWindow();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Window icon attach failed: {ex.Message}");
        }
    }

    public static void Apply(AssignmentKittenMood mood)
    {
        lock (Gate)
        {
            _mood = mood;
        }

        if (MainThread.IsMainThread)
        {
            ApplyToWindow();
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(ApplyToWindow);
        }
    }

    private static void ApplyToWindow()
    {
        var hwnd = _hwnd;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var mood = _mood;
            if (!TryGetIcons(mood, out var big, out var small))
            {
                return;
            }

            SendMessage(hwnd, WmSetIcon, 1, big);
            SendMessage(hwnd, WmSetIcon, 0, small);

            if (IntPtr.Size == 8)
            {
                SetClassLongPtr64(hwnd, GclpHicon, big);
                SetClassLongPtr64(hwnd, GclpHiconSm, small);
            }
            else
            {
                SetClassLong32(hwnd, GclpHicon, unchecked((uint)big.ToInt64()));
                SetClassLong32(hwnd, GclpHiconSm, unchecked((uint)small.ToInt64()));
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Window icon update failed: {ex.Message}");
        }
    }

    private static bool TryGetIcons(AssignmentKittenMood mood, out nint big, out nint small)
    {
        lock (Gate)
        {
            if (Icons.TryGetValue(mood, out var cached))
            {
                big = cached.Big;
                small = cached.Small;
                return true;
            }
        }

        var file = Path.Combine(
            AppContext.BaseDirectory,
            "AppIcons",
            $"kitten-{mood.ToString().ToLowerInvariant()}.ico");
        if (!File.Exists(file))
        {
            Debug.WriteLine($"Window icon file not found: {file}");
            big = IntPtr.Zero;
            small = IntPtr.Zero;
            return false;
        }

        big = LoadImage(
            IntPtr.Zero,
            file,
            ImageIcon,
            GetSystemMetrics(SmCxIcon),
            GetSystemMetrics(SmCyIcon),
            LrLoadFromFile);
        small = LoadImage(
            IntPtr.Zero,
            file,
            ImageIcon,
            GetSystemMetrics(SmCxSmIcon),
            GetSystemMetrics(SmCySmIcon),
            LrLoadFromFile);

        if (big == IntPtr.Zero || small == IntPtr.Zero)
        {
            if (big != IntPtr.Zero)
            {
                DestroyIcon(big);
            }

            if (small != IntPtr.Zero)
            {
                DestroyIcon(small);
            }

            big = IntPtr.Zero;
            small = IntPtr.Zero;
            return false;
        }

        lock (Gate)
        {
            Icons[mood] = (big, small);
        }

        return true;
    }
}
