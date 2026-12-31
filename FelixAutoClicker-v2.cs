using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new ClickerForm());
    }
}

internal sealed class ClickerForm : Form
{
    private const int WM_HOTKEY = 0x0312;
    private const int ToggleId = 101, StopId = 102;
    private const uint MOD_NOREPEAT = 0x4000, MOD_CONTROL = 0x0002, MOD_SHIFT = 0x0004;
    private readonly Color bg = Color.FromArgb(18, 22, 31);
    private readonly Color panel = Color.FromArgb(28, 35, 47);
    private readonly Color ink = Color.FromArgb(235, 240, 248);
    private readonly Color muted = Color.FromArgb(156, 170, 190);
    private readonly Color accent = Color.FromArgb(67, 222, 157);
    private readonly Label status, speedText, help, detail, holdText;
    private readonly Button toggle;
    private readonly NumericUpDown cps, hold;
    private readonly TrackBar slider;
    private readonly ComboBox mouseButton, macro;
    private readonly CheckBox pauseOnTool;
    private readonly System.Windows.Forms.Timer uiTimer;
    private volatile int clickRate = 10, clickButton = 0, holdMilliseconds = 45;
    private volatile bool pauseOnOwnWindow = true;
    private volatile bool running;
    private volatile string workerError = "";
    private IntPtr formHandle;
    private Thread worker;
    private ManualResetEvent cancel;
    private long clickCount;
    private bool toggleRegistered, stopRegistered, emergencyUsesFallback, syncing, restoringMacro;
    private int activeMacro = -1;

    private sealed class Hotkey
    {
        public string Name;
        public uint Mods, Key;
        public Hotkey(string name, uint mods, Keys key)
        { Name = name; Mods = mods; Key = (uint)key; }
        public override string ToString() { return Name; }
    }

