using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WhaleGirl
{
    internal sealed partial class PetForm : Form
    {
        private const int ClickThroughHotkeyId = 1;
        private const int PauseHotkeyId = 2;
        private readonly PetSettings settings;
        private readonly string skinsRoot;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly KeyboardHook keyboard = new KeyboardHook();
        private readonly Timer animationTimer = new Timer();
        private Skin skin;
        private LayeredSurface surface;
        private NotifyIcon tray;
        private Icon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem followItem;
        private ToolStripMenuItem clickThroughItem;
        private ToolStripMenuItem sizeItem;
        private ToolStripMenuItem opacityItem;
        private ToolStripMenuItem topmostItem;
        private ToolStripMenuItem effectsItem;
        private ToolStripMenuItem livelyItem;
        private ToolStripMenuItem soundItem;
        private ToolStripMenuItem volumeItem;
        private ToolStripMenuItem skinsItem;
        private SoundFeedback sound;
        private string startupWarning;
        private bool started;
        private bool closing;
        private bool resourcesDisposed;
        private bool settingsErrorShown;
        private bool displayLayoutPending;
        private bool renderFault;
        private bool dragging;
        private Point dragCursor;
        private Point dragWindow;
        private IntPtr hotkeyWindow;
        private bool clickHotkeyRegistered;
        private bool pauseHotkeyRegistered;

        internal PetForm()
        {
            settings = SettingsStore.Load(out startupWarning);
            skinsRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "skins");
            try
            {
                string skinWarning;
                skin = settings.LoadStartupSkin(skinsRoot, out skinWarning);
                if (!String.IsNullOrEmpty(skinWarning)) AddStartupWarning(skinWarning);
                Text = "Deepseek Chan · 小鲸";
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                AutoScaleMode = AutoScaleMode.None;
                ClientSize = new Size(settings.DisplaySize, settings.DisplaySize);
                TopMost = settings.AlwaysOnTop;
                DoubleBuffered = false;
                RestoreInitialPosition();
                CreateTray();
                animationTimer.Interval = 33;
                animationTimer.Tick += OnAnimationTick;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
                parameters.ExStyle &= ~NativeMethods.WS_EX_APPWINDOW;
                if (settings != null && settings.ClickThrough) parameters.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return parameters;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (started) return;
            started = true;
            tray.Visible = true;
            try
            {
                surface = new LayeredSurface(settings.DisplaySize);
                RenderFrame(clock.Elapsed.TotalMilliseconds);
            }
            catch (Exception error)
            {
                MessageBox.Show("无法创建透明桌宠窗口：\n" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }

            RegisterGlobalHotkeys(true);
            int hookError;
            keyboard.Enabled = settings.FollowEnabled;
            if (!keyboard.Install(out hookError))
                AddStartupWarning("全局按键跟随未能启动（Windows 错误 " + hookError
                    + "）。仍可拖动桌宠；可在托盘点击跟随项重试。");
            animationTimer.Start();
            RefreshMenuChecks();
            if (!settings.FirstRunComplete)
            {
                ShowNotice("左键拖动桌宠，右键托盘设置。Ctrl+Alt+W 切换鼠标穿透，Ctrl+Alt+P 暂停跟随。声音默认关闭。", ToolTipIcon.Info);
                settings.FirstRunComplete = true;
                SaveSettings(false);
            }
            if (!String.IsNullOrEmpty(startupWarning))
                MessageBox.Show(startupWarning, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void AddStartupWarning(string message)
        {
            startupWarning = String.IsNullOrEmpty(startupWarning) ? message : startupWarning + "\n\n" + message;
        }

        private void RegisterGlobalHotkeys(bool reportErrors)
        {
            if (hotkeyWindow != IntPtr.Zero) return;
            hotkeyWindow = Handle;
            uint modifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;
            clickHotkeyRegistered = NativeMethods.RegisterHotKey(hotkeyWindow, ClickThroughHotkeyId, modifiers, (uint)Keys.W);
            int clickError = clickHotkeyRegistered ? 0 : Marshal.GetLastWin32Error();
            pauseHotkeyRegistered = NativeMethods.RegisterHotKey(hotkeyWindow, PauseHotkeyId, modifiers, (uint)Keys.P);
            int pauseError = pauseHotkeyRegistered ? 0 : Marshal.GetLastWin32Error();
            if (!clickHotkeyRegistered)
            {
                // A conflicting rescue hotkey must not leave a restored window click-through.
                if (settings.ClickThrough) SetClickThrough(false, false);
                if (reportErrors) AddStartupWarning("Ctrl+Alt+W 注册失败（Windows 错误 " + clickError
                    + "，可能已被其他程序占用）。请使用托盘切换穿透或重置位置。");
            }
            if (!pauseHotkeyRegistered && reportErrors)
                AddStartupWarning("Ctrl+Alt+P 注册失败（Windows 错误 " + pauseError + "）。请使用托盘暂停跟随。");
        }

        private void UnregisterGlobalHotkeys()
        {
            if (hotkeyWindow == IntPtr.Zero) return;
            if (clickHotkeyRegistered) NativeMethods.UnregisterHotKey(hotkeyWindow, ClickThroughHotkeyId);
            if (pauseHotkeyRegistered) NativeMethods.UnregisterHotKey(hotkeyWindow, PauseHotkeyId);
            clickHotkeyRegistered = false;
            pauseHotkeyRegistered = false;
            hotkeyWindow = IntPtr.Zero;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (started && !closing)
            {
                RegisterGlobalHotkeys(false);
                displayLayoutPending = true;
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterGlobalHotkeys();
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                message.Result = new IntPtr(NativeMethods.MA_NOACTIVATE);
                return;
            }
            if (message.Msg == NativeMethods.WM_NCHITTEST && settings != null && settings.ClickThrough)
            {
                message.Result = new IntPtr(NativeMethods.HTTRANSPARENT);
                return;
            }
            if (message.Msg == NativeMethods.WM_HOTKEY && started && !closing)
            {
                int id = message.WParam.ToInt32();
                if (id == ClickThroughHotkeyId) RunUiAction(delegate { SetClickThrough(!settings.ClickThrough, true); });
                else if (id == PauseHotkeyId) RunUiAction(ToggleFollow);
                message.Result = IntPtr.Zero;
                return;
            }
            if (message.Msg == NativeMethods.WM_DISPLAYCHANGE) displayLayoutPending = true;
            if (message.Msg == NativeMethods.WM_DPICHANGED)
            {
                // This is a pixel-sized sprite. Do not scale 320 pixels to 480 DIPs.
                // Defer screen clamping until the next UI timer tick.
                displayLayoutPending = true;
                message.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref message);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || settings.ClickThrough || closing) return;
            dragging = true;
            dragCursor = Cursor.Position;
            dragWindow = Location;
            Capture = true;
            BeginDrag(clock.Elapsed.TotalMilliseconds);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging)
            {
                RespondToHover(Cursor.Position, clock.Elapsed.TotalMilliseconds);
                return;
            }
            Point cursor = Cursor.Position;
            Point previous = Location;
            Location = new Point(dragWindow.X + cursor.X - dragCursor.X, dragWindow.Y + cursor.Y - dragCursor.Y);
            DragMoved(previous, Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && dragging) FinishDrag();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (dragging && !Capture) FinishDrag();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            happyUntil = clock.Elapsed.TotalMilliseconds + 1000;
            if (settings.EffectsEnabled) SpawnParticles(false, 5, clock.Elapsed.TotalMilliseconds);
        }

        private void FinishDrag()
        {
            dragging = false;
            Capture = false;
            EndDrag(clock.Elapsed.TotalMilliseconds);
            NormalizePosition(false);
            SaveSettings(false);
        }

        private void RestoreInitialPosition()
        {
            if (settings.HasPosition)
            {
                Rectangle requested = new Rectangle(settings.X, settings.Y, settings.DisplaySize, settings.DisplaySize);
                foreach (Screen screen in Screen.AllScreens)
                {
                    if (screen.WorkingArea.Contains(requested))
                    {
                        Location = requested.Location;
                        return;
                    }
                }
            }
            NormalizePosition(true);
        }

        private void NormalizePosition(bool reset)
        {
            Screen screen = reset ? Screen.PrimaryScreen : Screen.FromRectangle(Bounds);
            Rectangle area = screen.WorkingArea;
            int x = reset ? area.Right - settings.DisplaySize - 24 : Left;
            int y = reset ? area.Bottom - settings.DisplaySize - 24 : Top;
            int maximumX = Math.Max(area.Left, area.Right - settings.DisplaySize);
            int maximumY = Math.Max(area.Top, area.Bottom - settings.DisplaySize);
            Location = new Point(Math.Max(area.Left, Math.Min(maximumX, x)), Math.Max(area.Top, Math.Min(maximumY, y)));
        }

        private void SetClickThrough(bool enabled, bool notify)
        {
            if (dragging) FinishDrag();
            long previous = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE).ToInt64();
            long next = enabled ? previous | NativeMethods.WS_EX_TRANSPARENT : previous & ~NativeMethods.WS_EX_TRANSPARENT;
            NativeMethods.SetWindowLongPtrChecked(Handle, NativeMethods.GWL_EXSTYLE, new IntPtr(next));
            if (!NativeMethods.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
                | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED))
            {
                int error = Marshal.GetLastWin32Error();
                NativeMethods.SetWindowLongPtrChecked(Handle, NativeMethods.GWL_EXSTYLE, new IntPtr(previous));
                throw new Win32Exception(error);
            }
            settings.ClickThrough = enabled;
            RefreshMenuChecks();
            SaveSettings(false);
            if (notify) ShowNotice(enabled ? "鼠标穿透已开启。Ctrl+Alt+W 或托盘菜单可恢复拖动。" : "鼠标穿透已关闭，现在可以拖动桌宠。", ToolTipIcon.Info);
        }

        private void ResetPosition()
        {
            SetClickThrough(false, false);
            NormalizePosition(true);
            if (surface == null || renderFault)
            {
                LayeredSurface replacement = new LayeredSurface(settings.DisplaySize);
                LayeredSurface old = surface;
                surface = replacement;
                if (old != null) old.Dispose();
            }
            RenderFrame(clock.Elapsed.TotalMilliseconds);
            renderFault = false;
            animationTimer.Start();
            SaveSettings(false);
        }

        private void SaveSettings(bool silent)
        {
            if (settings == null) return;
            settings.X = Left;
            settings.Y = Top;
            settings.HasPosition = true;
            string error;
            if (SettingsStore.Save(settings, out error)) settingsErrorShown = false;
            else if (!silent && !settingsErrorShown)
            {
                settingsErrorShown = true;
                ShowNotice("设置无法保存，下次启动将使用上次保存的状态：" + error, ToolTipIcon.Warning);
            }
        }

        private void ShowNotice(string message, ToolTipIcon icon)
        {
            if (tray == null || !tray.Visible || closing) return;
            if (message.Length > 240) message = message.Substring(0, 237) + "…";
            tray.ShowBalloonTip(7000, Text, message, icon);
        }

        private void RunUiAction(Action action)
        {
            try { action(); }
            catch (Exception error)
            {
                MessageBox.Show("操作未完成：\n" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel) return;
            closing = true;
            animationTimer.Stop();
            SaveSettings(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !resourcesDisposed)
            {
                resourcesDisposed = true;
                closing = true;
                animationTimer.Stop();
                animationTimer.Dispose();
                keyboard.Dispose();
                UnregisterGlobalHotkeys();
                if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
                ContextMenuStrip = null;
                if (trayMenu != null) { trayMenu.Dispose(); trayMenu = null; }
                if (sound != null) { sound.Dispose(); sound = null; }
                if (emoteFont != null) { emoteFont.Dispose(); emoteFont = null; }
                if (spriteBuffer != null) { spriteBuffer.Dispose(); spriteBuffer = null; }
                if (surface != null) { surface.Dispose(); surface = null; }
                if (skin != null) { skin.Dispose(); skin = null; }
                if (trayIcon != null) { trayIcon.Dispose(); trayIcon = null; }
                clock.Stop();
            }
            base.Dispose(disposing);
        }
    }
}
