using System;
using System.Globalization;
using System.Runtime.InteropServices;
using CodexQuota.Diagnostics;

namespace CodexQuota.Taskbar
{
    /// <summary>
    /// Native Win32 system tray icon host (Shell_NotifyIconW) so CodexQuota can run silently
    /// inside the Windows notification overflow area without injecting a taskbar widget.
    /// Left-click toggles the flyout; right-click opens a compact context menu.
    /// </summary>
    internal sealed class TrayIconHost : IDisposable
    {
        private const string WindowClassName = "CodexQuotaTrayIconHost";
        private const uint CallbackMessage = 0x8000 + 0x42; // WM_APP + 0x42
        private const uint TrayIconId = 1;

        private const uint NIM_ADD = 0x00000000;
        private const uint NIM_MODIFY = 0x00000001;
        private const uint NIM_DELETE = 0x00000002;
        private const uint NIF_MESSAGE = 0x00000001;
        private const uint NIF_ICON = 0x00000002;
        private const uint NIF_TIP = 0x00000004;

        private const uint WM_NULL = 0x0000;
        private const uint WM_COMMAND = 0x0111;
        private const uint WM_LBUTTONUP = 0x0202;
        private const uint WM_RBUTTONUP = 0x0205;
        private const uint WM_CONTEXTMENU = 0x007B;

        private const uint MF_STRING = 0x00000000;
        private const uint MF_SEPARATOR = 0x00000800;
        private const uint MF_CHECKED = 0x00000008;
        private const uint MF_UNCHECKED = 0x00000000;

        private const uint TPM_RIGHTBUTTON = 0x0002;
        private const uint TPM_RETURNCMD = 0x0100;
        private const uint TPM_NONOTIFY = 0x0080;

        private const uint CmdRefresh = 1001;
        private const uint CmdToggleTaskbarWidget = 1002;
        private const uint CmdQuit = 1003;

        private const uint WS_POPUP = 0x80000000;
        private static readonly IntPtr IDI_APPLICATION = new(32512);
        private static readonly uint TaskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");

        private readonly WndProcDelegate _wndProc;
        private IntPtr _hwnd;
        private IntPtr _hIcon;
        private bool _ownsIcon;
        private bool _iconAdded;
        private bool _disposed;
        private string _tooltip = "CodexQuota";

        public event Action? Clicked;
        public event Action? RefreshRequested;
        public event Action? ToggleTaskbarWidgetRequested;
        public event Action? QuitRequested;

        public TrayIconHost()
        {
            _wndProc = WindowProc;
            EnsureWindow();
            LoadIconHandle();
            AddOrUpdateIcon(NIM_ADD);
            Log.Information($"Tray icon host initialized (hwnd=0x{_hwnd.ToInt64():X}, added={_iconAdded})");
        }

        public IntPtr AnchorHandle
        {
            get
            {
                var shell = FindWindowW("Shell_TrayWnd", null);
                if (shell != IntPtr.Zero)
                {
                    var notify = FindWindowExW(shell, IntPtr.Zero, "TrayNotifyWnd", null);
                    if (notify != IntPtr.Zero)
                        return notify;
                    return shell;
                }
                return _hwnd;
            }
        }

        public void SetTooltip(string? tooltip)
        {
            if (_disposed)
                return;

            string next = string.IsNullOrWhiteSpace(tooltip) ? "CodexQuota" : tooltip.Trim();
            if (next.Length > 127)
                next = next[..127];
            if (next == _tooltip)
                return;

            _tooltip = next;
            AddOrUpdateIcon(_iconAdded ? NIM_MODIFY : NIM_ADD);
        }

        private void EnsureWindow()
        {
            var hInstance = GetModuleHandleW(null);
            var wc = new WNDCLASSEXW
            {
                cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
                hInstance = hInstance,
                lpszClassName = WindowClassName,
            };
            RegisterClassExW(ref wc);

            // Top-level hidden popup (not HWND_MESSAGE) so we receive the TaskbarCreated broadcast
            // if Explorer restarts while CodexQuota is running silently in the tray.
            _hwnd = CreateWindowExW(
                0,
                WindowClassName,
                "CodexQuotaTrayHost",
                WS_POPUP,
                0, 0, 0, 0,
                IntPtr.Zero,
                IntPtr.Zero,
                hInstance,
                IntPtr.Zero);
        }

        private void LoadIconHandle()
        {
            try
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath))
                {
                    IntPtr[] small = new IntPtr[1];
                    uint extracted = ExtractIconExW(exePath, 0, null, small, 1);
                    if (extracted > 0 && small[0] != IntPtr.Zero)
                    {
                        _hIcon = small[0];
                        _ownsIcon = true;
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "TrayIconHost: failed to extract executable icon; falling back to default");
            }