    public ClickerForm()
    {
        Text = "Felix Auto Clicker 2";
        ClientSize = new Size(440, 574);

        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = bg;
        ForeColor = ink;
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;

        Label title = LabelAt("AUTO CLICKER", 24, 18, 388, 34, 19, FontStyle.Bold, ink);
        Label subtitle = LabelAt("Clicks follow your mouse cursor.", 26, 57, 388, 24, 9.5f, FontStyle.Regular, muted);

        Panel statePanel = new Panel { Location = new Point(24, 94), Size = new Size(392, 76), BackColor = panel };
        status = new Label { Location = new Point(16, 10), Size = new Size(360, 30), ForeColor = muted,
            Font = new Font("Segoe UI", 15, FontStyle.Bold), Text = "READY" };
        detail = new Label { Location = new Point(18, 45), Size = new Size(360, 22), ForeColor = muted, Font = new Font("Segoe UI", 9), Text = "0 clicks this session" };
        statePanel.Controls.Add(status); statePanel.Controls.Add(detail); Controls.Add(statePanel);

        LabelAt("CLICK SPEED", 26, 187, 245, 24, 9.5f, FontStyle.Bold, muted);
        cps = new NumericUpDown { Location = new Point(302, 185), Size = new Size(110, 30), Minimum = 1, Maximum = 100,
            Value = 10, BackColor = panel, ForeColor = ink, Font = new Font("Segoe UI", 12, FontStyle.Bold), TextAlign = HorizontalAlignment.Center };
        Controls.Add(cps);
        slider = new TrackBar { Location = new Point(20, 218), Size = new Size(396, 45), Minimum = 1, Maximum = 100,
            Value = 10, TickStyle = TickStyle.None, BackColor = bg };
        Controls.Add(slider);
        speedText = LabelAt("10 clicks/sec  |  100.0 ms interval", 26, 260, 385, 22, 9.5f, FontStyle.Regular, muted);
        cps.ValueChanged += delegate { if (!syncing) UpdateSpeed((int)cps.Value); };
        slider.ValueChanged += delegate { if (!syncing) UpdateSpeed(slider.Value); };

        LabelAt("CLICK HOLD (MS)", 26, 289, 185, 24, 9.5f, FontStyle.Bold, muted);
        hold = new NumericUpDown { Location = new Point(302, 287), Size = new Size(110, 30), Minimum = 1, Maximum = 100,
            Value = 45, BackColor = panel, ForeColor = ink, Font = new Font("Segoe UI", 12, FontStyle.Bold), TextAlign = HorizontalAlignment.Center };
        Controls.Add(hold);
        holdText = LabelAt("Actual press duration: 45 ms", 26, 322, 385, 22, 9f, FontStyle.Regular, muted);
        hold.ValueChanged += delegate { holdMilliseconds = (int)hold.Value; UpdateHoldText(); };

        LabelAt("MOUSE BUTTON", 26, 352, 185, 24, 9.5f, FontStyle.Bold, muted);
        LabelAt("GLOBAL MACRO", 224, 352, 188, 24, 9.5f, FontStyle.Bold, muted);
        mouseButton = NewCombo(24, 379, 184);
        mouseButton.Items.AddRange(new object[] { "Left click", "Right click", "Middle click" });
        mouseButton.SelectedIndex = 0;
        mouseButton.SelectedIndexChanged += delegate { clickButton = mouseButton.SelectedIndex; };
        macro = NewCombo(222, 379, 194);
        macro.Items.AddRange(new object[] {
            new Hotkey("F8", 0, Keys.F8), new Hotkey("F6", 0, Keys.F6),
            new Hotkey("F7", 0, Keys.F7), new Hotkey("F10", 0, Keys.F10),
            new Hotkey("F11", 0, Keys.F11), new Hotkey("F12", 0, Keys.F12),
            new Hotkey("Ctrl + Shift + F8", MOD_CONTROL | MOD_SHIFT, Keys.F8),
            new Hotkey("Ctrl + Shift + F10", MOD_CONTROL | MOD_SHIFT, Keys.F10)
        });
        macro.SelectedIndex = 0;
        macro.SelectedIndexChanged += delegate { if (IsHandleCreated && !restoringMacro) SetMacro(macro.SelectedIndex); };

        pauseOnTool = new CheckBox { Location = new Point(25, 421), Size = new Size(390, 25),
            ForeColor = ink, Text = "Pause clicks over this window", Checked = true, BackColor = bg };
        pauseOnTool.CheckedChanged += delegate { pauseOnOwnWindow = pauseOnTool.Checked; };
        Controls.Add(pauseOnTool);

        toggle = new Button { Location = new Point(24, 459), Size = new Size(392, 52), FlatStyle = FlatStyle.Flat,
            BackColor = accent, ForeColor = Color.FromArgb(10, 35, 27), Font = new Font("Segoe UI", 13, FontStyle.Bold),
            Text = "START  (F8)", Cursor = Cursors.Hand };
        toggle.FlatAppearance.BorderSize = 0;
        toggle.Click += delegate { ToggleClicks(); };
        Controls.Add(toggle);

        help = LabelAt("F8: toggle globally  |  F9: emergency stop", 26, 523, 392, 44, 9f, FontStyle.Regular, muted);
        uiTimer = new System.Windows.Forms.Timer { Interval = 125 };
        uiTimer.Tick += delegate { RefreshState(); };
        uiTimer.Start();
        Shown += delegate {
            formHandle = Handle;
            SetMacro(macro.SelectedIndex);
            SetEmergencyKey();
            RefreshState();
        };
        FormClosing += delegate {
            uiTimer.Stop();
            StopClicks();
            if (toggleRegistered) UnregisterHotKey(Handle, ToggleId);
            if (stopRegistered) UnregisterHotKey(Handle, StopId);
        };
    }

