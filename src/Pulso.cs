// Pulso - auto clicker e gravador de macros para Windows (WPF, .NET Framework 4.8)
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Shapes = System.Windows.Shapes;
using WF = System.Windows.Forms;
using SD = System.Drawing;
using SD2 = System.Drawing.Drawing2D;

[assembly: AssemblyTitle("Pulso")]
[assembly: AssemblyProduct("Pulso")]
[assembly: AssemblyDescription("Pulso - auto clicker e gravador de macros")]
[assembly: AssemblyCopyright("Pulso")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]
[assembly: AssemblyInformationalVersion("2.1.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Pulso
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public InputUnion u; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] public struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr extra; }
        public delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint type);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr mon, int type, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT ptDst, ref SIZE size, IntPtr src, ref POINT ptSrc, int key, ref BLENDFUNCTION blend, int flags);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr wp, IntPtr lp);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint ms);
        [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);
        [DllImport("advapi32.dll")] public static extern bool OpenProcessToken(IntPtr proc, uint access, out IntPtr token);
        [DllImport("advapi32.dll")] public static extern bool GetTokenInformation(IntPtr token, int cls, out int info, int len, out int ret);

        public static readonly int InputSize = Marshal.SizeOf(typeof(INPUT));

        public static string ProcessPath(uint pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024); int size = sb.Capacity;
                return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
            }
            finally { CloseHandle(h); }
        }

        public static string ProcessNameOf(IntPtr hwnd)
        {
            try
            {
                uint pid; GetWindowThreadProcessId(hwnd, out pid);
                string path = ProcessPath(pid);
                if (path != null) return System.IO.Path.GetFileNameWithoutExtension(path);
                using (var p = Process.GetProcessById((int)pid)) return p.ProcessName;
            }
            catch { return ""; }
        }

        // true só quando dá para confirmar que o processo está elevado (admin)
        public static bool IsElevatedWindow(IntPtr hwnd)
        {
            uint pid; GetWindowThreadProcessId(hwnd, out pid);
            IntPtr h = OpenProcess(0x1000, false, pid);
            if (h == IntPtr.Zero) return false;
            try
            {
                IntPtr tok;
                if (!OpenProcessToken(h, 0x0008, out tok)) return false;
                try { int elev, ret; return GetTokenInformation(tok, 20, out elev, 4, out ret) && elev != 0; }
                finally { CloseHandle(tok); }
            }
            finally { CloseHandle(h); }
        }

        public static double ScaleAt(int x, int y)
        {
            try
            {
                var mon = MonitorFromPoint(new POINT { X = x, Y = y }, 2);
                uint dx, dy;
                if (GetDpiForMonitor(mon, 0, out dx, out dy) == 0) return dx / 96.0;
            }
            catch { }
            return 1.0;
        }

        public static void MakeOverlay(Window w)
        {
            IntPtr h = new WindowInteropHelper(w).Handle;
            int ex = GetWindowLong(h, -20);
            SetWindowLong(h, -20, ex | 0x20 | 0x80 | 0x80000 | 0x08000000);
        }

        public static void KeepOnTop(IntPtr h)
        {
            if (h != IntPtr.Zero) SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }
    }

    static class Input
    {
        static readonly uint[] Down = { 0x0002, 0x0008, 0x0020 };
        static readonly uint[] Up = { 0x0004, 0x0010, 0x0040 };
        static readonly HashSet<int> Extended = new HashSet<int> { 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E, 0x6F, 0x90, 0xA3, 0xA5, 0x5B, 0x5C };

        static Native.INPUT MouseIn(uint flags, int data)
        {
            var i = new Native.INPUT(); i.type = 0; i.u.mi.dwFlags = flags; i.u.mi.mouseData = unchecked((uint)data); return i;
        }
        static Native.INPUT KeyIn(int vk, bool up)
        {
            var i = new Native.INPUT(); i.type = 1;
            i.u.ki.wVk = (ushort)vk;
            i.u.ki.wScan = (ushort)Native.MapVirtualKey((uint)vk, 0);
            i.u.ki.dwFlags = (up ? 2u : 0u) | (Extended.Contains(vk) ? 1u : 0u);
            return i;
        }

        // action: 0 esquerdo, 1 direito, 2 meio, 3 tecla
        public static void Tap(int action, int vk, bool dbl)
        {
            int n = dbl ? 4 : 2;
            var arr = new Native.INPUT[n];
            for (int k = 0; k < n; k++)
                arr[k] = action == 3 ? KeyIn(vk, k % 2 == 1) : MouseIn(k % 2 == 0 ? Down[action] : Up[action], 0);
            Native.SendInput((uint)n, arr, Native.InputSize);
        }

        public static void Press(int action, int vk, bool down)
        {
            var arr = new[] { action == 3 ? KeyIn(vk, !down) : MouseIn(down ? Down[action] : Up[action], 0) };
            Native.SendInput(1, arr, Native.InputSize);
        }

        public static void Wheel(int delta)
        {
            Native.SendInput(1, new[] { MouseIn(0x0800, delta) }, Native.InputSize);
        }

        public static bool IsHeld(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }
    }

    static class Sfx
    {
        static SoundPlayer start, stop, tick;
        static byte[] Tone(double f1, double f2, int ms, double vol)
        {
            int rate = 44100, n = rate * ms / 1000;
            using (var mem = new MemoryStream())
            using (var w = new BinaryWriter(mem))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                double ph = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / n, f = f1 + (f2 - f1) * t;
                    ph += 2 * Math.PI * f / rate;
                    double env = Math.Min(1, i / (rate * 0.004)) * Math.Pow(1 - t, 2);
                    w.Write((short)(Math.Sin(ph) * env * vol * 32767));
                }
                return mem.ToArray();
            }
        }
        static SoundPlayer Make(byte[] b) { var p = new SoundPlayer(new MemoryStream(b)); p.Load(); return p; }
        public static void Init()
        {
            start = Make(Tone(620, 1040, 110, 0.35));
            stop = Make(Tone(900, 480, 120, 0.35));
            tick = Make(Tone(1500, 1500, 35, 0.22));
        }
        public static void Start() { try { start.Play(); } catch { } }
        public static void Stop() { try { stop.Play(); } catch { } }
        public static void Tick() { try { tick.Play(); } catch { } }
    }

    public class SeqPoint : INotifyPropertyChanged
    {
        int num, btn, delay;
        public int X, Y;
        public int Num { get { return num; } set { num = value; On("Num"); } }
        public string Pos { get { return "X " + X + "    Y " + Y; } }
        public int Btn { get { return btn; } set { btn = value; On("Btn"); On("BtnName"); } }
        public string BtnName { get { return btn == 1 ? "Direito" : btn == 2 ? "Meio" : "Esquerdo"; } }
        public int Delay { get { return delay; } set { delay = Math.Max(0, value); } }
        public string DelayText
        {
            get { return delay.ToString(); }
            set { int v; if (int.TryParse((value ?? "").Trim(), out v)) delay = Math.Max(0, v); }
        }
        public event PropertyChangedEventHandler PropertyChanged;
        void On(string n) { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(n)); }
    }

    public class AppItem
    {
        public string Name { get; set; }
        public string Label { get; set; }
        public string Title { get; set; }
        public ImageSource Icon { get; set; }
    }

    public class ProfileItem
    {
        public string Name { get; set; }
        public string Info { get; set; }
        public Dictionary<string, string> Data;
        public string Target;
    }

    public class MacroItem
    {
        public string Name { get; set; }
        public string Info { get; set; }
    }

    // Tipos: 1 mover, 2 botão desce, 3 botão sobe, 4 roda, 5 tecla desce, 6 tecla sobe
    public class MacroEvent { public int Delay, Kind, A, B, C; }

    class Job
    {
        public int Ms, Action, Vk, Type, Where, FX, FY, Stop, HoldVk;
        public long StopVal;
        public List<int[]> Seq;
        public List<MacroEvent> Macro;
        public double Speed = 1;
        public bool SeqLoop, HoldAct, MouseStop, Countdown;
        public string Target;
    }

    class RunCtx
    {
        public Job J;
        public Stopwatch Sw;
        public IntPtr LastH = new IntPtr(-1);
        public int State;
        public bool Elev, Paused, HaveExpect;
        public Native.POINT Expect;
        public List<int[]> Pressed = new List<int[]>();
    }

    struct Hotkey
    {
        public int Vk, Mods;
        public Hotkey(int mods, int vk) { Mods = mods; Vk = vk; }
        public override string ToString() { return Mods + "," + Vk; }
        public static Hotkey Parse(string s, Hotkey def)
        {
            try { var p = s.Split(','); return new Hotkey(int.Parse(p[0]), int.Parse(p[1])); } catch { return def; }
        }
    }

    class Marker { public int X, Y; public string Label; public bool Active; }

    // Janela transparente (pixels reais, funciona com várias telas e escalas) que desenha os alvos
    class MarkerOverlay : WF.Form
    {
        public MarkerOverlay()
        {
            FormBorderStyle = WF.FormBorderStyle.None; ShowInTaskbar = false;
            StartPosition = WF.FormStartPosition.Manual; Size = new SD.Size(1, 1); Location = new SD.Point(-32000, -32000);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override WF.CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8; return cp; }
        }

        public void Render(List<Marker> ms, bool lines)
        {
            if (ms.Count == 0) { Hide(); return; }
            var sc = ms.Select(m => Native.ScaleAt(m.X, m.Y)).ToList();
            int pad = (int)Math.Ceiling(24 * sc.Max());
            int minX = ms.Min(m => m.X) - pad, minY = ms.Min(m => m.Y) - pad;
            int w = ms.Max(m => m.X) + pad - minX, h = ms.Max(m => m.Y) + pad - minY;
            var violet = SD.Color.FromArgb(124, 92, 255); var cyan = SD.Color.FromArgb(34, 211, 238);
            using (var bmp = new SD.Bitmap(w, h, SD.Imaging.PixelFormat.Format32bppArgb))
            {
                using (var g = SD.Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SD2.SmoothingMode.AntiAlias;
                    g.TextRenderingHint = SD.Text.TextRenderingHint.AntiAlias;
                    g.Clear(SD.Color.Transparent);
                    if (lines)
                        for (int i = 1; i < ms.Count; i++)
                            using (var pen = new SD.Pen(SD.Color.FromArgb(160, 34, 211, 238), (float)(2 * sc[i])) { DashStyle = SD2.DashStyle.Dash })
                                g.DrawLine(pen, ms[i - 1].X - minX, ms[i - 1].Y - minY, ms[i].X - minX, ms[i].Y - minY);
                    for (int i = 0; i < ms.Count; i++)
                    {
                        float s = (float)sc[i], r = 15 * s;
                        var rc = new SD.RectangleF(ms[i].X - minX - r, ms[i].Y - minY - r, 2 * r, 2 * r);
                        using (var gb = new SD2.LinearGradientBrush(rc, violet, cyan, 45f))
                        {
                            if (ms[i].Active) g.FillEllipse(gb, rc);
                            else using (var fb = new SD.SolidBrush(SD.Color.FromArgb(225, 14, 14, 20))) g.FillEllipse(fb, rc);
                            using (var pen = new SD.Pen(gb, 2.5f * s)) g.DrawEllipse(pen, rc);
                        }
                        if (string.IsNullOrEmpty(ms[i].Label))
                            g.FillEllipse(SD.Brushes.White, rc.X + r - 3 * s, rc.Y + r - 3 * s, 6 * s, 6 * s);
                        else
                            using (var f = new SD.Font("Segoe UI", 12 * s, SD.FontStyle.Bold, SD.GraphicsUnit.Pixel))
                            using (var sf = new SD.StringFormat { Alignment = SD.StringAlignment.Center, LineAlignment = SD.StringAlignment.Center })
                                g.DrawString(ms[i].Label, f, SD.Brushes.White, rc, sf);
                    }
                }
                if (!Visible) Show();
                Apply(bmp, minX, minY);
            }
            Native.KeepOnTop(Handle);
        }

        void Apply(SD.Bitmap bmp, int x, int y)
        {
            IntPtr screen = Native.GetDC(IntPtr.Zero), mem = Native.CreateCompatibleDC(screen);
            IntPtr hb = bmp.GetHbitmap(SD.Color.FromArgb(0)), old = Native.SelectObject(mem, hb);
            try
            {
                var size = new Native.SIZE { cx = bmp.Width, cy = bmp.Height };
                var src = new Native.POINT(); var dst = new Native.POINT { X = x, Y = y };
                var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                Native.UpdateLayeredWindow(Handle, screen, ref dst, ref size, mem, ref src, 0, ref blend, 2);
            }
            finally
            {
                Native.SelectObject(mem, old); Native.DeleteObject(hb); Native.DeleteDC(mem); Native.ReleaseDC(IntPtr.Zero, screen);
            }
        }
    }

    class MenuColors : WF.ProfessionalColorTable
    {
        public bool Dark = true;
        SD.Color Bg { get { return Dark ? SD.Color.FromArgb(28, 28, 38) : SD.Color.White; } }
        SD.Color Hi { get { return Dark ? SD.Color.FromArgb(50, 50, 70) : SD.Color.FromArgb(238, 234, 255); } }
        SD.Color Br { get { return Dark ? SD.Color.FromArgb(52, 52, 70) : SD.Color.FromArgb(220, 220, 230); } }
        public override SD.Color ToolStripDropDownBackground { get { return Bg; } }
        public override SD.Color ImageMarginGradientBegin { get { return Bg; } }
        public override SD.Color ImageMarginGradientMiddle { get { return Bg; } }
        public override SD.Color ImageMarginGradientEnd { get { return Bg; } }
        public override SD.Color MenuBorder { get { return Br; } }
        public override SD.Color MenuItemBorder { get { return Hi; } }
        public override SD.Color MenuItemSelected { get { return Hi; } }
        public override SD.Color MenuItemSelectedGradientBegin { get { return Hi; } }
        public override SD.Color MenuItemSelectedGradientEnd { get { return Hi; } }
        public override SD.Color SeparatorDark { get { return Br; } }
        public override SD.Color SeparatorLight { get { return Bg; } }
    }

    class PulsoApp
    {
        public const string Version = "2.1.0";
        public const string SiteUrl = "https://pipocajoga7-prog.github.io/pulso/";

        readonly Window win;
        IntPtr hwnd;
        readonly Dispatcher ui;

        // estado do clicker
        volatile bool running;
        volatile int phase;          // 0 parado, 1 contagem, 2 clicando, 3 app fora de foco, 4 Pulso em foco, 5 clicando em app admin
        volatile int countdown;
        volatile int curIndex = -1;
        volatile string stopReason;
        long clicks, runsDone;
        int clickStartTick, lastElapsedMs;
        bool lastWasMacro;
        Thread worker;

        // ajustes
        Hotkey hkToggle = new Hotkey(0, 0x75), hkCapture = new Hotkey(0, 0x76), hkRecord = new Hotkey(0, 0x77);
        int actionVk = 0x20;
        string target = "", targetLabel = "";
        ImageSource targetIconSrc;
        long totalClicks, totalMs, sessions;
        string currentProfile = "", currentMacro = "";
        int captureMode;  // 1 tecla da ação, 2 atalho iniciar, 3 capturar, 4 gravar
        int themeMode;    // 0 sistema, 1 escuro, 2 claro
        bool sync, loading, firstRun, darkNow = true;
        public bool Restarting;
        public static bool SelfElevated;

        // gravação de macro
        volatile bool recording;
        List<MacroEvent> recEvents;
        uint recLastTime, recLastMove;
        int recStartTick;
        bool recMoves;
        Native.HookProc mouseProc, keyProc;
        IntPtr hMouse, hKey;
        readonly HashSet<int> recKeysDown = new HashSet<int>();
        bool[] recBtnDown = new bool[3], recBtnIgnored = new bool[3];
        Native.RECT ownRect;

        // visual
        readonly ObservableCollection<SeqPoint> seq = new ObservableCollection<SeqPoint>();
        List<ProfileItem> profiles = new List<ProfileItem>();
        List<MacroItem> macros = new List<MacroItem>();
        readonly List<KeyValuePair<int, long>> hist = new List<KeyValuePair<int, long>>();
        int tickCount;
        readonly List<double> samples = new List<double>();
        string toast; DateTime toastUntil;
        IntPtr lastAutoHwnd;
        int lastOverlayIndex = -2;
        BitmapSource logoSrc;
        WF.NotifyIcon tray;
        readonly MenuColors menuColors = new MenuColors();
        Window hud; TextBlock hudState, hudCps, hudCount; Shapes.Ellipse hudDot;
        MarkerOverlay overlay;

        public static readonly string Dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Pulso");
        static readonly string ProfDir = System.IO.Path.Combine(Dir, "perfis");
        static readonly string MacroDir = System.IO.Path.Combine(Dir, "macros");
        static readonly string ConfigFile = System.IO.Path.Combine(Dir, "config.txt");
        public static readonly string LogFile = System.IO.Path.Combine(Dir, "erros.log");

        static readonly string[][] Palette =
        {
            new[] { "WinBg", "#0D0D13", "#F4F4F9" }, new[] { "WinBorder", "#26263A", "#D9D9E4" },
            new[] { "CardBg", "#14141C", "#FFFFFF" }, new[] { "Line", "#22222F", "#E5E5EE" },
            new[] { "FieldBg", "#1D1D28", "#F0F0F6" }, new[] { "FieldBorder", "#2A2A3A", "#DCDCE6" },
            new[] { "Text", "#F2F2F7", "#16161F" }, new[] { "LabelFg", "#C9C9D8", "#3B3B4D" },
            new[] { "Sub", "#8A8AA0", "#6B6B80" }, new[] { "SegText", "#9A9AB2", "#66667C" },
            new[] { "SegHover", "#262634", "#E6E6EF" }, new[] { "SegHoverText", "#E6E6F0", "#1E1E2A" },
            new[] { "SegOn", "#33334A", "#FFFFFF" }, new[] { "SegOnText", "#FFFFFF", "#16161F" },
            new[] { "GhostBg", "#22222F", "#EEEEF4" }, new[] { "GhostHover", "#2D2D3E", "#E3E3EC" },
            new[] { "GhostPress", "#3A3A50", "#D7D7E2" }, new[] { "GhostText", "#FFFFFF", "#1E1E2A" },
            new[] { "IconText", "#B8B8CC", "#5A5A70" }, new[] { "IconHover", "#262634", "#EAEAF2" },
            new[] { "TrackOff", "#2C2C3C", "#D9D9E3" }, new[] { "KnobOff", "#9C9CB4", "#FFFFFF" },
            new[] { "SliderTrack", "#2A2A3A", "#DEDEE8" }, new[] { "ScrollThumb", "#34344A", "#C9C9D6" },
            new[] { "ListItem", "#1A1A24", "#F6F6FA" }, new[] { "ListHover", "#20202C", "#EEEEF5" },
            new[] { "ListSel", "#252538", "#EEEAFF" }, new[] { "Chip", "#1F1F2C", "#EFEFF5" },
            new[] { "Placeholder", "#5E5E76", "#9C9CB0" }, new[] { "TabHover", "#D8D8E6", "#2B2B3A" },
        };

        T F<T>(string name) where T : class { return (T)win.FindName(name); }
        TextBox TB(string n) { return F<TextBox>(n); }
        RadioButton RB(string n) { return F<RadioButton>(n); }
        CheckBox SW(string n) { return F<CheckBox>(n); }
        Button BT(string n) { return F<Button>(n); }
        TextBlock TX(string n) { return F<TextBlock>(n); }
        bool On(string rb) { return RB(rb).IsChecked == true; }
        bool IsOn(string sw) { return SW(sw).IsChecked == true; }

        static Stream Res(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

        public PulsoApp()
        {
            using (var s = Res("Pulso.xaml")) win = (Window)XamlReader.Load(s);
            ui = win.Dispatcher;
            using (var s = Res("pulso.ico")) win.Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            using (var s = Res("logo.png")) logoSrc = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            F<Image>("logoImg").Source = logoSrc;
            F<Image>("aboutLogo").Source = logoSrc;
            TX("aboutVersion").Text = "Pulso " + Version;
            for (int i = 0; i < 60; i++) samples.Add(0);
            Sfx.Init();
            SelfElevated = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
            F<Border>("adminBadge").Visibility = SelfElevated ? Visibility.Visible : Visibility.Collapsed;
            if (SelfElevated)
            {
                TX("adminText").Text = "O Pulso está rodando como administrador: ele consegue clicar também em apps abertos como admin.";
                BT("btnAdmin").IsEnabled = false;
            }
            if (SiteUrl.Length > 0) BT("btnSite").Visibility = Visibility.Visible;

            Wire();
            LoadConfig();
            ApplyTheme();
            RefreshProfiles();
            RefreshMacros();
            RefreshApps();
            UpdateVis();
            UpdateStats();
            F<Border>("welcome").Visibility = firstRun ? Visibility.Visible : Visibility.Collapsed;

            win.Loaded += delegate { RefreshOverlay(); };
            win.SourceInitialized += delegate
            {
                hwnd = new WindowInteropHelper(win).Handle;
                HwndSource.FromHwnd(hwnd).AddHook(WndProc);
                RegisterHotkeys(true);
            };
            SystemEvents.UserPreferenceChanged += OnSystemPrefs;

            var timer = new DispatcherTimer(DispatcherPriority.Normal, ui);
            timer.Interval = TimeSpan.FromMilliseconds(100);
            timer.Tick += delegate { OnTick(); };
            timer.Start();
        }

        public Window Window { get { return win; } }

        // ================= Ligações da interface =================
        void Wire()
        {
            F<Grid>("titleBar").MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 1) try { win.DragMove(); } catch { } };
            BT("btnMin").Click += delegate { win.WindowState = WindowState.Minimized; };
            BT("btnClose").Click += delegate { win.Close(); };
            win.Closing += delegate { OnClosing(); };
            win.StateChanged += delegate { if (win.WindowState == WindowState.Minimized && IsOn("swTray")) ToTray(); };
            win.PreviewKeyDown += OnPreviewKey;

            foreach (int i in new[] { 0, 1, 2, 3, 4 })
            {
                int idx = i;
                RB("tab" + i).Checked += delegate { ShowPage(idx); };
            }

            BT("btnPower").Click += delegate { Toggle(false); };
            BT("btnWelcome").Click += delegate { F<Border>("welcome").Visibility = Visibility.Collapsed; SaveConfig(); };

            var sl = F<Slider>("slCps");
            sl.ValueChanged += delegate
            {
                if (sync) return; sync = true;
                int c = (int)Math.Round(sl.Value);
                TB("tbCps").Text = c.ToString();
                TB("tbMs").Text = Math.Max(1, (int)Math.Round(1000.0 / c)).ToString();
                sync = false;
            };
            TB("tbCps").TextChanged += delegate
            {
                if (sync) return; double c;
                if (!TryNum(TB("tbCps").Text, out c) || c <= 0) return;
                c = Math.Min(c, 1000); sync = true;
                TB("tbMs").Text = Math.Max(1, (int)Math.Round(1000.0 / c)).ToString();
                sl.Value = Math.Max(1, Math.Min(100, c)); sync = false;
            };
            TB("tbMs").TextChanged += delegate
            {
                if (sync) return; double m;
                if (!TryNum(TB("tbMs").Text, out m) || m < 1) return;
                sync = true; double c = 1000.0 / m;
                TB("tbCps").Text = Fmt(c);
                sl.Value = Math.Max(1, Math.Min(100, c)); sync = false;
            };

            foreach (var n in new[] { "rbLeft", "rbRight", "rbMid", "rbKey", "rbCursor", "rbFixed", "rbSeq", "rbMacro", "rbNever", "rbAfterN", "rbAfterT",
                                      "rbSingle", "rbDouble", "rbHoldBtn", "rbToggle", "rbHoldKey" })
                RB(n).Checked += delegate { UpdateVis(); };

            BT("btnKey").Click += delegate { BeginCapture(1, BT("btnKey")); };
            BT("btnHkToggle").Click += delegate { BeginCapture(2, BT("btnHkToggle")); };
            BT("btnHkCapture").Click += delegate { BeginCapture(3, BT("btnHkCapture")); };
            BT("btnHkRecord").Click += delegate { BeginCapture(4, BT("btnHkRecord")); };
            BT("btnCapture").Click += delegate { Toast("Ponha o mouse no lugar e aperte " + HkName(hkCapture)); };
            BT("btnGoSeq").Click += delegate { RB("tab1").IsChecked = true; };
            BT("btnGoMacro").Click += delegate { RB("tab4").IsChecked = true; };
            BT("btnGoApps").Click += delegate { RB("tab2").IsChecked = true; };
            TB("tbX").TextChanged += delegate { RefreshOverlay(); };
            TB("tbY").TextChanged += delegate { RefreshOverlay(); };

            SW("swShow").Checked += delegate { SW("swShow2").IsChecked = true; RefreshOverlay(); };
            SW("swShow").Unchecked += delegate { SW("swShow2").IsChecked = false; RefreshOverlay(); };
            SW("swShow2").Checked += delegate { SW("swShow").IsChecked = true; };
            SW("swShow2").Unchecked += delegate { SW("swShow").IsChecked = false; };

            // sequência
            var lbSeq = F<ListBox>("lbSeq");
            lbSeq.ItemsSource = seq;
            seq.CollectionChanged += delegate { Renumber(); UpdateVis(); };
            lbSeq.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnSeqButton));
            BT("btnSeqAdd").Click += delegate { Toast("Ponha o mouse no lugar e aperte " + HkName(hkCapture)); };
            BT("btnSeqClear").Click += delegate { seq.Clear(); };
            BT("btnSeqUse").Click += delegate { RB("rbSeq").IsChecked = true; RB("tab0").IsChecked = true; };

            // macros
            BT("btnRec").Click += delegate { if (recording) StopRecording(); else StartRecording(); };
            F<ListBox>("lbMacros").AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnMacroButton));
            F<ListBox>("lbMacros").SelectionChanged += delegate
            {
                if (loading) return;
                var m = F<ListBox>("lbMacros").SelectedItem as MacroItem;
                if (m != null) { currentMacro = m.Name; UpdateVis(); }
            };
            TB("tbMacroName").TextChanged += delegate { TX("macroPlaceholder").Visibility = TB("tbMacroName").Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            BT("btnMacroRename").Click += delegate { RenameMacro(); };
            BT("btnMacroUse").Click += delegate
            {
                if (currentMacro.Length == 0) { Toast("Grave ou escolha uma macro primeiro"); return; }
                RB("rbMacro").IsChecked = true; RB("tab0").IsChecked = true;
            };

            // apps e perfis
            BT("btnAppsRefresh").Click += delegate { RefreshApps(); };
            F<ListBox>("lbApps").SelectionChanged += delegate
            {
                if (loading) return;
                var it = F<ListBox>("lbApps").SelectedItem as AppItem;
                if (it != null) SetTarget(it.Name, it.Label, it.Icon, true);
            };
            TB("tbProfName").TextChanged += delegate { TX("profPlaceholder").Visibility = TB("tbProfName").Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            BT("btnProfSave").Click += delegate { SaveProfile(); };
            F<ListBox>("lbProfiles").AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnProfileButton));

            // ajustes
            SW("swTop").Checked += delegate { win.Topmost = true; };
            SW("swTop").Unchecked += delegate { win.Topmost = false; };
            foreach (var n in new[] { "rbThemeSys", "rbThemeDark", "rbThemeLight" })
                RB(n).Checked += delegate
                {
                    themeMode = On("rbThemeDark") ? 1 : On("rbThemeLight") ? 2 : 0;
                    if (!loading) ApplyTheme();
                };
            BT("btnStatsReset").Click += delegate { totalClicks = 0; totalMs = 0; sessions = 0; UpdateStats(); };
            BT("btnAdmin").Click += delegate { RestartAsAdmin(); };
            BT("btnDiag").Click += delegate { CopyDiagnostics(); };
            BT("btnDataFolder").Click += delegate { try { Directory.CreateDirectory(Dir); Process.Start("explorer.exe", "\"" + Dir + "\""); } catch { } };
            BT("btnSite").Click += delegate { try { Process.Start(SiteUrl); } catch { } };
        }

        void ShowPage(int idx)
        {
            foreach (int i in new[] { 0, 1, 2, 3, 4 })
            {
                var p = F<ScrollViewer>("page" + i);
                if (p != null) p.Visibility = i == idx ? Visibility.Visible : Visibility.Collapsed;
            }
            if (idx == 2 && !loading) RefreshApps();
        }

        void UpdateVis()
        {
            if (win == null) return;
            bool macro = On("rbMacro");
            F<Grid>("rowKey").Visibility = On("rbKey") && !macro ? Visibility.Visible : Visibility.Collapsed;
            F<StackPanel>("rowFixed").Visibility = On("rbFixed") ? Visibility.Visible : Visibility.Collapsed;
            F<Grid>("rowSeqInfo").Visibility = On("rbSeq") ? Visibility.Visible : Visibility.Collapsed;
            F<Grid>("rowMacroInfo").Visibility = macro ? Visibility.Visible : Visibility.Collapsed;
            F<Grid>("rowShow").Visibility = On("rbFixed") || On("rbSeq") ? Visibility.Visible : Visibility.Collapsed;
            var card = F<Border>("cardAction");
            card.IsEnabled = !macro; card.Opacity = macro ? 0.4 : 1;
            ((FrameworkElement)F<Slider>("slCps").Parent).Visibility = macro ? Visibility.Collapsed : Visibility.Visible;
            TX("speedTitle").Text = macro ? "PAUSA ENTRE REPETIÇÕES" : "VELOCIDADE";
            TX("msLabel").Text = macro ? "Esperar" : "Intervalo exato";
            RB("rbAfterN").Content = macro ? "Repetições" : "Cliques";
            TB("tbStop").Visibility = On("rbNever") ? Visibility.Collapsed : Visibility.Visible;
            TX("stopUnit").Text = On("rbAfterT") ? "seg" : "";
            TX("seqInfo").Text = seq.Count == 0 ? "Nenhum ponto ainda" : seq.Count == 1 ? "1 ponto na sequência" : seq.Count + " pontos na sequência";
            TX("seqEmpty").Visibility = seq.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            TX("profEmpty").Visibility = profiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            TX("macroEmpty").Visibility = macros.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            var mi = macros.FirstOrDefault(m => m.Name == currentMacro);
            TX("macroInfo").Text = mi == null ? "Nenhuma macro escolhida" : mi.Name + "  ·  " + mi.Info;
            BT("btnKey").Content = KeyName(actionVk);
            BT("btnHkToggle").Content = HkName(hkToggle);
            BT("btnHkCapture").Content = HkName(hkCapture);
            BT("btnHkRecord").Content = HkName(hkRecord);
            BT("btnCapture").Content = "Capturar  ·  " + HkName(hkCapture);
            BT("btnSeqAdd").Content = "+ Ponto  ·  " + HkName(hkCapture);
            if (!recording) TX("recTitle").Text = "Gravar macro  ·  " + HkName(hkRecord);
            RefreshOverlay();
        }

        // ================= Tema =================
        static bool SystemIsDark()
        {
            try
            {
                var v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return v is int && (int)v == 0;
            }
            catch { return true; }
        }

        void OnSystemPrefs(object s, UserPreferenceChangedEventArgs e)
        {
            if (themeMode == 0) ui.BeginInvoke(new Action(ApplyTheme));
        }

        static SolidColorBrush Hex(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b;
        }

        void ApplyTheme()
        {
            bool dark = themeMode == 1 || (themeMode == 0 && SystemIsDark());
            darkNow = dark;
            foreach (var p in Palette) win.Resources[p[0]] = Hex(dark ? p[1] : p[2]);
            var glow = new RadialGradientBrush { Center = new Point(0.15, 0), GradientOrigin = new Point(0.15, 0), RadiusX = 0.9, RadiusY = 0.35 };
            glow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(dark ? "#2A7C5CFF" : "#1C7C5CFF"), 0));
            glow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#007C5CFF"), 1));
            glow.Freeze();
            win.Resources["TopGlow"] = glow;
            StyleTrayMenu();
        }

        // ================= Iniciar / parar =================
        void Toggle(bool fromHotkey)
        {
            if (running) { running = false; return; }
            if (On("rbHoldKey") && !fromHotkey)
            {
                Toast("Modo \"só enquanto segurar\": segure " + HkName(hkToggle));
                return;
            }
            Start(fromHotkey && On("rbHoldKey"));
        }

        void Start(bool holdAct)
        {
            if (running) return;
            if (recording) { Toast("Pare a gravação antes de iniciar"); return; }
            var j = BuildJob();
            if (j == null) return;
            j.HoldAct = holdAct;
            Interlocked.Exchange(ref clicks, 0);
            Interlocked.Exchange(ref runsDone, 0);
            hist.Clear();
            stopReason = null; lastElapsedMs = 0; clickStartTick = Environment.TickCount;
            lastWasMacro = j.Where == 3;
            running = true;
            phase = j.Countdown && !holdAct ? 1 : 2;
            if (IsOn("swSound")) Sfx.Start();
            BT("btnPower").Tag = "run";
            worker = new Thread(() => Run(j)) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "Pulso" };
            worker.Start();
            ShowHud(true);
        }

        Job BuildJob()
        {
            var j = new Job();
            j.Ms = IntervalMs();
            j.Action = On("rbRight") ? 1 : On("rbMid") ? 2 : On("rbKey") ? 3 : 0;
            j.Vk = actionVk;
            j.Type = On("rbDouble") ? 1 : On("rbHoldBtn") ? 2 : 0;
            j.Where = On("rbFixed") ? 1 : On("rbSeq") ? 2 : On("rbMacro") ? 3 : 0;
            j.FX = ParseInt(TB("tbX").Text, 0);
            j.FY = ParseInt(TB("tbY").Text, 0);
            j.Seq = seq.Select(p => new[] { p.X, p.Y, p.Btn, p.Delay }).ToList();
            j.SeqLoop = IsOn("swSeqLoop");
            j.Stop = On("rbAfterN") ? 1 : On("rbAfterT") ? 2 : 0;
            j.StopVal = Math.Max(1, ParseInt(TB("tbStop").Text, 100));
            j.Target = target;
            j.MouseStop = IsOn("swMouseStop");
            j.Countdown = IsOn("swCountdown");
            j.HoldVk = hkToggle.Vk;
            j.Speed = On("rbSp05") ? 0.5 : On("rbSp2") ? 2 : On("rbSp4") ? 4 : 1;
            if (j.Where == 2 && j.Seq.Count == 0)
            {
                Toast("Adicione pontos na aba Sequência primeiro");
                RB("tab1").IsChecked = true;
                return null;
            }
            if (j.Where == 3)
            {
                j.Macro = currentMacro.Length > 0 ? LoadMacro(currentMacro) : null;
                if (j.Macro == null || j.Macro.Count == 0)
                {
                    Toast("Grave ou escolha uma macro na aba Macros");
                    RB("tab4").IsChecked = true;
                    return null;
                }
            }
            return j;
        }

        void Run(Job j)
        {
            Native.timeBeginPeriod(1);
            var c = new RunCtx { J = j };
            try
            {
                if (phase == 1)
                {
                    for (int n = 3; n > 0 && running; n--)
                    {
                        countdown = n;
                        for (int t = 0; t < 20 && running; t++) Thread.Sleep(50);
                    }
                    if (!running) return;
                }
                clickStartTick = Environment.TickCount;
                c.Sw = Stopwatch.StartNew();
                if (j.Where == 3) RunMacro(c); else RunClicker(c);
            }
            catch (Exception ex) { stopReason = "Erro: " + ex.Message; Log(ex); }
            finally
            {
                ReleaseAll(c);
                Native.timeEndPeriod(1);
                lastElapsedMs = Environment.TickCount - clickStartTick;
                running = false;
                phase = 0;
                curIndex = -1;
                try { ui.BeginInvoke(new Action(OnStopped)); } catch { }
            }
        }

        bool ShouldStop(RunCtx c)
        {
            if (!running) return true;
            if (c.J.HoldAct && !Input.IsHeld(c.J.HoldVk)) return true;
            if (c.J.Stop == 2 && c.Sw.ElapsedMilliseconds >= c.J.StopVal * 1000) { stopReason = "Tempo concluído"; return true; }
            return false;
        }

        // Espera o app certo estar na frente. false = parar.
        bool Gate(RunCtx c)
        {
            while (true)
            {
                if (ShouldStop(c)) return false;
                IntPtr fg = Native.GetForegroundWindow();
                if (fg != c.LastH)
                {
                    c.LastH = fg;
                    c.State = Classify(fg, c.J.Target);
                    c.Elev = c.State == 0 && !SelfElevated && Native.IsElevatedWindow(fg);
                }
                if (c.State == 0) { phase = c.Elev ? 5 : 2; return true; }
                phase = c.State == 1 ? 4 : 3;
                ReleaseAll(c);
                c.HaveExpect = false;
                c.Paused = true;
                Thread.Sleep(30);
            }
        }

        bool MouseMoved(RunCtx c)
        {
            if (!c.J.MouseStop || !c.HaveExpect) return false;
            Native.POINT p; Native.GetCursorPos(out p);
            if (Math.Abs(p.X - c.Expect.X) > 24 || Math.Abs(p.Y - c.Expect.Y) > 24)
            {
                stopReason = "Parado: você mexeu o mouse";
                return true;
            }
            return false;
        }

        void Mark(RunCtx c) { Native.GetCursorPos(out c.Expect); c.HaveExpect = true; }

        bool WaitUntil(RunCtx c, long ticks)
        {
            double freq = Stopwatch.Frequency;
            while (true)
            {
                if (ShouldStop(c)) return false;
                long remain = ticks - c.Sw.ElapsedTicks;
                if (remain <= 0) return true;
                double ms = remain * 1000.0 / freq;
                if (ms > 2) Thread.Sleep((int)Math.Min(ms - 1, 15)); else Thread.SpinWait(40);
            }
        }

        static void ReleaseAll(RunCtx c)
        {
            foreach (var p in c.Pressed) Input.Press(p[0], p[1], false);
            c.Pressed.Clear();
        }

        void RunClicker(RunCtx c)
        {
            var j = c.J;
            double freq = Stopwatch.Frequency;
            long next = c.Sw.ElapsedTicks;
            int idx = 0;
            bool held = false;
            while (true)
            {
                c.Paused = false;
                if (!Gate(c)) return;
                if (c.Paused) { next = c.Sw.ElapsedTicks; held = false; }
                if (MouseMoved(c)) return;

                int action = j.Action, waitMs = j.Ms;
                if (j.Where == 1) Native.SetCursorPos(j.FX, j.FY);
                else if (j.Where == 2)
                {
                    var pt = j.Seq[idx];
                    curIndex = idx;
                    Native.SetCursorPos(pt[0], pt[1]);
                    if (action < 3) action = pt[2];
                    if (pt[3] > 0) waitMs = pt[3];
                }

                if (j.Type == 2) // manter pressionado
                {
                    if (!held)
                    {
                        Input.Press(action, j.Vk, true);
                        c.Pressed.Add(new[] { action, j.Vk });
                        held = true;
                        Interlocked.Increment(ref clicks);
                        Mark(c);
                    }
                    if (!WaitUntil(c, c.Sw.ElapsedTicks + (long)(15 * freq / 1000))) return;
                    continue;
                }

                Input.Tap(action, j.Vk, j.Type == 1);
                long n = Interlocked.Increment(ref clicks);
                Mark(c);
                if (j.Stop == 1 && n >= j.StopVal) { stopReason = "Pronto: " + n.ToString("N0") + " cliques"; return; }

                if (j.Where == 2 && ++idx >= j.Seq.Count)
                {
                    if (!j.SeqLoop) { stopReason = "Sequência concluída"; return; }
                    idx = 0;
                }

                long step = (long)(waitMs * freq / 1000.0);
                next += step;
                long now = c.Sw.ElapsedTicks;
                if (next < now - step) next = now;
                if (!WaitUntil(c, next)) return;
            }
        }

        void RunMacro(RunCtx c)
        {
            var j = c.J;
            var ev = j.Macro;
            double freq = Stopwatch.Frequency;
            long runs = 0;
            while (true)
            {
                long t = c.Sw.ElapsedTicks;
                for (int i = 0; i < ev.Count; i++)
                {
                    var e = ev[i];
                    t += (long)(e.Delay / j.Speed * freq / 1000.0);
                    if (!WaitUntil(c, t)) return;
                    c.Paused = false;
                    if (!Gate(c)) return;
                    if (c.Paused) t = c.Sw.ElapsedTicks;
                    if (MouseMoved(c)) return;
                    switch (e.Kind)
                    {
                        case 1: Native.SetCursorPos(e.A, e.B); break;
                        case 2:
                            Native.SetCursorPos(e.B, e.C); Input.Press(e.A, 0, true);
                            c.Pressed.Add(new[] { e.A, 0 }); Interlocked.Increment(ref clicks); break;
                        case 3:
                            Native.SetCursorPos(e.B, e.C); Input.Press(e.A, 0, false);
                            c.Pressed.RemoveAll(p => p[0] == e.A && p[1] == 0); break;
                        case 4: Native.SetCursorPos(e.B, e.C); Input.Wheel(e.A); break;
                        case 5:
                            Input.Press(3, e.A, true);
                            c.Pressed.Add(new[] { 3, e.A }); Interlocked.Increment(ref clicks); break;
                        case 6:
                            Input.Press(3, e.A, false);
                            c.Pressed.RemoveAll(p => p[0] == 3 && p[1] == e.A); break;
                    }
                    Mark(c);
                }
                ReleaseAll(c);
                runs++;
                Interlocked.Exchange(ref runsDone, runs);
                if (j.Stop == 1 && runs >= j.StopVal) { stopReason = "Pronto: macro repetida " + runs + "x"; return; }
                if (!WaitUntil(c, c.Sw.ElapsedTicks + (long)(j.Ms * freq / 1000.0))) return;
            }
        }

        // 0 pode clicar, 1 o Pulso está em foco, 2 outro app (fora do alvo)
        int Classify(IntPtr fg, string tgt)
        {
            if (fg == hwnd) return 1;
            if (string.IsNullOrEmpty(tgt)) return 0;
            return string.Equals(Native.ProcessNameOf(fg), tgt, StringComparison.OrdinalIgnoreCase) ? 0 : 2;
        }

        void OnStopped()
        {
            long c = Interlocked.Read(ref clicks);
            totalClicks += c; totalMs += Math.Max(0, lastElapsedMs); sessions++;
            UpdateStats();
            if (IsOn("swSound")) Sfx.Stop();
            BT("btnPower").Tag = "idle";
            ShowHud(false);
            Toast(stopReason ?? "Parado");
            RefreshOverlay();
            SaveConfig();
        }

        // ================= Gravação de macro =================
        static bool IsModifier(int vk)
        {
            return vk == 0x10 || vk == 0x11 || vk == 0x12 || (vk >= 0xA0 && vk <= 0xA5) || vk == 0x5B || vk == 0x5C;
        }

        void StartRecording()
        {
            if (recording) return;
            if (running) { Toast("Pare o clicker antes de gravar"); return; }
            recEvents = new List<MacroEvent>();
            recKeysDown.Clear(); recBtnDown = new bool[3]; recBtnIgnored = new bool[3];
            recLastTime = 0; recLastMove = 0;
            recMoves = IsOn("swRecMoves");
            Native.GetWindowRect(hwnd, out ownRect);
            mouseProc = MouseHook; keyProc = KeyHook;
            IntPtr mod = Native.GetModuleHandle(null);
            hMouse = Native.SetWindowsHookEx(14, mouseProc, mod, 0);
            hKey = Native.SetWindowsHookEx(13, keyProc, mod, 0);
            if (hMouse == IntPtr.Zero || hKey == IntPtr.Zero)
            {
                Unhook();
                Toast("O Windows não deixou gravar agora. Tente de novo.");
                return;
            }
            recording = true;
            recStartTick = Environment.TickCount;
            BT("btnRec").Tag = "rec";
            if (IsOn("swSound")) Sfx.Start();
            ShowHud(true);
        }

        void Unhook()
        {
            if (hMouse != IntPtr.Zero) { Native.UnhookWindowsHookEx(hMouse); hMouse = IntPtr.Zero; }
            if (hKey != IntPtr.Zero) { Native.UnhookWindowsHookEx(hKey); hKey = IntPtr.Zero; }
        }

        void StopRecording()
        {
            if (!recording) return;
            recording = false;
            Unhook();
            BT("btnRec").Tag = "idle";
            ShowHud(false);
            if (IsOn("swSound")) Sfx.Stop();

            var ev = recEvents;
            // tira o que sobrou do atalho de parar (modificadores e movimentos até o Pulso)
            while (ev.Count > 0)
            {
                var last = ev[ev.Count - 1];
                if (last.Kind == 1) { ev.RemoveAt(ev.Count - 1); continue; }
                if (last.Kind == 5 && IsModifier(last.A)) { recKeysDown.Remove(last.A); ev.RemoveAt(ev.Count - 1); continue; }
                break;
            }
            // solta tudo que ficou apertado
            foreach (var vk in recKeysDown) ev.Add(new MacroEvent { Kind = 6, A = vk });
            Native.POINT p; Native.GetCursorPos(out p);
            for (int b = 0; b < 3; b++) if (recBtnDown[b]) ev.Add(new MacroEvent { Kind = 3, A = b, B = p.X, C = p.Y });

            if (!ev.Any(e => e.Kind == 2 || e.Kind == 4 || e.Kind == 5))
            {
                Toast("Nada gravado: faça cliques ou aperte teclas durante a gravação");
                UpdateVis();
                return;
            }
            ev[0].Delay = 0;
            string name = NextMacroName();
            SaveMacro(name, ev);
            currentMacro = name;
            RefreshMacros();
            UpdateVis();
            Toast("Macro \"" + name + "\" salva");
            RB("tab4").IsChecked = true;
        }

        void AddEv(uint time, int kind, int a, int b, int c)
        {
            int delay = recEvents.Count == 0 ? 0 : (int)Math.Max(0, (long)time - recLastTime);
            recLastTime = time;
            recEvents.Add(new MacroEvent { Delay = delay, Kind = kind, A = a, B = b, C = c });
        }

        bool IsHotkeyVk(int vk) { return vk == hkToggle.Vk || vk == hkCapture.Vk || vk == hkRecord.Vk; }

        IntPtr MouseHook(int code, IntPtr wp, IntPtr lp)
        {
            if (code >= 0 && recording)
            {
                try
                {
                    var s = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lp, typeof(Native.MSLLHOOKSTRUCT));
                    int msg = wp.ToInt32(), x = s.pt.X, y = s.pt.Y;
                    bool inOwn = x >= ownRect.Left && x < ownRect.Right && y >= ownRect.Top && y < ownRect.Bottom && win.IsVisible;
                    int b = msg == 0x201 || msg == 0x202 ? 0 : msg == 0x204 || msg == 0x205 ? 1 : 2;
                    switch (msg)
                    {
                        case 0x200:
                            if (recMoves && s.time - recLastMove >= 12) { recLastMove = s.time; AddEv(s.time, 1, x, y, 0); }
                            break;
                        case 0x201: case 0x204: case 0x207:
                            if (inOwn) { recBtnIgnored[b] = true; break; }
                            recBtnDown[b] = true; AddEv(s.time, 2, b, x, y);
                            break;
                        case 0x202: case 0x205: case 0x208:
                            if (recBtnIgnored[b]) { recBtnIgnored[b] = false; break; }
                            if (!recBtnDown[b]) break;
                            recBtnDown[b] = false; AddEv(s.time, 3, b, x, y);
                            break;
                        case 0x20A:
                            if (!inOwn) AddEv(s.time, 4, (short)(s.mouseData >> 16), x, y);
                            break;
                    }
                }
                catch { }
            }
            return Native.CallNextHookEx(IntPtr.Zero, code, wp, lp);
        }

        IntPtr KeyHook(int code, IntPtr wp, IntPtr lp)
        {
            if (code >= 0 && recording)
            {
                try
                {
                    var s = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lp, typeof(Native.KBDLLHOOKSTRUCT));
                    int msg = wp.ToInt32(), vk = (int)s.vkCode;
                    if (!IsHotkeyVk(vk))
                    {
                        if (msg == 0x100 || msg == 0x104) { if (recKeysDown.Add(vk)) AddEv(s.time, 5, vk, 0, 0); }
                        else if (msg == 0x101 || msg == 0x105) { if (recKeysDown.Remove(vk)) AddEv(s.time, 6, vk, 0, 0); }
                    }
                }
                catch { }
            }
            return Native.CallNextHookEx(IntPtr.Zero, code, wp, lp);
        }

        // ================= Macros: arquivos =================
        static string MacroPath(string name) { return System.IO.Path.Combine(MacroDir, name + ".txt"); }

        string NextMacroName()
        {
            for (int i = 1; ; i++)
            {
                string n = "Macro " + i;
                if (!File.Exists(MacroPath(n))) return n;
            }
        }

        static void SaveMacro(string name, List<MacroEvent> ev)
        {
            Directory.CreateDirectory(MacroDir);
            var lines = new List<string> { "# Pulso macro v1" };
            lines.AddRange(ev.Select(e => e.Delay + " " + e.Kind + " " + e.A + " " + e.B + " " + e.C));
            File.WriteAllLines(MacroPath(name), lines, new UTF8Encoding(false));
        }

        static List<MacroEvent> LoadMacro(string name)
        {
            try
            {
                var list = new List<MacroEvent>();
                foreach (var line in File.ReadAllLines(MacroPath(name)))
                {
                    if (line.StartsWith("#")) continue;
                    var f = line.Split(' ');
                    if (f.Length < 5) continue;
                    list.Add(new MacroEvent { Delay = int.Parse(f[0]), Kind = int.Parse(f[1]), A = int.Parse(f[2]), B = int.Parse(f[3]), C = int.Parse(f[4]) });
                }
                return list;
            }
            catch { return null; }
        }

        void RefreshMacros()
        {
            macros = new List<MacroItem>();
            try
            {
                if (Directory.Exists(MacroDir))
                    foreach (var f in Directory.GetFiles(MacroDir, "*.txt").OrderBy(x => x))
                    {
                        string name = System.IO.Path.GetFileNameWithoutExtension(f);
                        var ev = LoadMacro(name) ?? new List<MacroEvent>();
                        int acts = ev.Count(e => e.Kind == 2 || e.Kind == 4 || e.Kind == 5);
                        double secs = ev.Sum(e => (double)e.Delay) / 1000.0;
                        macros.Add(new MacroItem { Name = name, Info = acts + (acts == 1 ? " ação" : " ações") + "  ·  " + secs.ToString("0.0", CultureInfo.CurrentCulture) + " s" });
                    }
            }
            catch { }
            loading = true;
            var lb = F<ListBox>("lbMacros");
            lb.ItemsSource = macros;
            lb.SelectedItem = macros.FirstOrDefault(m => m.Name == currentMacro);
            loading = false;
            UpdateVis();
        }

        void OnMacroButton(object s, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            if (b == null) return;
            var m = b.DataContext as MacroItem;
            if (m == null) return;
            if ((string)b.Tag == "use")
            {
                currentMacro = m.Name;
                RB("rbMacro").IsChecked = true;
                RB("tab0").IsChecked = true;
                UpdateVis();
                Toast("Macro \"" + m.Name + "\" pronta: aperte " + HkName(hkToggle));
            }
            else if ((string)b.Tag == "del")
            {
                try { File.Delete(MacroPath(m.Name)); } catch { }
                if (currentMacro == m.Name) currentMacro = "";
                RefreshMacros();
                Toast("Macro \"" + m.Name + "\" apagada");
            }
        }

        void RenameMacro()
        {
            var m = F<ListBox>("lbMacros").SelectedItem as MacroItem;
            string name = CleanName(TB("tbMacroName").Text);
            if (m == null) { Toast("Selecione uma macro na lista"); return; }
            if (name.Length == 0) { Toast("Digite o novo nome"); return; }
            if (File.Exists(MacroPath(name))) { Toast("Já existe uma macro com esse nome"); return; }
            try { File.Move(MacroPath(m.Name), MacroPath(name)); } catch { Toast("Não deu para renomear"); return; }
            if (currentMacro == m.Name) currentMacro = name;
            TB("tbMacroName").Text = "";
            RefreshMacros();
            Toast("Macro renomeada para \"" + name + "\"");
        }

        static string CleanName(string s)
        {
            s = (s ?? "").Trim();
            foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(ch.ToString(), "");
            return s;
        }

        // ================= Atalhos globais =================
        IntPtr WndProc(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled)
        {
            if (msg == 0x0312)
            {
                handled = true;
                int id = wp.ToInt32();
                if (id == 1)
                {
                    if (On("rbHoldKey")) { if (!running) Start(true); }
                    else Toggle(true);
                }
                else if (id == 2) CapturePoint();
                else if (id == 3) { if (recording) StopRecording(); else StartRecording(); }
            }
            return IntPtr.Zero;
        }

        void RegisterHotkeys(bool on)
        {
            if (hwnd == IntPtr.Zero) return;
            for (int i = 1; i <= 3; i++) Native.UnregisterHotKey(hwnd, i);
            if (!on) return;
            var keys = new[] { hkToggle, hkCapture, hkRecord };
            for (int i = 0; i < 3; i++)
                if (!Native.RegisterHotKey(hwnd, i + 1, (uint)(keys[i].Mods | 0x4000), (uint)keys[i].Vk))
                    Toast("O atalho " + HkName(keys[i]) + " já está em uso por outro programa. Troque em Ajustes.");
        }

        void CapturePoint()
        {
            if (running || recording) return;
            Native.POINT p; Native.GetCursorPos(out p);
            if (On("rbSeq") || RB("tab1").IsChecked == true)
            {
                seq.Add(new SeqPoint { X = p.X, Y = p.Y, Btn = 0, Delay = 0 });
                Toast("Ponto " + seq.Count + " adicionado (" + p.X + ", " + p.Y + ")");
            }
            else
            {
                TB("tbX").Text = p.X.ToString(); TB("tbY").Text = p.Y.ToString();
                RB("rbFixed").IsChecked = true;
                Toast("Ponto fixo: " + p.X + ", " + p.Y);
            }
            if (IsOn("swSound")) Sfx.Tick();
        }

        void BeginCapture(int mode, Button b)
        {
            if (running || recording) return;
            captureMode = mode;
            RegisterHotkeys(false);
            b.Content = "Aperte uma tecla…";
            Keyboard.Focus(b);
        }

        void OnPreviewKey(object s, KeyEventArgs e)
        {
            if (captureMode == 0) return;
            e.Handled = true;
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k == Key.Escape) { EndCapture(); return; }
            bool isMod = k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftAlt || k == Key.RightAlt ||
                         k == Key.LeftShift || k == Key.RightShift || k == Key.LWin || k == Key.RWin;
            if (captureMode != 1 && isMod) return;
            int vk = KeyInterop.VirtualKeyFromKey(k);
            if (vk == 0) return;
            if (captureMode == 1) actionVk = vk;
            else
            {
                int mods = 0; var m = Keyboard.Modifiers;
                if ((m & ModifierKeys.Alt) != 0) mods |= 1;
                if ((m & ModifierKeys.Control) != 0) mods |= 2;
                if ((m & ModifierKeys.Shift) != 0) mods |= 4;
                var hk = new Hotkey(mods, vk);
                if (captureMode == 2) hkToggle = hk; else if (captureMode == 3) hkCapture = hk; else hkRecord = hk;
            }
            EndCapture();
        }

        void EndCapture()
        {
            captureMode = 0;
            RegisterHotkeys(true);
            UpdateVis();
            SaveConfig();
        }

        // ================= Atualização visual (10x por segundo) =================
        void OnTick()
        {
            tickCount++;
            long c = Interlocked.Read(ref clicks);
            int now = Environment.TickCount;
            double cps = 0;
            if (running && (phase == 2 || phase == 5))
            {
                hist.Add(new KeyValuePair<int, long>(now, c));
                while (hist.Count > 2 && now - hist[1].Key >= 1000) hist.RemoveAt(0);
                int span = now - hist[0].Key;
                if (span >= 300) cps = (c - hist[0].Value) * 1000.0 / span;
            }
            else hist.Clear();

            if (tickCount % 2 == 0)
            {
                samples.Add(cps); samples.RemoveAt(0);
                DrawSpark();
            }
            if (tickCount % 10 == 0)
            {
                if (overlay != null && overlay.Visible) Native.KeepOnTop(overlay.Handle);
                if (hud != null && hud.IsVisible) Native.KeepOnTop(new WindowInteropHelper(hud).Handle);
            }

            int elapsed = running ? (phase == 1 ? 0 : now - clickStartTick) : lastElapsedMs;
            string cpsText = cps < 10 && cps > 0 ? cps.ToString("0.#", CultureInfo.CurrentCulture) : Math.Round(cps).ToString("N0");
            TX("cpsBig").Text = cpsText;
            if (lastWasMacro)
            {
                long r = Interlocked.Read(ref runsDone);
                TX("subStats").Text = c.ToString("N0") + " ações  ·  " + r + (r == 1 ? " repetição" : " repetições") + "  ·  " + FmtTime(elapsed);
            }
            else TX("subStats").Text = c.ToString("N0") + (c == 1 ? " clique" : " cliques") + "  ·  " + FmtTime(elapsed);

            string text; Color dot;
            int ph = phase;
            if (recording)
            {
                int n = recEvents == null ? 0 : recEvents.Count(e => e.Kind == 2 || e.Kind == 4 || e.Kind == 5);
                text = "Gravando macro  ·  " + FmtTime(now - recStartTick) + "  ·  " + n + " ações";
                dot = Color.FromRgb(244, 63, 94);
                TX("recTitle").Text = "Gravando…  " + FmtTime(now - recStartTick) + "  ·  aperte " + HkName(hkRecord) + " para parar";
            }
            else if (toast != null && DateTime.Now < toastUntil && ph != 1) { text = toast; dot = Color.FromRgb(124, 92, 255); }
            else if (!running) { text = "Pronto  ·  " + (On("rbHoldKey") ? "segure " : "aperte ") + HkName(hkToggle); dot = Color.FromRgb(91, 91, 114); }
            else if (ph == 1) { text = "Começando em " + countdown + "…"; dot = Color.FromRgb(250, 204, 21); }
            else if (ph == 3) { text = "Pausado: " + (targetLabel.Length > 0 ? targetLabel : target) + " não está na frente"; dot = Color.FromRgb(250, 204, 21); }
            else if (ph == 4) { text = "Pausado: troque para a janela que quer clicar"; dot = Color.FromRgb(250, 204, 21); }
            else if (ph == 5) { text = "Clicando · app em modo admin? Veja Ajustes"; dot = Color.FromRgb(245, 158, 11); }
            else { text = lastWasMacro ? "Tocando macro" : "Clicando"; dot = Color.FromRgb(52, 211, 153); }
            TX("chipText").Text = text;
            F<Shapes.Ellipse>("chipDot").Fill = new SolidColorBrush(dot);

            if (hud != null && hud.IsVisible)
            {
                hudDot.Fill = new SolidColorBrush(dot);
                hudState.Text = recording ? "gravando " + FmtTime(now - recStartTick) : ph == 1 ? "em " + countdown + "…" : ph == 3 || ph == 4 ? "pausado" : lastWasMacro ? "macro" : "clicando";
                hudCps.Text = recording ? "" : cpsText + " CPS";
                hudCount.Text = recording ? "" : c.ToString("N0");
            }

            int ci = curIndex;
            if (ci != lastOverlayIndex && !lastWasMacro) { lastOverlayIndex = ci; RefreshOverlay(); }

            if (!running && !recording && tickCount % 5 == 0) AutoProfile();
        }

        void DrawSpark()
        {
            var cv = F<Canvas>("spark");
            double w = cv.ActualWidth, h = cv.ActualHeight;
            if (w <= 0 || h <= 0) return;
            double max = Math.Max(5, samples.Max() * 1.15);
            var line = new PointCollection(samples.Count);
            for (int i = 0; i < samples.Count; i++)
                line.Add(new Point(i * w / (samples.Count - 1), h - samples[i] / max * h));
            var fill = new PointCollection(line);
            fill.Add(new Point(w, h)); fill.Add(new Point(0, h));
            F<Shapes.Polyline>("sparkLine").Points = line;
            F<Shapes.Polygon>("sparkFill").Points = fill;
        }

        void Toast(string msg) { toast = msg; toastUntil = DateTime.Now.AddSeconds(3.5); }

        // ================= Mini painel flutuante =================
        void ShowHud(bool show)
        {
            if (!show || !IsOn("swHud")) { if (hud != null) hud.Hide(); return; }
            if (hud == null)
            {
                hud = new Window
                {
                    WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                    Topmost = true, ShowInTaskbar = false, ShowActivated = false, ResizeMode = ResizeMode.NoResize,
                    SizeToContent = SizeToContent.WidthAndHeight, Focusable = false
                };
                hud.SourceInitialized += delegate { Native.MakeOverlay(hud); };
                var panel = new StackPanel { Orientation = Orientation.Horizontal };
                hudDot = new Shapes.Ellipse { Width = 8, Height = 8, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
                var logo = new Image { Source = logoSrc, Width = 16, Height = 16, Margin = new Thickness(0, 0, 8, 0) };
                var name = new TextBlock { Text = "Pulso", FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 10, 0) };
                hudState = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 190)), Margin = new Thickness(0, 0, 12, 0) };
                hudCps = new TextBlock { Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 12, 0) };
                hudCount = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 190)) };
                panel.Children.Add(hudDot); panel.Children.Add(logo); panel.Children.Add(name);
                panel.Children.Add(hudState); panel.Children.Add(hudCps); panel.Children.Add(hudCount);
                var border = new Border
                {
                    Child = panel, CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 7, 16, 7), Margin = new Thickness(10),
                    Background = new SolidColorBrush(Color.FromArgb(235, 16, 16, 24)),
                    BorderBrush = (Brush)win.FindResource("GradH"), BorderThickness = new Thickness(1.2)
                };
                border.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 14, ShadowDepth = 0, Opacity = 0.5 };
                hud.Content = border;
                hud.FontFamily = win.FontFamily; hud.FontSize = 12.5;
                hud.SizeChanged += delegate
                {
                    var wa = SystemParameters.WorkArea;
                    hud.Left = wa.Left + (wa.Width - hud.ActualWidth) / 2;
                    hud.Top = wa.Top + 4;
                };
            }
            hud.Show();
        }

        // ================= Marcadores na tela =================
        void RefreshOverlay()
        {
            if (win == null || !win.IsLoaded) return;
            bool fixedMode = On("rbFixed"), seqMode = On("rbSeq");
            bool want = IsOn("swShow") && (fixedMode || (seqMode && seq.Count > 0));
            if (!want) { if (overlay != null && overlay.Visible) overlay.Hide(); return; }
            if (overlay == null) overlay = new MarkerOverlay();
            var list = new List<Marker>();
            if (fixedMode)
                list.Add(new Marker { X = ParseInt(TB("tbX").Text, 0), Y = ParseInt(TB("tbY").Text, 0), Label = "", Active = running });
            else
                for (int i = 0; i < seq.Count; i++)
                    list.Add(new Marker { X = seq[i].X, Y = seq[i].Y, Label = (i + 1).ToString(), Active = running && i == curIndex });
            try { overlay.Render(list, seqMode); } catch (Exception ex) { Log(ex); }
        }

        // ================= Sequência =================
        void Renumber() { for (int i = 0; i < seq.Count; i++) seq[i].Num = i + 1; }

        void OnSeqButton(object s, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            if (b == null) return;
            var p = b.DataContext as SeqPoint;
            if (p == null) return;
            if ((string)b.Tag == "btn") p.Btn = (p.Btn + 1) % 3;
            else if ((string)b.Tag == "del") seq.Remove(p);
        }

        // ================= Apps =================
        void RefreshApps()
        {
            var list = new List<AppItem>();
            list.Add(new AppItem { Name = "", Label = "Qualquer app", Title = "Clica em qualquer janela que estiver na frente", Icon = logoSrc });
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int me = Process.GetCurrentProcess().Id;
            var found = new List<AppItem>();
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id == me || p.MainWindowHandle == IntPtr.Zero || string.IsNullOrEmpty(p.MainWindowTitle) ||
                        p.ProcessName == "ApplicationFrameHost" || p.ProcessName == "TextInputHost") continue;
                    if (!seen.Add(p.ProcessName)) continue;
                    string path = Native.ProcessPath((uint)p.Id);
                    string label = p.ProcessName;
                    try { if (path != null) { var d = FileVersionInfo.GetVersionInfo(path).FileDescription; if (!string.IsNullOrWhiteSpace(d)) label = d.Trim(); } } catch { }
                    found.Add(new AppItem { Name = p.ProcessName, Label = label, Title = p.ProcessName + ".exe  ·  " + p.MainWindowTitle, Icon = IconFor(path) });
                }
                catch { }
                finally { p.Dispose(); }
            }
            list.AddRange(found.OrderBy(a => a.Label, StringComparer.CurrentCultureIgnoreCase));
            if (target.Length > 0 && !seen.Contains(target))
                list.Insert(1, new AppItem { Name = target, Label = targetLabel.Length > 0 ? targetLabel : target, Title = target + ".exe  ·  fechado agora", Icon = targetIconSrc });

            loading = true;
            var lb = F<ListBox>("lbApps");
            lb.ItemsSource = list;
            lb.SelectedItem = list.FirstOrDefault(a => string.Equals(a.Name, target, StringComparison.OrdinalIgnoreCase));
            loading = false;
            var sel = lb.SelectedItem as AppItem;
            if (sel != null) SetTarget(sel.Name, sel.Label, sel.Icon, false);
        }

        static ImageSource IconFor(string path)
        {
            if (path == null) return null;
            try
            {
                using (var ic = SD.Icon.ExtractAssociatedIcon(path))
                {
                    var src = Imaging.CreateBitmapSourceFromHIcon(ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    src.Freeze();
                    return src;
                }
            }
            catch { return null; }
        }

        void SetTarget(string name, string label, ImageSource icon, bool announce)
        {
            bool changed = !string.Equals(target, name, StringComparison.OrdinalIgnoreCase);
            target = name ?? ""; targetLabel = target.Length == 0 ? "" : (label ?? target); targetIconSrc = icon;
            TX("targetText").Text = target.Length == 0 ? "Qualquer app" : targetLabel;
            F<Image>("targetIcon").Source = target.Length == 0 ? logoSrc : icon;
            if (changed && announce) Toast(target.Length == 0 ? "Clicando em qualquer app" : "Só vai clicar em " + targetLabel);
        }

        // ================= Perfis =================
        Dictionary<string, string> Capture()
        {
            var d = new Dictionary<string, string>();
            d["ms"] = IntervalMs().ToString();
            d["act"] = (On("rbRight") ? 1 : On("rbMid") ? 2 : On("rbKey") ? 3 : 0).ToString();
            d["key"] = actionVk.ToString();
            d["type"] = (On("rbDouble") ? 1 : On("rbHoldBtn") ? 2 : 0).ToString();
            d["actv"] = On("rbHoldKey") ? "1" : "0";
            d["where"] = (On("rbFixed") ? 1 : On("rbSeq") ? 2 : On("rbMacro") ? 3 : 0).ToString();
            d["fx"] = ParseInt(TB("tbX").Text, 0).ToString();
            d["fy"] = ParseInt(TB("tbY").Text, 0).ToString();
            d["seq"] = string.Join(";", seq.Select(p => p.X + "," + p.Y + "," + p.Btn + "," + p.Delay));
            d["loop"] = B("swSeqLoop");
            d["stop"] = (On("rbAfterN") ? 1 : On("rbAfterT") ? 2 : 0).ToString();
            d["stopv"] = ParseInt(TB("tbStop").Text, 100).ToString();
            d["target"] = target;
            d["targetLabel"] = targetLabel;
            d["show"] = B("swShow");
            d["macro"] = currentMacro;
            d["speed"] = On("rbSp05") ? "0.5" : On("rbSp2") ? "2" : On("rbSp4") ? "4" : "1";
            return d;
        }

        void Apply(Dictionary<string, string> d)
        {
            string v;
            if (d.TryGetValue("ms", out v)) TB("tbMs").Text = v;
            if (d.TryGetValue("act", out v)) RB(new[] { "rbLeft", "rbRight", "rbMid", "rbKey" }[Clamp(v, 0, 3)]).IsChecked = true;
            if (d.TryGetValue("key", out v)) actionVk = ParseInt(v, 0x20);
            if (d.TryGetValue("type", out v)) RB(new[] { "rbSingle", "rbDouble", "rbHoldBtn" }[Clamp(v, 0, 2)]).IsChecked = true;
            if (d.TryGetValue("actv", out v)) RB(v == "1" ? "rbHoldKey" : "rbToggle").IsChecked = true;
            if (d.TryGetValue("fx", out v)) TB("tbX").Text = v;
            if (d.TryGetValue("fy", out v)) TB("tbY").Text = v;
            if (d.TryGetValue("seq", out v))
            {
                seq.Clear();
                foreach (var part in v.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var f = part.Split(',');
                    if (f.Length < 4) continue;
                    seq.Add(new SeqPoint { X = ParseInt(f[0], 0), Y = ParseInt(f[1], 0), Btn = ParseInt(f[2], 0) % 3, Delay = ParseInt(f[3], 0) });
                }
            }
            if (d.TryGetValue("macro", out v)) currentMacro = v;
            if (d.TryGetValue("speed", out v)) RB(v == "0.5" ? "rbSp05" : v == "2" ? "rbSp2" : v == "4" ? "rbSp4" : "rbSp1").IsChecked = true;
            if (d.TryGetValue("where", out v)) RB(new[] { "rbCursor", "rbFixed", "rbSeq", "rbMacro" }[Clamp(v, 0, 3)]).IsChecked = true;
            if (d.TryGetValue("loop", out v)) SW("swSeqLoop").IsChecked = v == "1";
            if (d.TryGetValue("stop", out v)) RB(new[] { "rbNever", "rbAfterN", "rbAfterT" }[Clamp(v, 0, 2)]).IsChecked = true;
            if (d.TryGetValue("stopv", out v)) TB("tbStop").Text = v;
            if (d.TryGetValue("show", out v)) SW("swShow").IsChecked = v == "1";
            if (d.TryGetValue("target", out v))
            {
                string label; d.TryGetValue("targetLabel", out label);
                SetTarget(v, string.IsNullOrEmpty(label) ? v : label, null, false);
            }
            UpdateVis();
        }

        void RefreshProfiles()
        {
            profiles = new List<ProfileItem>();
            try
            {
                if (Directory.Exists(ProfDir))
                    foreach (var f in Directory.GetFiles(ProfDir, "*.txt").OrderBy(x => x))
                    {
                        var d = ReadKv(f);
                        string tgt, tl, ms, wh; d.TryGetValue("target", out tgt); d.TryGetValue("targetLabel", out tl); d.TryGetValue("ms", out ms); d.TryGetValue("where", out wh);
                        double cps = 1000.0 / Math.Max(1, ParseInt(ms, 100));
                        string mode = wh == "3" ? "macro" : wh == "2" ? "sequência" : wh == "1" ? "ponto fixo" : Fmt(cps) + " CPS";
                        profiles.Add(new ProfileItem
                        {
                            Name = System.IO.Path.GetFileNameWithoutExtension(f), Data = d, Target = tgt ?? "",
                            Info = (string.IsNullOrEmpty(tgt) ? "Qualquer app" : "Liga em: " + (string.IsNullOrEmpty(tl) ? tgt : tl)) + "  ·  " + mode
                        });
                    }
            }
            catch { }
            F<ListBox>("lbProfiles").ItemsSource = profiles;
            UpdateVis();
        }

        void SaveProfile()
        {
            string name = CleanName(TB("tbProfName").Text);
            if (name.Length == 0) { Toast("Dê um nome para o perfil"); TB("tbProfName").Focus(); return; }
            Directory.CreateDirectory(ProfDir);
            WriteKv(System.IO.Path.Combine(ProfDir, name + ".txt"), Capture());
            currentProfile = name;
            TB("tbProfName").Text = "";
            RefreshProfiles();
            Toast("Perfil \"" + name + "\" salvo");
        }

        void OnProfileButton(object s, RoutedEventArgs e)
        {
            var b = e.OriginalSource as Button;
            if (b == null) return;
            var p = b.DataContext as ProfileItem;
            if (p == null) return;
            if ((string)b.Tag == "use")
            {
                if (running) return;
                Apply(p.Data); currentProfile = p.Name;
                RefreshApps(); RefreshMacros();
                Toast("Perfil \"" + p.Name + "\" ativado");
            }
            else if ((string)b.Tag == "del")
            {
                try { File.Delete(System.IO.Path.Combine(ProfDir, p.Name + ".txt")); } catch { }
                if (currentProfile == p.Name) currentProfile = "";
                RefreshProfiles();
                Toast("Perfil \"" + p.Name + "\" apagado");
            }
        }

        void AutoProfile()
        {
            if (!IsOn("swAutoProf") || profiles.Count == 0 || captureMode != 0) return;
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == hwnd || fg == lastAutoHwnd || fg == IntPtr.Zero) return;
            lastAutoHwnd = fg;
            string proc = Native.ProcessNameOf(fg);
            if (proc.Length == 0) return;
            var p = profiles.FirstOrDefault(x => string.Equals(x.Target, proc, StringComparison.OrdinalIgnoreCase));
            if (p == null || p.Name == currentProfile) return;
            Apply(p.Data); currentProfile = p.Name;
            RefreshApps(); RefreshMacros();
            Toast("Perfil \"" + p.Name + "\" ligado sozinho");
            if (IsOn("swSound")) Sfx.Tick();
        }

        // ================= Bandeja =================
        void ToTray()
        {
            if (tray == null)
            {
                tray = new WF.NotifyIcon();
                using (var s = Res("pulso.ico")) tray.Icon = new SD.Icon(s, 16, 16);
                tray.Text = "Pulso";
                var menu = new WF.ContextMenuStrip { ShowImageMargin = false, Font = new SD.Font("Segoe UI", 9.5f), Padding = new WF.Padding(4) };
                menu.Items.Add("Abrir o Pulso", null, delegate { FromTray(); });
                menu.Items.Add("Iniciar / parar", null, delegate { if (running) running = false; else Start(false); });
                menu.Items.Add(new WF.ToolStripSeparator());
                menu.Items.Add("Sair", null, delegate { FromTray(); win.Close(); });
                menu.Renderer = new WF.ToolStripProfessionalRenderer(menuColors) { RoundedEdges = false };
                tray.ContextMenuStrip = menu;
                tray.DoubleClick += delegate { FromTray(); };
                StyleTrayMenu();
            }
            tray.Visible = true;
            win.Hide();
        }

        void StyleTrayMenu()
        {
            menuColors.Dark = darkNow;
            if (tray == null || tray.ContextMenuStrip == null) return;
            var fg = darkNow ? SD.Color.FromArgb(235, 235, 245) : SD.Color.FromArgb(22, 22, 31);
            foreach (WF.ToolStripItem it in tray.ContextMenuStrip.Items) { it.ForeColor = fg; it.Padding = new WF.Padding(6, 4, 6, 4); }
            tray.ContextMenuStrip.BackColor = darkNow ? SD.Color.FromArgb(28, 28, 38) : SD.Color.White;
        }

        public void FromTray()
        {
            win.Show();
            if (win.WindowState == WindowState.Minimized) win.WindowState = WindowState.Normal;
            win.Activate();
            win.Topmost = true; win.Topmost = IsOn("swTop");
            if (tray != null) tray.Visible = false;
        }

        // ================= Admin, diagnóstico =================
        void RestartAsAdmin()
        {
            if (SelfElevated) return;
            SaveConfig();
            try
            {
                Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--restart") { Verb = "runas", UseShellExecute = true });
            }
            catch (Win32Exception) { Toast("Cancelado"); return; }
            Restarting = true;
            win.Close();
        }

        void CopyDiagnostics()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Pulso " + Version);
            try
            {
                const string k = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";
                int build = ParseInt(Convert.ToString(Registry.GetValue(k, "CurrentBuild", "")), 0);
                string prod = Convert.ToString(Registry.GetValue(k, "ProductName", "Windows"));
                if (build >= 22000) prod = prod.Replace("Windows 10", "Windows 11");
                sb.AppendLine("Sistema: " + prod + " " + Registry.GetValue(k, "DisplayVersion", "") + " (build " + build + ")");
                sb.AppendLine(".NET Framework: release " + Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release", "?"));
            }
            catch { }
            sb.AppendLine("Processo 64 bits: " + (Environment.Is64BitProcess ? "sim" : "não") + "  ·  Admin: " + (SelfElevated ? "sim" : "não"));
            int i = 1;
            foreach (var s in WF.Screen.AllScreens)
            {
                var b = s.Bounds;
                sb.AppendLine(string.Format("Tela {0}{1}: {2}x{3} em ({4}, {5})  ·  escala {6:0}%", i++, s.Primary ? " (principal)" : "",
                    b.Width, b.Height, b.X, b.Y, Native.ScaleAt(b.X + b.Width / 2, b.Y + b.Height / 2) * 100));
            }
            sb.AppendLine("Tema: " + (darkNow ? "escuro" : "claro") + "  ·  Atalhos: " + HkName(hkToggle) + " / " + HkName(hkCapture) + " / " + HkName(hkRecord));
            try { Clipboard.SetText(sb.ToString()); Toast("Diagnóstico copiado: cole onde for pedir ajuda"); }
            catch { Toast("Não deu para copiar agora, tente de novo"); }
        }

        public static void Log(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  Pulso " + Version + "\r\n" + ex + "\r\n\r\n");
            }
            catch { }
        }

        // ================= Configuração =================
        void LoadConfig()
        {
            loading = true;
            try
            {
                firstRun = !File.Exists(ConfigFile);
                var d = firstRun ? new Dictionary<string, string>() : ReadKv(ConfigFile);
                string v;
                if (d.TryGetValue("hkT", out v)) hkToggle = Hotkey.Parse(v, hkToggle);
                if (d.TryGetValue("hkC", out v)) hkCapture = Hotkey.Parse(v, hkCapture);
                if (d.TryGetValue("hkR", out v)) hkRecord = Hotkey.Parse(v, hkRecord);
                Action<string, string> sw = (key, name) => { string x; if (d.TryGetValue(key, out x)) SW(name).IsChecked = x == "1"; };
                sw("mstop", "swMouseStop"); sw("cd", "swCountdown"); sw("hud", "swHud"); sw("snd", "swSound");
                sw("top", "swTop"); sw("tray", "swTray"); sw("auto", "swAutoProf"); sw("recmoves", "swRecMoves");
                if (d.TryGetValue("theme", out v)) { themeMode = Clamp(v, 0, 2); RB(new[] { "rbThemeSys", "rbThemeDark", "rbThemeLight" }[themeMode]).IsChecked = true; }
                if (d.TryGetValue("total", out v)) long.TryParse(v, out totalClicks);
                if (d.TryGetValue("totalms", out v)) long.TryParse(v, out totalMs);
                if (d.TryGetValue("sess", out v)) long.TryParse(v, out sessions);
                if (d.TryGetValue("profile", out v)) currentProfile = v;
                Apply(d);

                var wa = SystemParameters.WorkArea;
                double ww, wh, x0, y0;
                win.Height = d.TryGetValue("wh", out v) && TryNum(v, out wh) ? Math.Max(win.MinHeight, Math.Min(wh, wa.Height + 28)) : Math.Min(880, wa.Height + 20);
                if (d.TryGetValue("ww", out v) && TryNum(v, out ww)) win.Width = Math.Max(win.MinWidth, Math.Min(ww, wa.Width));
                if (d.TryGetValue("wx", out v) && TryNum(v, out x0) && d.TryGetValue("wy", out v) && TryNum(v, out y0) &&
                    x0 > SystemParameters.VirtualScreenLeft - 100 && x0 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 200 &&
                    y0 > SystemParameters.VirtualScreenTop - 20 && y0 < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 200)
                {
                    win.WindowStartupLocation = WindowStartupLocation.Manual; win.Left = x0; win.Top = y0;
                }
            }
            catch (Exception ex) { Log(ex); }
            loading = false;
        }

        void SaveConfig()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var d = Capture();
                d["hkT"] = hkToggle.ToString(); d["hkC"] = hkCapture.ToString(); d["hkR"] = hkRecord.ToString();
                d["mstop"] = B("swMouseStop"); d["cd"] = B("swCountdown"); d["hud"] = B("swHud"); d["snd"] = B("swSound");
                d["top"] = B("swTop"); d["tray"] = B("swTray"); d["auto"] = B("swAutoProf"); d["recmoves"] = B("swRecMoves");
                d["theme"] = themeMode.ToString();
                d["total"] = totalClicks.ToString(); d["totalms"] = totalMs.ToString(); d["sess"] = sessions.ToString();
                d["profile"] = currentProfile;
                if (win.WindowState == WindowState.Normal && win.IsVisible)
                {
                    d["wx"] = win.Left.ToString(CultureInfo.InvariantCulture);
                    d["wy"] = win.Top.ToString(CultureInfo.InvariantCulture);
                    d["ww"] = win.ActualWidth.ToString(CultureInfo.InvariantCulture);
                    d["wh"] = win.ActualHeight.ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    var old = File.Exists(ConfigFile) ? ReadKv(ConfigFile) : new Dictionary<string, string>();
                    foreach (var key in new[] { "wx", "wy", "ww", "wh" }) { string x; if (old.TryGetValue(key, out x)) d[key] = x; }
                }
                WriteKv(ConfigFile, d);
            }
            catch (Exception ex) { Log(ex); }
        }

        string B(string sw) { return IsOn(sw) ? "1" : "0"; }

        void OnClosing()
        {
            running = false;
            if (recording) { recording = false; Unhook(); }
            SaveConfig();
            RegisterHotkeys(false);
            SystemEvents.UserPreferenceChanged -= OnSystemPrefs;
            if (hud != null) hud.Close();
            if (overlay != null) { overlay.Close(); overlay.Dispose(); }
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
        }

        void UpdateStats()
        {
            TX("stTotal").Text = totalClicks.ToString("N0");
            long min = totalMs / 60000;
            TX("stTime").Text = min < 60 ? min + " min" : (min / 60) + " h " + (min % 60) + " min";
            TX("stSessions").Text = sessions.ToString("N0");
        }

        // ================= Utilidades =================
        static Dictionary<string, string> ReadKv(string file)
        {
            var d = new Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
            {
                int i = line.IndexOf('=');
                if (i > 0) d[line.Substring(0, i)] = line.Substring(i + 1);
            }
            return d;
        }

        static void WriteKv(string file, Dictionary<string, string> d)
        {
            File.WriteAllLines(file, d.Select(kv => kv.Key + "=" + (kv.Value ?? "").Replace("\r", "").Replace("\n", " ")), new UTF8Encoding(false));
        }

        int IntervalMs() { return Math.Max(1, ParseInt(TB("tbMs").Text, 100)); }

        static bool TryNum(string s, out double v)
        {
            return double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
        static int ParseInt(string s, int def)
        {
            double v; return TryNum(s, out v) ? (int)Math.Round(v) : def;
        }
        static int Clamp(string s, int lo, int hi) { return Math.Max(lo, Math.Min(hi, ParseInt(s, lo))); }
        static string Fmt(double v) { return v.ToString(v >= 100 ? "0" : "0.#", CultureInfo.CurrentCulture); }
        static string FmtTime(int ms)
        {
            int s = Math.Max(0, ms) / 1000;
            return s >= 3600 ? string.Format("{0}:{1:00}:{2:00}", s / 3600, s / 60 % 60, s % 60) : string.Format("{0:00}:{1:00}", s / 60, s % 60);
        }

        static string KeyName(int vk)
        {
            Key k = KeyInterop.KeyFromVirtualKey(vk);
            switch (k)
            {
                case Key.Space: return "Espaço";
                case Key.Return: return "Enter";
                case Key.Back: return "Backspace";
                case Key.Escape: return "Esc";
                case Key.Tab: return "Tab";
                case Key.LeftShift: case Key.RightShift: return "Shift";
                case Key.LeftCtrl: case Key.RightCtrl: return "Ctrl";
                case Key.LeftAlt: case Key.RightAlt: return "Alt";
                case Key.Up: return "Seta ↑";
                case Key.Down: return "Seta ↓";
                case Key.Left: return "Seta ←";
                case Key.Right: return "Seta →";
                case Key.PageUp: return "Page Up";
                case Key.Next: return "Page Down";
                case Key.Delete: return "Delete";
                case Key.Insert: return "Insert";
            }
            if (k >= Key.D0 && k <= Key.D9) return ((int)(k - Key.D0)).ToString();
            if (k >= Key.NumPad0 && k <= Key.NumPad9) return "Num " + (int)(k - Key.NumPad0);
            if (k == Key.Oem1) return "Ç";
            return k == Key.None ? "?" : k.ToString();
        }

        static string HkName(Hotkey h)
        {
            string s = "";
            if ((h.Mods & 2) != 0) s += "Ctrl + ";
            if ((h.Mods & 1) != 0) s += "Alt + ";
            if ((h.Mods & 4) != 0) s += "Shift + ";
            return s + KeyName(h.Vk);
        }

        // ================= Entrada =================
        [STAThread]
        static void Main(string[] args)
        {
            bool created;
            var mutex = new Mutex(true, "Pulso.AutoClicker.Instance", out created);
            var showEvt = new EventWaitHandle(false, EventResetMode.AutoReset, "Pulso.AutoClicker.Show");
            if (!created && args.Contains("--restart"))
            {
                try { created = mutex.WaitOne(10000); } catch (AbandonedMutexException) { created = true; }
            }
            if (!created)
            {
                try { showEvt.Set(); } catch { MessageBox.Show("O Pulso já está aberto.", "Pulso"); }
                return;
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) =>
            {
                Log(e.Exception);
                MessageBox.Show("Ops, algo deu errado:\n\n" + e.Exception.Message + "\n\nOs detalhes ficaram em " + LogFile, "Pulso");
                e.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => { var ex = e.ExceptionObject as Exception; if (ex != null) Log(ex); };

            var p = new PulsoApp();
            var listener = new Thread(() =>
            {
                while (true)
                {
                    showEvt.WaitOne();
                    try { p.Window.Dispatcher.BeginInvoke(new Action(p.FromTray)); } catch { return; }
                }
            }) { IsBackground = true };
            listener.Start();
            app.Run(p.Window);
            try { mutex.ReleaseMutex(); } catch { }
            GC.KeepAlive(mutex);
        }
    }
}
