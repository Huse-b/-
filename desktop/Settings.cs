using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace WhaleGirl
{
    internal sealed class PetSettings
    {
        internal const string DefaultSkinDirectory = "deepseek-chan";
        internal const string CompatibleSkinDirectory = "whale-girl";
        internal const int LowVolume = 35;
        internal const int MediumVolume = 70;
        internal const int HighVolume = 100;

        public int DisplaySize { get; set; }
        public int OpacityPercent { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool FollowEnabled { get; set; }
        public bool ClickThrough { get; set; }
        public bool EffectsEnabled { get; set; }
        public bool LivelyEnabled { get; set; }
        public bool SoundEnabled { get; set; }
        public int VolumePercent { get; set; }
        public string SkinDirectory { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public bool HasPosition { get; set; }
        public bool FirstRunComplete { get; set; }

        public PetSettings()
        {
            DisplaySize = 320;
            OpacityPercent = 100;
            AlwaysOnTop = true;
            FollowEnabled = true;
            EffectsEnabled = true;
            LivelyEnabled = true;
            SoundEnabled = false;
            VolumePercent = PetSettings.MediumVolume;
            SkinDirectory = DefaultSkinDirectory;
        }

        internal Skin LoadStartupSkin(string skinsRoot, out string warning)
        {
            warning = null;
            string[] candidates = { SkinDirectory, DefaultSkinDirectory, CompatibleSkinDirectory };
            string failures = null;
            for (int index = 0; index < candidates.Length; index++)
            {
                string candidate = candidates[index];
                bool alreadyTried = false;
                for (int previous = 0; previous < index; previous++)
                    if (String.Equals(candidate, candidates[previous], StringComparison.OrdinalIgnoreCase)) alreadyTried = true;
                if (alreadyTried) continue;
                Skin selected;
                try { selected = SkinLoader.Load(skinsRoot, candidate); }
                catch (Exception error)
                {
                    string failure = candidate + "：" + error.Message;
                    failures = failures == null ? failure : failures + "\n" + failure;
                    continue;
                }
                SkinDirectory = candidate;
                if (failures != null) warning = "选定的皮肤无法加载，已切换至“" + selected.Name + "”：\n" + failures;
                return selected;
            }
            throw new InvalidDataException("没有可用的桌宠皮肤。请检查 skins 目录中的 deepseek-chan 和 whale-girl：\n" + failures);
        }

        internal void Normalize()
        {
            if (DisplaySize != 240 && DisplaySize != 320 && DisplaySize != 400) DisplaySize = 320;
            if (OpacityPercent != 65 && OpacityPercent != 85 && OpacityPercent != 100) OpacityPercent = 100;
            // Older settings files have no volume; anything unknown falls back to the middle level.
            if (VolumePercent != LowVolume && VolumePercent != MediumVolume && VolumePercent != HighVolume)
                VolumePercent = MediumVolume;
            if (!SkinLoader.IsDirectoryName(SkinDirectory)) SkinDirectory = DefaultSkinDirectory;
            if (X < -1000000 || X > 1000000 || Y < -1000000 || Y > 1000000) HasPosition = false;
        }
    }

    internal static class SettingsStore
    {
        private const int MaximumJsonLength = 65536;

        internal static string SettingsPath
        {
            get
            {
                string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (String.IsNullOrEmpty(root)) throw new IOException("无法确定本机应用数据目录。");
                return Path.Combine(Path.Combine(root, "WhaleGirl"), "settings.json");
            }
        }

        internal static PetSettings Load(out string warning)
        {
            warning = null;
            try
            {
                string path = SettingsPath;
                if (!File.Exists(path)) return new PetSettings();
                if (new FileInfo(path).Length > MaximumJsonLength) throw new InvalidDataException("设置文件过大。");
                JavaScriptSerializer serializer = CreateSerializer();
                PetSettings settings = serializer.Deserialize<PetSettings>(File.ReadAllText(path, Encoding.UTF8));
                if (settings == null) throw new InvalidDataException("设置文件为空。");
                settings.Normalize();
                return settings;
            }
            catch (Exception error)
            {
                warning = "设置未能读取，已使用默认值：" + error.Message;
                return new PetSettings();
            }
        }

        internal static bool Save(PetSettings settings, out string errorMessage)
        {
            errorMessage = null;
            string temporary = null;
            try
            {
                settings.Normalize();
                string path = SettingsPath;
                string directory = Path.GetDirectoryName(path);
                Directory.CreateDirectory(directory);
                // The temporary file is in the same directory, so rename/replace remains atomic.
                temporary = Path.Combine(directory, "settings." + Guid.NewGuid().ToString("N") + ".tmp");
                string json = CreateSerializer().Serialize(settings);
                using (FileStream stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                temporary = null;
                return true;
            }
            catch (Exception error)
            {
                errorMessage = error.Message;
                return false;
            }
            finally
            {
                if (temporary != null)
                {
                    // This is only the uniquely named file created by this invocation.
                    try { if (File.Exists(temporary)) File.Delete(temporary); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        internal static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = MaximumJsonLength;
            serializer.RecursionLimit = 16;
            return serializer;
        }
    }
}