    private Label LabelAt(string label, int x, int y, int w, int h, float size, FontStyle style, Color color)
    {
        Label l = new Label { Text = label, Location = new Point(x, y), Size = new Size(w, h),
            Font = new Font("Segoe UI", size, style), ForeColor = color, BackColor = bg };
        Controls.Add(l); return l;
    }

    private ComboBox NewCombo(int x, int y, int width)
    {
        ComboBox c = new ComboBox { Location = new Point(x, y), Size = new Size(width, 30),
            DropDownStyle = ComboBoxStyle.DropDownList, BackColor = panel, ForeColor = ink, FlatStyle = FlatStyle.Flat };
        Controls.Add(c); return c;
    }

    private void UpdateSpeed(int value)
    {
        syncing = true;
        clickRate = value; cps.Value = value; slider.Value = value;
        speedText.Text = value + " clicks/sec  |  " + (1000.0 / value).ToString("0.0") + " ms interval";
        syncing = false;
        UpdateHoldText();
    }

    private static int EffectiveHold(int rate, int requested)
    {
        // Keep at least one millisecond for the released state.
        return Math.Min(requested, Math.Max(1, (int)(1000.0 / rate) - 1));
    }

    private void UpdateHoldText()
    {
        if (holdText == null) return;
        int actual = EffectiveHold(clickRate, holdMilliseconds);
        holdText.Text = "Actual press duration: " + actual + " ms" +
            (actual < holdMilliseconds ? "  (limited by speed)" : "");
    }

