using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WhaleGirl
{
    internal sealed partial class PetForm
    {
        private sealed class Particle
        {
            internal float X;
            internal float Y;
            internal float VelocityX;
            internal float VelocityY;
            internal float Radius;
            internal double Born;
            internal double Duration;
            internal bool Splash;
        }

        private readonly Random random = new Random();
        private readonly List<Particle> particles = new List<Particle>();
        private double leftUntil;
        private double rightUntil;
        private double happyUntil;
        private double blinkUntil;
        private double nextBlink = 2800;
        private double previousFrameTime;
        private double previousSoundTime = -1000;

        private void OnAnimationTick(object sender, EventArgs e)
        {
            if (closing) return;
            try
            {
                double now = clock.Elapsed.TotalMilliseconds;
                float deltaSeconds = (float)Math.Max(0, Math.Min(0.1, (now - previousFrameTime) / 1000.0));
                previousFrameTime = now;
                if (displayLayoutPending && !dragging)
                {
                    displayLayoutPending = false;
                    ClientSize = new Size(settings.DisplaySize, settings.DisplaySize);
                    NormalizePosition(false);
                    SaveSettings(false);
                }
                KeyboardActivity activity = keyboard.Consume();
                if (settings.FollowEnabled && keyboard.Installed)
                {
                    if (activity.Left != 0 || activity.Space != 0 || activity.Enter != 0) leftUntil = now + 110;
                    if (activity.Right != 0 || activity.Space != 0 || activity.Enter != 0) rightUntil = now + 110;
                    if (activity.Space != 0 && settings.EffectsEnabled) SpawnParticles(false, 4, now);
                    if (activity.Enter != 0)
                    {
                        happyUntil = now + 650;
                        if (settings.EffectsEnabled) SpawnParticles(true, 8, now);
                    }
                    if (activity.Any && settings.SoundEnabled && now - previousSoundTime >= 90)
                    {
                        previousSoundTime = now;
                        try
                        {
                            if (sound == null) sound = new SoundFeedback();
                            sound.Play();
                        }
                        catch (Exception)
                        {
                            settings.SoundEnabled = false;
                            if (sound != null) { sound.Dispose(); sound = null; }
                            RefreshMenuChecks();
                            SaveSettings(false);
                            ShowNotice("当前音频设备无法播放提示音，已关闭声音。", System.Windows.Forms.ToolTipIcon.Warning);
                        }
                    }
                }
                if (now >= nextBlink)
                {
                    blinkUntil = now + 115;
                    nextBlink = now + 2800 + random.Next(2800);
                }
                for (int index = particles.Count - 1; index >= 0; index--)
                {
                    Particle particle = particles[index];
                    if (now - particle.Born >= particle.Duration)
                    {
                        particles.RemoveAt(index);
                        continue;
                    }
                    particle.X += particle.VelocityX * deltaSeconds;
                    particle.Y += particle.VelocityY * deltaSeconds;
                    if (particle.Splash) particle.VelocityY += 180 * deltaSeconds;
                }
                RenderFrame(now);
            }
            catch (Exception error)
            {
                renderFault = true;
                animationTimer.Stop();
                ShowNotice("动画已停止：" + error.Message + "。可在托盘选择重置位置重试。", System.Windows.Forms.ToolTipIcon.Error);
            }
        }

        private void RenderFrame(double now)
        {
            if (surface == null || skin == null || !IsHandleCreated) return;
            surface.BeginFrame();
            Graphics graphics = surface.Graphics;
            GraphicsState spriteState = graphics.Save();
            try
            {
                float breathing = (float)Math.Sin(now * Math.PI * 2.0 / 2800.0) * 3.0f;
                graphics.TranslateTransform(0, breathing);
                DrawLayer(graphics, "tail");
                DrawLayer(graphics, "body");
                DrawLayer(graphics, now < happyUntil ? "happy" : now < blinkUntil ? "blink" : "face");
                DrawLayer(graphics, "keyboard");
                DrawLayer(graphics, now < leftUntil ? "leftDown" : "leftUp");
                DrawLayer(graphics, now < rightUntil ? "rightDown" : "rightUp");
            }
            finally { graphics.Restore(spriteState); }
            if (settings.EffectsEnabled) DrawParticles(graphics, now);
            surface.Present(Handle, Location, settings.OpacityPercent);
        }

        private void DrawLayer(Graphics graphics, string key)
        {
            // The explicit source rectangle avoids image-DPI metadata changing dimensions.
            graphics.DrawImage(skin[key], new Rectangle(0, 0, Skin.CanvasSize, Skin.CanvasSize),
                0, 0, Skin.CanvasSize, Skin.CanvasSize, GraphicsUnit.Pixel);
        }

        private void SpawnParticles(bool splash, int count, double now)
        {
            for (int index = 0; index < count; index++)
            {
                if (particles.Count >= 48) particles.RemoveAt(0);
                Particle particle = new Particle();
                particle.Splash = splash;
                particle.X = 320 + random.Next(-85, 86);
                particle.Y = splash ? 451 : 441;
                particle.Radius = splash ? random.Next(3, 7) : random.Next(7, 15);
                particle.VelocityX = splash ? random.Next(-105, 106) : random.Next(-15, 16);
                particle.VelocityY = splash ? random.Next(-135, -55) : random.Next(-75, -34);
                particle.Born = now;
                particle.Duration = splash ? 850 : 1300 + random.Next(700);
                particles.Add(particle);
            }
        }

        private void DrawParticles(Graphics graphics, double now)
        {
            foreach (Particle particle in particles)
            {
                double remaining = Math.Max(0, 1.0 - (now - particle.Born) / particle.Duration);
                int alpha = (int)(185 * remaining);
                float radius = particle.Radius;
                RectangleF bounds = new RectangleF(particle.X - radius, particle.Y - radius,
                    radius * 2, radius * (particle.Splash ? 2.7f : 2.0f));
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha / 3, 130, 222, 255)))
                using (Pen outline = new Pen(Color.FromArgb(alpha, 124, 223, 255), 1.8f))
                {
                    graphics.FillEllipse(fill, bounds);
                    graphics.DrawEllipse(outline, bounds);
                }
                if (!particle.Splash)
                {
                    using (SolidBrush shine = new SolidBrush(Color.FromArgb(alpha, 235, 252, 255)))
                        graphics.FillEllipse(shine, particle.X - radius * 0.42f, particle.Y - radius * 0.48f,
                            Math.Max(2, radius * 0.35f), Math.Max(2, radius * 0.35f));
                }
            }
        }
    }
}
