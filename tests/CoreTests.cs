using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace WhaleGirl
{
    internal static class CoreTests
    {
        private sealed class LayerPixels
        {
            internal readonly byte[] Bytes;
            internal readonly long AlphaMass;
            internal readonly double CenterX;
            internal readonly double CenterY;

            internal LayerPixels(Bitmap image)
            {
                int rowLength = image.Width * 4;
                Bytes = new byte[rowLength * image.Height];
                BitmapData data = image.LockBits(new Rectangle(0, 0, image.Width, image.Height),
                    ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                try
                {
                    for (int y = 0; y < image.Height; y++)
                        Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), Bytes, y * rowLength, rowLength);
                }
                finally { image.UnlockBits(data); }
                long xSum = 0, ySum = 0;
                for (int y = 0; y < image.Height; y++)
                    for (int x = 0; x < image.Width; x++)
                    {
                        int alpha = Bytes[y * rowLength + x * 4 + 3];
                        AlphaMass += alpha;
                        xSum += x * alpha;
                        ySum += y * alpha;
                    }
                if (AlphaMass != 0)
                {
                    CenterX = (double)xSum / AlphaMass;
                    CenterY = (double)ySum / AlphaMass;
                }
            }

            internal bool Matches(LayerPixels other)
            {
                for (int index = 0; index < Bytes.Length; index++)
                    if (Bytes[index] != other.Bytes[index]) return false;
                return true;
            }

            internal double DistanceSquared(LayerPixels other)
            {
                double x = CenterX - other.CenterX, y = CenterY - other.CenterY;
                return x * x + y * y;
            }

            internal long AlphaOverlap(LayerPixels other)
            {
                long overlap = 0;
                for (int index = 3; index < Bytes.Length; index += 4)
                    overlap += Math.Min(Bytes[index], other.Bytes[index]);
                return overlap;
            }
        }

        private static int assertions;
        private static void Assert(bool condition, string message)
        {
            assertions++;
            if (!condition) throw new Exception("FAIL: " + message);
        }
        private static void Reject(Action action, string message)
        {
            bool rejected = false;
            try { action(); } catch (InvalidDataException) { rejected = true; }
            Assert(rejected, message);
        }
        private static void WriteManifest(string directory, SkinManifest manifest)
        {
            File.WriteAllText(Path.Combine(directory, "skin.json"), SettingsStore.CreateSerializer().Serialize(manifest), new UTF8Encoding(false));
        }
        private static SkinManifest GoodManifest(string skinsRoot)
        {
            return SkinLoader.ValidateManifest(skinsRoot, PetSettings.CompatibleSkinDirectory);
        }
        private static void CheckArmMotion(LayerPixels up, LayerPixels down, LayerPixels keyboard, string name)
        {
            Assert(!up.Matches(down), name + " up and down are nonidentical");
            Assert(down.CenterY > up.CenterY, name + " down shifts visible arm pixels downward");
            Assert(down.DistanceSquared(keyboard) < up.DistanceSquared(keyboard), name + " down moves toward its keyboard");
            Assert(down.AlphaOverlap(keyboard) > up.AlphaOverlap(keyboard), name + " down increases contact with its keyboard");
        }
        private static void CheckSkin(string skinsRoot, string directory)
        {
            SkinManifest manifest = SkinLoader.ValidateManifest(skinsRoot, directory);
            Assert(manifest.layers.Count == 10, directory + " has ten declared layer keys");
            using (Skin skin = SkinLoader.Load(skinsRoot, directory))
            {
                Dictionary<string, LayerPixels> pixels = new Dictionary<string, LayerPixels>();
                foreach (string key in SkinLoader.LayerNames)
                {
                    Bitmap image = skin[key];
                    string name = directory + " " + key;
                    Assert(image.Width == 640 && image.Height == 640, "correct layer dimensions " + name);
                    Assert(image.GetPixel(0, 0).A == 0, "transparent top-left corner " + name);
                    Assert(image.GetPixel(image.Width - 1, 0).A == 0, "transparent top-right corner " + name);
                    Assert(image.GetPixel(0, image.Height - 1).A == 0, "transparent bottom-left corner " + name);
                    Assert(image.GetPixel(image.Width - 1, image.Height - 1).A == 0, "transparent bottom-right corner " + name);
                    Assert(image.PixelFormat == PixelFormat.Format32bppPArgb, "premultiplied alpha layer " + name);
                    LayerPixels layer = new LayerPixels(image);
                    pixels.Add(key, layer);
                    // The new front pose already includes its illustrated tail; its optional tail layer is empty.
                    if (key != "tail") Assert(layer.AlphaMass > 0, "visible artwork " + name);
                }
                CheckArmMotion(pixels["leftUp"], pixels["leftDown"], pixels["keyboard"], directory + " left arm");
                CheckArmMotion(pixels["rightUp"], pixels["rightDown"], pixels["keyboard"], directory + " right arm");
            }
            // Decoders must release source handles, so users can replace a skin.
            using (FileStream handle = File.Open(Path.Combine(Path.Combine(skinsRoot, directory), manifest.layers["body"]),
                FileMode.Open, FileAccess.Read, FileShare.None))
                Assert(handle.Length > 0, directory + " skin files are not left locked");
        }
        private static void CheckStartupSelection(string skinsRoot, string root)
        {
            PetSettings settings = new PetSettings();
            Assert(settings.SkinDirectory == "deepseek-chan", "new settings use Deepseek Chan");
            Assert(PetSettings.CompatibleSkinDirectory == "whale-girl", "compatible fallback keeps the legacy skin directory");
            settings.SkinDirectory = "../unsafe";
            settings.Normalize();
            Assert(settings.SkinDirectory == PetSettings.DefaultSkinDirectory, "unsafe saved choice normalizes to new default");
            string warning;
            using (Skin selected = settings.LoadStartupSkin(skinsRoot, out warning))
            {
                Assert(selected.DirectoryName == PetSettings.DefaultSkinDirectory, "default skin loads on new install");
                Assert(warning == null, "valid default needs no fallback warning");
            }
            settings.SkinDirectory = PetSettings.CompatibleSkinDirectory;
            settings.Normalize();
            using (Skin selected = settings.LoadStartupSkin(skinsRoot, out warning))
            {
                Assert(selected.DirectoryName == PetSettings.CompatibleSkinDirectory, "valid saved compatible skin is preserved");
                Assert(settings.SkinDirectory == PetSettings.CompatibleSkinDirectory && warning == null, "preserved selection has no warning");
            }
            settings.SkinDirectory = "missing-skin";
            using (Skin selected = settings.LoadStartupSkin(skinsRoot, out warning))
            {
                Assert(selected.DirectoryName == PetSettings.DefaultSkinDirectory, "missing saved skin prefers new default");
                Assert(settings.SkinDirectory == selected.DirectoryName && !String.IsNullOrEmpty(warning), "fallback updates setting and explains failure");
            }
            string fixture = Path.Combine(root, "fixture");
            Directory.CreateDirectory(fixture);
            SkinManifest original = GoodManifest(skinsRoot);
            foreach (string file in original.layers.Values)
                File.Copy(Path.Combine(Path.Combine(skinsRoot, PetSettings.CompatibleSkinDirectory), file), Path.Combine(fixture, file));
            WriteManifest(fixture, original);
            settings.SkinDirectory = "fixture";
            settings.Normalize();
            using (Skin selected = settings.LoadStartupSkin(root, out warning))
            {
                Assert(selected.DirectoryName == "fixture" && settings.SkinDirectory == "fixture", "valid custom saved skin is preserved");
                Assert(warning == null, "valid custom saved skin needs no warning");
            }
            string compatible = Path.Combine(root, PetSettings.CompatibleSkinDirectory);
            Directory.CreateDirectory(compatible);
            foreach (string file in original.layers.Values)
                File.Copy(Path.Combine(fixture, file), Path.Combine(compatible, file));
            WriteManifest(compatible, original);
            settings.SkinDirectory = PetSettings.DefaultSkinDirectory;
            using (Skin selected = settings.LoadStartupSkin(root, out warning))
            {
                Assert(selected.DirectoryName == PetSettings.CompatibleSkinDirectory, "missing new default uses compatible skin");
                Assert(settings.SkinDirectory == selected.DirectoryName && !String.IsNullOrEmpty(warning), "compatible fallback updates setting and warns");
            }
            string brokenDefault = Path.Combine(root, PetSettings.DefaultSkinDirectory);
            Directory.CreateDirectory(brokenDefault);
            File.WriteAllText(Path.Combine(brokenDefault, "skin.json"), "{}", new UTF8Encoding(false));
            settings.SkinDirectory = "missing-skin";
            using (Skin selected = settings.LoadStartupSkin(root, out warning))
            {
                Assert(selected.DirectoryName == PetSettings.CompatibleSkinDirectory, "broken new default also falls back to compatible skin");
                Assert(warning.Contains(PetSettings.DefaultSkinDirectory) && warning.Contains("missing-skin"), "fallback warning identifies failed candidates");
            }
            string empty = Path.Combine(root, "empty");
            Directory.CreateDirectory(empty);
            settings.SkinDirectory = "missing-skin";
            Reject(delegate { using (Skin selected = settings.LoadStartupSkin(empty, out warning)) {} }, "no available skin produces a clear failure");
            Assert(settings.SkinDirectory == "missing-skin", "total load failure does not overwrite saved selection");
        }
        public static int Main(string[] args)
        {
            if (args.Length != 1) { Console.Error.WriteLine("Usage: CoreTests <project-root>"); return 2; }
            string project = Path.GetFullPath(args[0]);
            string root = Path.Combine(Path.GetTempPath(), "whalegirl-coretests-" + Guid.NewGuid().ToString("N"));
            string expectedRoot = Path.GetFullPath(root);
            try
            {
                foreach (char key in "QWERTASDFGZXCVB12345")
                    Assert(KeyboardHook.ClassifyVirtualKey(key) == KeyAction.Left, "left VK " + (int)key);
                foreach (char key in "YUIOPHJKLNM67890")
                    Assert(KeyboardHook.ClassifyVirtualKey(key) == KeyAction.Right, "right VK " + (int)key);
                Assert(KeyboardHook.ClassifyVirtualKey(0x20) == KeyAction.Space, "space is a distinct both-hands event");
                Assert(KeyboardHook.ClassifyVirtualKey(0x0D) == KeyAction.Enter, "enter is a distinct both-hands event");
                foreach (int key in new int[] {0xBA,0xBB,0xBC,0xBD,0xBE,0xBF,0xDB,0xDC,0xDD,0xDE,0x08,0x2E,0x2D,0x24,0x23,0x21,0x22,0x25,0x26,0x27,0x28,0x60,0x69,0x6A,0x6B,0x6D,0x6E,0x6F})
                    Assert(KeyboardHook.ClassifyVirtualKey(key) == KeyAction.Right, "symbol/editor VK " + key);
                foreach (int key in new int[] {0xC0,0xE2,0x09})
                    Assert(KeyboardHook.ClassifyVirtualKey(key) == KeyAction.Left, "left special VK " + key);
                foreach (int key in new int[] {0,-1,0x10,0x11,0x12,0x5B,0x5C,0x70,0x1B})
                    Assert(KeyboardHook.ClassifyVirtualKey(key) == KeyAction.None, "ignored modifier/system VK " + key);
                using (KeyboardHook hook = new KeyboardHook())
                {
                    hook.Enabled = false;
                    Assert(!hook.Consume().Any, "disabled hook has no queued actions");
                }
                foreach (string bad in new string[] {null,"",".","..","../evil","x/y","x\\y","C:x","bad.","bad "})
                    Assert(!SkinLoader.IsDirectoryName(bad), "reject unsafe directory name");
                Assert(SkinLoader.IsDirectoryName("whale-girl"), "accept normal compatible skin directory");
                Assert(SkinLoader.IsDirectoryName("deepseek-chan"), "accept normal default skin directory");
                Assert(SkinLoader.LayerNames.Length == 10, "standard interface requires ten layers");
                string skinsRoot = Path.Combine(project,"skins");
                CheckSkin(skinsRoot, PetSettings.DefaultSkinDirectory);
                CheckSkin(skinsRoot, PetSettings.CompatibleSkinDirectory);
                CheckStartupSelection(skinsRoot, root);
                string fixture = Path.Combine(root,"fixture");
                Directory.CreateDirectory(Path.Combine(fixture,"sub"));
                SkinManifest badManifest = GoodManifest(skinsRoot);
                badManifest.width=320; WriteManifest(fixture,badManifest);
                Reject(delegate { SkinLoader.ValidateManifest(root,"fixture"); }, "reject wrong declared dimensions");
                badManifest=GoodManifest(skinsRoot);badManifest.layers.Remove("face");WriteManifest(fixture,badManifest);
                Reject(delegate { SkinLoader.ValidateManifest(root,"fixture"); }, "reject incomplete skin");
                foreach (string badPath in new string[] {"../body.png","sub/../body.png","/tmp/body.png","C:\\body.png"})
                {
                    badManifest=GoodManifest(skinsRoot);badManifest.layers["body"]=badPath;WriteManifest(fixture,badManifest);
                    Reject(delegate { SkinLoader.ValidateManifest(root,"fixture"); }, "reject layer traversal or absolute path");
                }
                File.Copy(Path.Combine(fixture,"body.png"),Path.Combine(fixture,"body.svg"));
                badManifest=GoodManifest(skinsRoot);badManifest.layers["body"]="body.svg";WriteManifest(fixture,badManifest);
                Reject(delegate { SkinLoader.ValidateManifest(root,"fixture"); }, "reject non-PNG extension");
                WriteManifest(fixture,GoodManifest(skinsRoot));
                using (Bitmap tiny = new Bitmap(32,32)) tiny.Save(Path.Combine(fixture,"body.png"),ImageFormat.Png);
                Reject(delegate { using (Skin skin = SkinLoader.Load(root,"fixture")) {} }, "reject actual image dimensions");
                using (Bitmap jpeg = new Bitmap(640,640)) jpeg.Save(Path.Combine(fixture,"body.png"),ImageFormat.Jpeg);
                Reject(delegate { using (Skin skin = SkinLoader.Load(root,"fixture")) {} }, "reject disguised non-PNG image");
                Console.WriteLine("PASS: " + assertions + " assertions; VK classification, both skins and all ten layers, transparent corners, premultiplied alpha, distinct hand poses toward each keyboard, saved skin choices and startup fallbacks, file handles and invalid skin rejection. No Windows APIs invoked.");
                return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
            finally
            {
                string verified = Path.GetFullPath(root);
                if (verified == expectedRoot && Path.GetFileName(verified).StartsWith("whalegirl-coretests-",StringComparison.Ordinal)
                    && Path.GetDirectoryName(verified) == Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)
                    && Directory.Exists(verified)) Directory.Delete(verified,true);
            }
        }
    }
}