    private void SetMacro(int index)
    {
        if (index < 0) return;
        int previous = activeMacro;
        if (toggleRegistered) UnregisterHotKey(Handle, ToggleId);
        toggleRegistered = false;
        Hotkey h = (Hotkey)macro.Items[index];
        if (RegisterHotKey(Handle, ToggleId, h.Mods | MOD_NOREPEAT, h.Key))
        { toggleRegistered = true; activeMacro = index; }
        else
        {
            if (previous >= 0 && previous != index)
            {
                Hotkey old = (Hotkey)macro.Items[previous];
                toggleRegistered = RegisterHotKey(Handle, ToggleId, old.Mods | MOD_NOREPEAT, old.Key);
                if (toggleRegistered)
                {
                    activeMacro = previous;
                    restoringMacro = true;
                    macro.SelectedIndex = previous;
                    restoringMacro = false;
                }
            }
            MessageBox.Show("That hotkey is already in use. Select another global macro.", "Hotkey unavailable",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        RefreshState();
    }


    private void SetEmergencyKey()
    {
        stopRegistered = RegisterHotKey(Handle, StopId, MOD_NOREPEAT, (uint)Keys.F9);
        if (!stopRegistered)
        {
            stopRegistered = RegisterHotKey(Handle, StopId, MOD_NOREPEAT | MOD_CONTROL | MOD_SHIFT, (uint)Keys.F9);
            emergencyUsesFallback = stopRegistered;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            if (m.WParam.ToInt32() == ToggleId) ToggleClicks();
            if (m.WParam.ToInt32() == StopId) StopClicks();
            return;
        }
        base.WndProc(ref m);
    }

    private void ToggleClicks()
    {
        if (running) StopClicks();
        else StartClicks();
    }

    private void StartClicks()
    {
        if (running) return;
        if (worker != null && worker.IsAlive) return;
        if (!toggleRegistered && !stopRegistered)
        {
            MessageBox.Show("Choose an available global hotkey before starting.", "Hotkey required",
                MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
        }
        if (cancel != null) cancel.Dispose();
        cancel = new ManualResetEvent(false);
        running = true; workerError = "";
        ManualResetEvent signal = cancel;
        worker = new Thread(delegate() { ClickLoop(signal); }) { IsBackground = true, Name = "Click worker" };
        worker.Start();
        RefreshState();
    }

    private void StopClicks()
    {
        running = false;
        if (cancel != null) cancel.Set();
        if (worker != null && worker.IsAlive && worker != Thread.CurrentThread) worker.Join(150);
        if (!IsDisposed) RefreshState();
    }

    private void ClickLoop(ManualResetEvent signal)
    {
        bool preciseTimer = timeBeginPeriod(1) == 0;
        try
        {
        Stopwatch clock = Stopwatch.StartNew();
        double next = 0;
        int oldRate = clickRate;
        while (!signal.WaitOne(0))
        {
            int rate = clickRate;
            if (rate != oldRate) { next = clock.Elapsed.TotalMilliseconds; oldRate = rate; }
            double now = clock.Elapsed.TotalMilliseconds;
            if (now < next)
            {
                signal.WaitOne(Math.Max(1, Math.Min(30, (int)(next - now))));
                continue;
            }
            if (!pauseOnOwnWindow || !CursorOverTool())
            {
                if (!SendClick(clickButton, EffectiveHold(rate, holdMilliseconds), signal))
                {
                    workerError = "Windows did not accept a mouse event.";
                    break;
                }
                Interlocked.Increment(ref clickCount);
            }
            // Keep regular timing without firing bursts after a delayed update.
            double interval = 1000.0 / rate;
            next += interval;
            if (next < now) next = now + interval;
        }
        }
        finally
        {
            if (preciseTimer) timeEndPeriod(1);
            running = false;
        }
    }

    private void RefreshState()
    {
        if (IsDisposed) return;
        string key = toggleRegistered && activeMacro >= 0 ? macro.Items[activeMacro].ToString() : "Unassigned";
        status.Text = running ? "RUNNING" : "READY";
        status.ForeColor = running ? accent : muted;
        detail.Text = workerError.Length > 0 ? workerError : Interlocked.Read(ref clickCount).ToString("N0") + " clicks this session";
        detail.ForeColor = workerError.Length > 0 ? Color.Salmon : muted;
        toggle.Text = (running ? "STOP" : "START") + (toggleRegistered ? "  (" + key + ")" : "");
        toggle.BackColor = running ? Color.FromArgb(255, 119, 120) : accent;
        toggle.ForeColor = running ? Color.FromArgb(75, 15, 20) : Color.FromArgb(10, 35, 27);
        string emergency = !stopRegistered ? "Unavailable" : emergencyUsesFallback ? "Ctrl + Shift + F9" : "F9";
        help.Text = key + ": toggle globally  |  " + emergency + ": emergency stop";
    }

    private bool CursorOverTool()
    {
        POINT p;
        if (!GetCursorPos(out p)) return false;
        IntPtr w = WindowFromPoint(p);
        return w != IntPtr.Zero && GetAncestor(w, 2) == formHandle;
    }

    private static bool SendClick(int button, int milliseconds, ManualResetEvent cancelSignal)
    {
        uint down = button == 1 ? 0x0008u : button == 2 ? 0x0020u : 0x0002u;
        uint up = button == 1 ? 0x0010u : button == 2 ? 0x0040u : 0x0004u;
        if (cancelSignal.WaitOne(0)) return true;
        if (!SendMouseEvent(down)) return false;
        bool released = false;
        try
        {
            // Space down and up out as normal timed mouse transitions.
            // A stop request wakes this wait immediately.
            cancelSignal.WaitOne(milliseconds);
        }
        finally
        {
            released = SendMouseEvent(up);
            if (!released) released = SendMouseEvent(up);
        }
        return released;
    }

    private static bool SendMouseEvent(uint flags)
    {
        INPUT[] inputs = new INPUT[1];
        inputs[0].type = 0;
        inputs[0].mi.dwFlags = flags;
        return SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT))) == 1;
    }
    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct MOUSEINPUT
    { public int dx, dy; public uint mouseData, dwFlags, time; public UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct INPUT { public uint type; public MOUSEINPUT mi; }

    [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint period);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint nInputs, INPUT[] inputs, int cbSize);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(POINT point);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);
}


