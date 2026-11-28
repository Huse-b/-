using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WhaleGirl
{
    internal sealed class LayeredSurface : IDisposable
    {
        private IntPtr memoryDc;
        private IntPtr dib;
        private IntPtr previousBitmap;
        private Bitmap bitmap;
        private Graphics graphics;
        private bool disposed;
        internal readonly int PixelSize;
        internal Graphics Graphics { get { return graphics; } }

        internal LayeredSurface(int pixelSize)
        {
            if (pixelSize < 1 || pixelSize > 2048) throw new ArgumentOutOfRangeException("pixelSize");
            PixelSize = pixelSize;
            try
            {
                memoryDc = NativeMethods.CreateCompatibleDC(IntPtr.Zero);
                if (memoryDc == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
                NativeMethods.BITMAPINFO info = new NativeMethods.BITMAPINFO();
                info.Header.Size = (uint)Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
                info.Header.Width = pixelSize;
                // A negative height is a top-down DIB: scan line zero is the top row.
                info.Header.Height = -pixelSize;
                info.Header.Planes = 1;
                info.Header.BitCount = 32;
                info.Header.Compression = NativeMethods.BI_RGB;
                info.Header.SizeImage = (uint)checked(pixelSize * pixelSize * 4);
                IntPtr bits;
                dib = NativeMethods.CreateDIBSection(memoryDc, ref info, NativeMethods.DIB_RGB_COLORS,
                    out bits, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || bits == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
                previousBitmap = NativeMethods.SelectObject(memoryDc, dib);
                if (previousBitmap == IntPtr.Zero || previousBitmap == new IntPtr(-1))
                {
                    previousBitmap = IntPtr.Zero;
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
                // One shared storage area, no GetHbitmap conversion and no alpha-losing GDI blit.
                // 32bpp pixels are BGRA premultiplied; width*4 is already DWORD aligned.
                bitmap = new Bitmap(pixelSize, pixelSize, checked(pixelSize * 4), PixelFormat.Format32bppPArgb, bits);
                graphics = System.Drawing.Graphics.FromImage(bitmap);
                // Per-frame compositing uses the fast GDI+ path. The "HighQuality" modes
                // force a software path for every layer on every frame, which cost a full
                // CPU core at 30 fps; quality lives in the one-time downscale (Skin.GetScaled).
                graphics.CompositingQuality = CompositingQuality.HighSpeed;
                graphics.SmoothingMode = SmoothingMode.HighSpeed;
                graphics.InterpolationMode = InterpolationMode.Bilinear;
                graphics.PixelOffsetMode = PixelOffsetMode.None;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void BeginFrame()
        {
            if (disposed) throw new ObjectDisposedException("LayeredSurface");
            graphics.ResetTransform();
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.Clear(Color.Transparent);
            graphics.CompositingMode = CompositingMode.SourceOver;
            // Re-asserted every frame: this is the only ordering verified to keep GDI+ on
            // its fast path (a transformed draw or a "HighQuality" mode costs a full CPU core).
            graphics.CompositingQuality = CompositingQuality.HighSpeed;
            graphics.SmoothingMode = SmoothingMode.HighSpeed;
            graphics.InterpolationMode = InterpolationMode.Bilinear;
            graphics.PixelOffsetMode = PixelOffsetMode.None;
            // Device pixels from here on; PetForm maps canvas units itself.
        }

        internal void Present(IntPtr window, Point position, int opacityPercent)
        {
            if (disposed) throw new ObjectDisposedException("LayeredSurface");
            // Flush GDI+ writes to the DIB before USER32 consumes its pixels.
            graphics.Flush(FlushIntention.Sync);
            NativeMethods.POINT destination = new NativeMethods.POINT(position.X, position.Y);
            NativeMethods.POINT source = new NativeMethods.POINT(0, 0);
            NativeMethods.SIZE size = new NativeMethods.SIZE(PixelSize, PixelSize);
            NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
            blend.BlendOp = NativeMethods.AC_SRC_OVER;
            blend.SourceConstantAlpha = (byte)((Math.Max(0, Math.Min(100, opacityPercent)) * 255 + 50) / 100);
            blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                // Destination, source, stride, DIB and ULW size all use physical pixels.
                // Do not combine this with Form.Opacity or SetLayeredWindowAttributes.
                if (!NativeMethods.UpdateLayeredWindow(window, screenDc, ref destination, ref size,
                    memoryDc, ref source, 0, ref blend, NativeMethods.ULW_ALPHA))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally { NativeMethods.ReleaseDC(IntPtr.Zero, screenDc); }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // Managed wrappers must stop touching scan0 before the DIB is freed.
            if (graphics != null) { graphics.Dispose(); graphics = null; }
            if (bitmap != null) { bitmap.Dispose(); bitmap = null; }
            if (memoryDc != IntPtr.Zero && previousBitmap != IntPtr.Zero)
            {
                NativeMethods.SelectObject(memoryDc, previousBitmap);
                previousBitmap = IntPtr.Zero;
            }
            if (dib != IntPtr.Zero) { NativeMethods.DeleteObject(dib); dib = IntPtr.Zero; }
            if (memoryDc != IntPtr.Zero) { NativeMethods.DeleteDC(memoryDc); memoryDc = IntPtr.Zero; }
        }
    }
}