            _hIcon = LoadIconW(IntPtr.Zero, IDI_APPLICATION);
            _ownsIcon = false;
        }

        private void AddOrUpdateIcon(uint message)
        {
            if (_hwnd == IntPtr.Zero)
                return;

            var data = new NOTIFYICONDATAW
            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
                hWnd = _hwnd,
                uID = TrayIconId,
                uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
                uCallbackMessage = CallbackMessage,
                hIcon = _hIcon,
                szTip = _tooltip,
            };

            bool ok = Shell_NotifyIconW(message, ref data);
            if (message == NIM_ADD)
                _iconAdded = ok;
            if (!ok)
                Log.Warning($"TrayIconHost: Shell_NotifyIconW({message}) returned false");
        }

        private void RemoveIcon()
        {
            if (!_iconAdded || _hwnd == IntPtr.Zero)
                return;

            var data = new NOTIFYICONDATAW
            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
                hWnd = _hwnd,
                uID = TrayIconId,
            };
            Shell_NotifyIconW(NIM_DELETE, ref data);
            _iconAdded = false;
        }

        private void ShowContextMenu()
        {
            if (_hwnd == IntPtr.Zero)
                return;

            IntPtr menu = CreatePopupMenu();
            if (menu == IntPtr.Zero)
                return;

            try
            {
                bool zh = string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase);
                string refreshText = AppStrings.Get("Ui.RefreshUsage");
                string toggleWidgetText = zh ? "显示任务栏组件" : "Show taskbar widget";
                string quitText = zh ? "退出" : "Quit";
                uint toggleFlags = MF_STRING | (WidgetAppearanceSettings.ShowTaskbarWidget ? MF_CHECKED : MF_UNCHECKED);

                AppendMenuW(menu, MF_STRING, CmdRefresh, refreshText);
                AppendMenuW(menu, toggleFlags, CmdToggleTaskbarWidget, toggleWidgetText);
                AppendMenuW(menu, MF_SEPARATOR, 0, null);
                AppendMenuW(menu, MF_STRING, CmdQuit, quitText);

                GetCursorPos(out var pt);
                SetForegroundWindow(_hwnd);
                uint cmd = TrackPopupMenu(menu, TPM_RIGHTBUTTON | TPM_RETURNCMD | TPM_NONOTIFY, pt.X, pt.Y, 0, _hwnd, IntPtr.Zero);
                PostMessageW(_hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);

                switch (cmd)
                {
                    case CmdRefresh:
                        RefreshRequested?.Invoke();
                        break;
                    case CmdToggleTaskbarWidget:
                        ToggleTaskbarWidgetRequested?.Invoke();
                        break;
                    case CmdQuit:
                        QuitRequested?.Invoke();
                        break;
                }
            }
            finally
            {
                DestroyMenu(menu);
            }
        }

        private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == CallbackMessage)
            {
                uint trayEvent = (uint)(lParam.ToInt64() & 0xFFFF);
                if (trayEvent == WM_LBUTTONUP)
                    Clicked?.Invoke();
                else if (trayEvent is WM_RBUTTONUP or WM_CONTEXTMENU)
                    ShowContextMenu();
                return IntPtr.Zero;
            }

            if (TaskbarCreatedMessage != 0 && msg == TaskbarCreatedMessage)
            {
                AddOrUpdateIcon(NIM_ADD);
                return IntPtr.Zero;
            }

            if (msg == WM_COMMAND)
                return IntPtr.Zero;

            return DefWindowProcW(hWnd, msg, wParam, lParam);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            RemoveIcon();

            if (_hwnd != IntPtr.Zero)
            {
                DestroyWindow(_hwnd);
                _hwnd = IntPtr.Zero;
            }

            if (_ownsIcon && _hIcon != IntPtr.Zero)
            {
                DestroyIcon(_hIcon);
                _hIcon = IntPtr.Zero;
                _ownsIcon = false;
            }
        }

        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WNDCLASSEXW
        {
            public uint cbSize;
            public uint style;
            public IntPtr lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string? lpszMenuName;
            public string lpszClassName;
            public IntPtr hIconSm;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NOTIFYICONDATAW
        {
            public uint cbSize;
            public IntPtr hWnd;
            public uint uID;
            public uint uFlags;
            public uint uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szTip;
            public uint dwState;
            public uint dwStateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szInfo;
            public uint uTimeoutOrVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string szInfoTitle;
            public uint dwInfoFlags;
            public Guid guidItem;
            public IntPtr hBalloonIcon;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint ExtractIconExW(string lpszFile, int nIconIndex, IntPtr[]? phiconLarge, IntPtr[]? phiconSmall, uint nIcons);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateWindowExW(
            uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
            int x, int y, int nWidth, int nHeight,
            IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessageW(string lpString);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string? lpClassName, string? lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowExW(IntPtr hWndParent, IntPtr hWndChildAfter, string? lpszClass, string? lpszWindow);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadIconW(IntPtr hInstance, IntPtr lpIconName);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        private static extern IntPtr CreatePopupMenu();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool AppendMenuW(IntPtr hMenu, uint uFlags, uint uIDNewItem, string? lpNewItem);

        [DllImport("user32.dll")]
        private static extern bool DestroyMenu(IntPtr hMenu);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

        [DllImport("user32.dll")]
        private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string? lpModuleName);
    }
}
