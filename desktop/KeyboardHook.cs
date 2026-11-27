using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace WhaleGirl
{
    internal enum KeyAction { None, Left, Right, Space, Enter }

    internal struct KeyboardActivity
    {
        internal int Left;
        internal int Right;
        internal int Space;
        internal int Enter;
        internal bool Any { get { return Left != 0 || Right != 0 || Space != 0 || Enter != 0; } }
    }

    internal sealed class KeyboardHook : IDisposable
    {
        // Keep this delegate strongly rooted for the complete native hook lifetime.
        private readonly NativeMethods.LowLevelKeyboardProc callback;
        private IntPtr hook;
        private int enabled = 1;
        private int left;
        private int right;
        private int space;
        private int enter;
        private bool disposed;

        internal KeyboardHook() { callback = OnKeyboard; }
        internal bool Installed { get { return hook != IntPtr.Zero; } }
        internal bool Enabled
        {
            set
            {
                Interlocked.Exchange(ref enabled, value ? 1 : 0);
                if (!value) Consume();
            }
        }

        // Call on the WinForms message-loop thread, after the form handle exists.
        internal bool Install(out int error)
        {
            error = 0;
            if (disposed) throw new ObjectDisposedException("KeyboardHook");
            if (Installed) return true;
            hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, callback,
                NativeMethods.GetModuleHandle(null), 0);
            if (hook != IntPtr.Zero) return true;
            error = Marshal.GetLastWin32Error();
            return false;
        }

        internal KeyboardActivity Consume()
        {
            KeyboardActivity activity = new KeyboardActivity();
            activity.Left = Interlocked.Exchange(ref left, 0);
            activity.Right = Interlocked.Exchange(ref right, 0);
            activity.Space = Interlocked.Exchange(ref space, 0);
            activity.Enter = Interlocked.Exchange(ref enter, 0);
            return activity;
        }

        internal static KeyAction ClassifyVirtualKey(int virtualKey)
        {
            switch (virtualKey)
            {
                case 'Q': case 'W': case 'E': case 'R': case 'T':
                case 'A': case 'S': case 'D': case 'F': case 'G':
                case 'Z': case 'X': case 'C': case 'V': case 'B':
                case '1': case '2': case '3': case '4': case '5':
                case 0x09: case 0xC0: case 0xE2: // Tab, OEM3, OEM102
                    return KeyAction.Left;
                case 'Y': case 'U': case 'I': case 'O': case 'P':
                case 'H': case 'J': case 'K': case 'L': case 'N': case 'M':
                case '6': case '7': case '8': case '9': case '0':
                case 0x08: // Backspace
                case 0x21: case 0x22: case 0x23: case 0x24: // PageUp, PageDown, End, Home
                case 0x25: case 0x26: case 0x27: case 0x28: // Arrow keys
                case 0x2D: case 0x2E: // Insert, Delete
                case 0x60: case 0x61: case 0x62: case 0x63: case 0x64:
                case 0x65: case 0x66: case 0x67: case 0x68: case 0x69: // Numpad 0-9
                case 0x6A: case 0x6B: case 0x6C: case 0x6D: case 0x6E: case 0x6F: // Numpad operators
                case 0xBA: case 0xBB: case 0xBC: case 0xBD: case 0xBE: case 0xBF:
                case 0xDB: case 0xDC: case 0xDD: case 0xDE: // OEM punctuation
                    return KeyAction.Right;
                case 0x20: return KeyAction.Space;
                case 0x0D: return KeyAction.Enter;
                default: return KeyAction.None;
            }
        }

        private IntPtr OnKeyboard(int code, IntPtr wParam, IntPtr lParam)
        {
            // No strings, character translation, logging, file/network operations,
            // sound, UI calls, or rendering here. Never retain a virtual-key value.
            try
            {
                int message = wParam.ToInt32();
                if (code >= 0 && Thread.VolatileRead(ref enabled) != 0
                    && (message == NativeMethods.WM_KEYDOWN || message == NativeMethods.WM_SYSKEYDOWN))
                {
                    switch (ClassifyVirtualKey(Marshal.ReadInt32(lParam)))
                    {
                        case KeyAction.Left: Interlocked.Increment(ref left); break;
                        case KeyAction.Right: Interlocked.Increment(ref right); break;
                        case KeyAction.Space: Interlocked.Increment(ref space); break;
                        case KeyAction.Enter: Interlocked.Increment(ref enter); break;
                    }
                }
            }
            catch (Exception)
            {
                // The hook must pass input onward even if classification fails.
            }
            return NativeMethods.CallNextHookEx(hook, code, wParam, lParam);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Enabled = false;
            if (hook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(hook);
                hook = IntPtr.Zero;
            }
            GC.KeepAlive(callback);
        }
    }
}
