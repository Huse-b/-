using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace WhaleGirl
{
    internal sealed partial class PetForm
    {
        private void CreateTray()
        {
            try { trayIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { trayIcon = null; }
            if (trayIcon == null) trayIcon = (Icon)SystemIcons.Application.Clone();
            trayMenu = new ContextMenuStrip();
            followItem = AddMenuAction(trayMenu.Items, "暂停跟随", ToggleFollow);
            clickThroughItem = AddMenuAction(trayMenu.Items, "鼠标穿透", delegate { SetClickThrough(!settings.ClickThrough, true); });
            trayMenu.Items.Add(new ToolStripSeparator());

            sizeItem = new ToolStripMenuItem("大小");
            foreach (int pixels in new int[] { 240, 320, 400 })
            {
                ToolStripMenuItem item = new ToolStripMenuItem(pixels + " × " + pixels);
                item.Tag = pixels;
                item.Click += delegate(object sender, EventArgs e)
                {
                    int value = (int)((ToolStripMenuItem)sender).Tag;
                    RunUiAction(delegate { SetDisplaySize(value); });
                };
                sizeItem.DropDownItems.Add(item);
            }
            trayMenu.Items.Add(sizeItem);
            opacityItem = new ToolStripMenuItem("透明度");
            foreach (int percent in new int[] { 65, 85, 100 })
            {
                ToolStripMenuItem item = new ToolStripMenuItem(percent + "%");
                item.Tag = percent;
                item.Click += delegate(object sender, EventArgs e)
                {
                    int value = (int)((ToolStripMenuItem)sender).Tag;
                    RunUiAction(delegate { SetOpacityPercent(value); });
                };
                opacityItem.DropDownItems.Add(item);
            }
            trayMenu.Items.Add(opacityItem);
            topmostItem = AddMenuAction(trayMenu.Items, "置顶", delegate
            {
                TopMost = !settings.AlwaysOnTop;
                settings.AlwaysOnTop = TopMost;
                RefreshMenuChecks();
                SaveSettings(false);
            });
            effectsItem = AddMenuAction(trayMenu.Items, "特效（泡泡 / 水花）", delegate
            {
                settings.EffectsEnabled = !settings.EffectsEnabled;
                if (!settings.EffectsEnabled) particles.Clear();
                RefreshMenuChecks();
                SaveSettings(false);
            });
            soundItem = AddMenuAction(trayMenu.Items, "声音（默认关闭）", ToggleSound);
            skinsItem = new ToolStripMenuItem("更换皮肤");
            trayMenu.Items.Add(skinsItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            AddMenuAction(trayMenu.Items, "重置位置 / 恢复拖动", ResetPosition);
            ToolStripMenuItem hotkeyHint = new ToolStripMenuItem("Ctrl+Alt+W 穿透 · Ctrl+Alt+P 暂停");
            hotkeyHint.Enabled = false;
            trayMenu.Items.Add(hotkeyHint);
            AddMenuAction(trayMenu.Items, "退出", Close);
            trayMenu.Opening += delegate(object sender, CancelEventArgs e)
            {
                RefreshSkinChoices();
                RefreshMenuChecks();
            };
            ContextMenuStrip = trayMenu;
            tray = new NotifyIcon();
            tray.Icon = trayIcon;
            tray.Text = "Deepseek Chan · 小鲸";
            tray.ContextMenuStrip = trayMenu;
            tray.DoubleClick += delegate { RunUiAction(ResetPosition); };
        }

        private ToolStripMenuItem AddMenuAction(ToolStripItemCollection items, string text, Action action)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += delegate { RunUiAction(action); };
            items.Add(item);
            return item;
        }

        private void RefreshMenuChecks()
        {
            if (followItem == null) return;
            followItem.Text = keyboard.Installed ? "暂停跟随" : "启用按键跟随（重试）";
            followItem.Checked = keyboard.Installed && !settings.FollowEnabled;
            clickThroughItem.Checked = settings.ClickThrough;
            topmostItem.Checked = settings.AlwaysOnTop;
            effectsItem.Checked = settings.EffectsEnabled;
            soundItem.Checked = settings.SoundEnabled;
            foreach (ToolStripMenuItem item in sizeItem.DropDownItems)
                item.Checked = (int)item.Tag == settings.DisplaySize;
            foreach (ToolStripMenuItem item in opacityItem.DropDownItems)
                item.Checked = (int)item.Tag == settings.OpacityPercent;
            if (tray != null)
                tray.Text = "Deepseek Chan · 小鲸" + (!settings.FollowEnabled ? "（已暂停）" : "")
                    + (settings.ClickThrough ? "（穿透）" : "");
        }

        private void RefreshSkinChoices()
        {
            while (skinsItem.DropDownItems.Count > 0)
            {
                ToolStripItem old = skinsItem.DropDownItems[0];
                skinsItem.DropDownItems.RemoveAt(0);
                old.Dispose();
            }
            List<SkinChoice> choices;
            try { choices = SkinLoader.Discover(skinsRoot); }
            catch (Exception) { choices = new List<SkinChoice>(); }
            foreach (SkinChoice choice in choices)
            {
                ToolStripMenuItem item = new ToolStripMenuItem(choice.Name.Replace("&", "&&"));
                item.Tag = choice.DirectoryName;
                item.Checked = String.Equals(choice.DirectoryName, settings.SkinDirectory, StringComparison.OrdinalIgnoreCase);
                item.Click += delegate(object sender, EventArgs e)
                {
                    string directory = (string)((ToolStripMenuItem)sender).Tag;
                    RunUiAction(delegate { ChangeSkin(directory); });
                };
                skinsItem.DropDownItems.Add(item);
            }
            if (choices.Count == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem("未发现可用皮肤（检查 skins 目录）");
                empty.Enabled = false;
                skinsItem.DropDownItems.Add(empty);
            }
        }

        private void ToggleFollow()
        {
            if (!keyboard.Installed)
            {
                int error;
                if (!keyboard.Install(out error))
                    throw new Win32Exception(error, "无法安装全局键盘钩子。");
                settings.FollowEnabled = true;
            }
            else settings.FollowEnabled = !settings.FollowEnabled;
            keyboard.Enabled = settings.FollowEnabled;
            keyboard.Consume();
            leftUntil = rightUntil = happyUntil = 0;
            particles.Clear();
            RefreshMenuChecks();
            SaveSettings(false);
        }

        private void SetDisplaySize(int pixels)
        {
            if (pixels == settings.DisplaySize && !renderFault) return;
            LayeredSurface replacement = new LayeredSurface(pixels);
            LayeredSurface previous = surface;
            int oldSize = settings.DisplaySize;
            Point oldLocation = Location;
            try
            {
                surface = replacement;
                settings.DisplaySize = pixels;
                ClientSize = new Size(pixels, pixels);
                NormalizePosition(false);
                RenderFrame(clock.Elapsed.TotalMilliseconds);
            }
            catch
            {
                surface = previous;
                settings.DisplaySize = oldSize;
                ClientSize = new Size(oldSize, oldSize);
                Location = oldLocation;
                replacement.Dispose();
                throw;
            }
            if (previous != null) previous.Dispose();
            renderFault = false;
            animationTimer.Start();
            RefreshMenuChecks();
            SaveSettings(false);
        }

        private void SetOpacityPercent(int percent)
        {
            int previous = settings.OpacityPercent;
            try
            {
                settings.OpacityPercent = percent;
                RenderFrame(clock.Elapsed.TotalMilliseconds);
            }
            catch { settings.OpacityPercent = previous; throw; }
            RefreshMenuChecks();
            SaveSettings(false);
        }

        private void ChangeSkin(string directoryName)
        {
            if (String.Equals(directoryName, settings.SkinDirectory, StringComparison.OrdinalIgnoreCase)) return;
            Skin replacement = SkinLoader.Load(skinsRoot, directoryName);
            Skin previous = skin;
            string previousDirectory = settings.SkinDirectory;
            try
            {
                skin = replacement;
                settings.SkinDirectory = directoryName;
                RenderFrame(clock.Elapsed.TotalMilliseconds);
            }
            catch
            {
                skin = previous;
                settings.SkinDirectory = previousDirectory;
                replacement.Dispose();
                throw;
            }
            previous.Dispose();
            particles.Clear();
            SaveSettings(false);
        }

        private void ToggleSound()
        {
            if (!settings.SoundEnabled && sound == null) sound = new SoundFeedback();
            settings.SoundEnabled = !settings.SoundEnabled;
            if (!settings.SoundEnabled && sound != null) sound.Stop();
            RefreshMenuChecks();
            SaveSettings(false);
        }
    }
}
