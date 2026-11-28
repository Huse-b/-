using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace WhaleGirl
{
    internal sealed class SkinManifest
    {
        public string id { get; set; }
        public string name { get; set; }
        public int width { get; set; }
        public int height { get; set; }
        public Dictionary<string, string> layers { get; set; }
        public SkinManifest() { }
    }

    internal sealed class SkinChoice
    {
        internal string DirectoryName;
        internal string Name;
    }

    internal sealed class Skin : IDisposable
    {
        internal const int CanvasSize = 640;
        internal readonly string DirectoryName;
        internal readonly string Name;
        private readonly Dictionary<string, Bitmap> images = new Dictionary<string, Bitmap>(StringComparer.Ordinal);
        private readonly Dictionary<int, Dictionary<string, Bitmap>> scaledCopies = new Dictionary<int, Dictionary<string, Bitmap>>();

        internal Skin(string directoryName, string name)
        {
            DirectoryName = directoryName;
            Name = name;
        }

        internal Bitmap this[string key] { get { return images[key]; } }
        internal void Add(string key, Bitmap image) { images.Add(key, image); }

        // High-quality downscaling is done once per output size, not on every frame.
        internal Dictionary<string, Bitmap> GetScaled(int pixelSize)
        {
            Dictionary<string, Bitmap> copy;
            if (scaledCopies.TryGetValue(pixelSize, out copy)) return copy;
            if (pixelSize < 1 || pixelSize > 2048) throw new ArgumentOutOfRangeException("pixelSize");
            copy = new Dictionary<string, Bitmap>(StringComparer.Ordinal);
            try
            {
                foreach (KeyValuePair<string, Bitmap> entry in images)
                {
                    Bitmap target = new Bitmap(pixelSize, pixelSize, PixelFormat.Format32bppPArgb);
                    copy.Add(entry.Key, target);
                    // Same settings as the old per-frame draw, so the pixels are unchanged.
                    using (Graphics graphics = Graphics.FromImage(target))
                    {
                        graphics.CompositingMode = CompositingMode.SourceCopy;
                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        graphics.CompositingQuality = CompositingQuality.HighQuality;
                        graphics.DrawImage(entry.Value, new Rectangle(0, 0, pixelSize, pixelSize),
                            0, 0, Skin.CanvasSize, Skin.CanvasSize, GraphicsUnit.Pixel);
                    }
                }
            }
            catch
            {
                foreach (Bitmap image in copy.Values) image.Dispose();
                throw;
            }
            scaledCopies.Add(pixelSize, copy);
            return copy;
        }

        public void Dispose()
        {
            foreach (Bitmap image in images.Values) image.Dispose();
            images.Clear();
            foreach (Dictionary<string, Bitmap> copy in scaledCopies.Values)
                foreach (Bitmap image in copy.Values) image.Dispose();
            scaledCopies.Clear();
        }
    }

    internal static class SkinLoader
    {
        internal static readonly string[] LayerNames =
        {
            "tail", "body", "face", "blink", "happy", "keyboard",
            "leftUp", "leftDown", "rightUp", "rightDown"
        };

        internal static bool IsDirectoryName(string name)
        {
            return !String.IsNullOrWhiteSpace(name) && name != "." && name != ".."
                && name.Length <= 120 && !name.EndsWith(".", StringComparison.Ordinal)
                && !name.EndsWith(" ", StringComparison.Ordinal) && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
                && name.IndexOf('/') < 0 && name.IndexOf('\\') < 0 && name.IndexOf(':') < 0;
        }

        private static string GetSkinDirectory(string skinsRoot, string directoryName)
        {
            if (!IsDirectoryName(directoryName)) throw new InvalidDataException("皮肤目录名称无效。");
            string root = Path.GetFullPath(skinsRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string directory = Path.GetFullPath(Path.Combine(root, directoryName));
            if (!directory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("皮肤目录不可越界。");
            if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("缺少皮肤目录：" + directoryName);
            RejectReparsePoint(directory);
            return directory;
        }

        private static void RejectReparsePoint(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("皮肤中不可使用符号链接或重解析点。");
        }

        private static string ResolveRelativeFile(string directory, string relative)
        {
            if (String.IsNullOrWhiteSpace(relative) || relative.Length > 240 || Path.IsPathRooted(relative)
                || relative.IndexOf(':') >= 0 || relative.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
                throw new InvalidDataException("图层文件必须是皮肤内的相对路径。");
            string[] segments = relative.Replace('\\', '/').Split('/');
            string current = directory;
            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i];
                if (segment.Length == 0 || segment == "." || segment == ".."
                    || segment.EndsWith(".", StringComparison.Ordinal) || segment.EndsWith(" ", StringComparison.Ordinal)
                    || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new InvalidDataException("图层路径含有无效或越界片段。");
                current = Path.Combine(current, segment);
                RejectReparsePoint(current);
            }
            string full = Path.GetFullPath(current);
            if (!full.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || !String.Equals(Path.GetExtension(full), ".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("图层必须为皮肤目录内的 PNG 文件。");
            return full;
        }

        private static SkinManifest ReadManifest(string directory)
        {
            string path = Path.Combine(directory, "skin.json");
            RejectReparsePoint(path);
            if (new FileInfo(path).Length > 65536) throw new InvalidDataException("皮肤配置过大。");
            SkinManifest manifest = SettingsStore.CreateSerializer().Deserialize<SkinManifest>(File.ReadAllText(path, Encoding.UTF8));
            if (manifest == null || String.IsNullOrWhiteSpace(manifest.id)
                || String.IsNullOrWhiteSpace(manifest.name) || manifest.name.Length > 80
                || manifest.width != Skin.CanvasSize || manifest.height != Skin.CanvasSize || manifest.layers == null)
                throw new InvalidDataException("皮肤配置无效；画布必须为 640×640。");
            foreach (char character in manifest.name)
                if (Char.IsControl(character)) throw new InvalidDataException("皮肤名称含有控制字符。");
            foreach (string key in LayerNames)
            {
                string relative;
                if (!manifest.layers.TryGetValue(key, out relative))
                    throw new InvalidDataException("皮肤缺少图层：" + key);
                ResolveRelativeFile(directory, relative);
            }
            return manifest;
        }

        internal static SkinManifest ValidateManifest(string skinsRoot, string directoryName)
        {
            return ReadManifest(GetSkinDirectory(skinsRoot, directoryName));
        }

        internal static Skin Load(string skinsRoot, string directoryName)
        {
            string directory = GetSkinDirectory(skinsRoot, directoryName);
            SkinManifest manifest = ReadManifest(directory);
            Skin skin = new Skin(directoryName, manifest.name);
            try
            {
                foreach (string key in LayerNames)
                {
                    string imagePath = ResolveRelativeFile(directory, manifest.layers[key]);
                    Bitmap decoded = null;
                    try
                    {
                        using (FileStream stream = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                        using (Image original = Image.FromStream(stream, true, true))
                        {
                            if (original.Width != Skin.CanvasSize || original.Height != Skin.CanvasSize
                                || original.RawFormat.Guid != ImageFormat.Png.Guid)
                                throw new InvalidDataException("PNG 图层必须为 640×640：" + key);
                            decoded = new Bitmap(Skin.CanvasSize, Skin.CanvasSize, PixelFormat.Format32bppPArgb);
                            using (Graphics graphics = Graphics.FromImage(decoded))
                            {
                                graphics.CompositingMode = CompositingMode.SourceCopy;
                                graphics.DrawImageUnscaled(original, 0, 0);
                            }
                        }
                        skin.Add(key, decoded);
                        decoded = null;
                    }
                    finally { if (decoded != null) decoded.Dispose(); }
                }
                return skin;
            }
            catch
            {
                skin.Dispose();
                throw;
            }
        }

        internal static List<SkinChoice> Discover(string skinsRoot)
        {
            List<SkinChoice> result = new List<SkinChoice>();
            if (!Directory.Exists(skinsRoot)) return result;
            foreach (string directory in Directory.GetDirectories(skinsRoot))
            {
                try
                {
                    string name = Path.GetFileName(directory);
                    string safeDirectory = GetSkinDirectory(skinsRoot, name);
                    SkinManifest manifest = ReadManifest(safeDirectory);
                    result.Add(new SkinChoice { DirectoryName = name, Name = manifest.name });
                }
                catch (Exception) { /* A broken optional skin must not break the tray menu. */ }
            }
            result.Sort(delegate(SkinChoice first, SkinChoice second)
            {
                return StringComparer.CurrentCultureIgnoreCase.Compare(first.Name, second.Name);
            });
            return result;
        }
    }
}
