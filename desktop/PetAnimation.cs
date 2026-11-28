using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WhaleGirl
{
    internal sealed partial class PetForm
    {
        private enum Mood { Active, Idle, Drowsy, Asleep }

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
            internal string Text;
            internal float Phase;
        }

        // Idle progression is driven only by the time of the last key event; no key identity is kept.
        private const double IdleAfterMs = 15000;
        private const double DrowsyAfterMs = 60000;
        private const double AsleepAfterMs = 150000;
        private const double WakeSurpriseMs = 650;
        private const double HoverSmileMs = 700;
        private const double HoverSmileCooldownMs = 8000;
        private const double CursorStillMs = 3000;
        // Head centre and the sprite pivot, in 640 canvas units.
        private const float HeadX = 320f;
        private const float HeadY = 250f;
        private const float PivotY = 600f;
        private const float HoverRadiusX = 150f;
        private const float HoverRadiusY = 160f;
        private const float GazeReach = 6f;
        private const float MaximumTilt = 4f;
        private const float SpringStiffness = 140f;
        private const float SpringDamping = 12f;
        private const float SquashStiffness = 220f;
        private const float SquashDamping = 9f;

        private readonly Random random = new Random();
        private readonly List<Particle> particles = new List<Particle>();
        private double leftUntil;
        private double rightUntil;
        private double happyUntil;
        private double blinkUntil;
        private double nextBlink = 2800;
        private double previousFrameTime;
        private double previousSoundTime = -1000;
        private double lastInputTime;
        private double lastCursorMove;
        private double nextLookAround;
        private double nextSleepGlyph;
        private double lastHoverSmile = -HoverSmileCooldownMs;
        private Point lastCursor;
        private Mood mood = Mood.Active;
        private float lookX;
        private float lookY;
        private float breathPhase;
        private float breathPeriod = 2800f;
        private float breathAmplitude = 3f;
        private float gazeX;
        private float gazeY;
        private float springX;
        private float springY;
        private float springVelocityX;
        private float springVelocityY;
        private float squash;
        private float squashVelocity;
        private Font emoteFont;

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
                if (activity.Any) NoteInput(now);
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
                    // Keys of one kind played back to back are throttled; a different kind always sounds.
                    SoundFeedback.Cue? cue = activity.Enter != 0 ? SoundFeedback.Cue.Enter
                        : activity.Space != 0 ? SoundFeedback.Cue.Space
                        : (activity.Left != 0 || activity.Right != 0) ? SoundFeedback.Cue.Key : (SoundFeedback.Cue?)null;
                    if (cue.HasValue && now - previousSoundTime >= 70)
                    {
                        previousSoundTime = now;
                        PlayCue(cue.Value);
                    }
                }
                bool lively = settings.LivelyEnabled;
                UpdateMood(now, lively);
                UpdateBreathing(deltaSeconds);
                UpdateGaze(now, lively, deltaSeconds);
                UpdateBlink(now);
                UpdateSprings(deltaSeconds, lively);
                if (mood == Mood.Asleep && lively && settings.EffectsEnabled && now >= nextSleepGlyph)
                {
                    SpawnEmote("z", now);
                    nextSleepGlyph = now + 1500 + random.Next(900);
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
                    else if (particle.Text != null) particle.Phase += deltaSeconds * 5f;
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

        private void NoteInput(double now)
        {
            // Key input after a doze startles her awake.
            if (now - lastInputTime > DrowsyAfterMs)
            {
                // Waking from a doze is shown on screen only; a sound here would interrupt
                // someone who simply paused typing and started again.
                happyUntil = now + WakeSurpriseMs;
                if (settings.EffectsEnabled) SpawnEmote("!", now);
            }
            lastInputTime = now;
        }

        private void PlayCue(SoundFeedback.Cue cue)
        {
            if (!settings.SoundEnabled) return;
            try
            {
                // Creating the object loads the audio device, so it is deferred until the first sound.
                if (sound == null) sound = new SoundFeedback(settings.VolumePercent);
                sound.Play(cue);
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

        private void UpdateMood(double now, bool lively)
        {
            Mood next = Mood.Active;
            if (lively && settings.FollowEnabled && keyboard.Installed)
            {
                double idle = now - lastInputTime;
                if (idle >= AsleepAfterMs) next = Mood.Asleep;
                else if (idle >= DrowsyAfterMs) next = Mood.Drowsy;
                else if (idle >= IdleAfterMs) next = Mood.Idle;
            }
            if (next == mood) return;
            mood = next;
            if (next == Mood.Idle) nextLookAround = now + 800;
            if (next == Mood.Asleep) nextSleepGlyph = now + 600;
        }

        private void UpdateBreathing(float deltaSeconds)
        {
            float period = 2800f;
            float amplitude = 3f;
            if (mood == Mood.Drowsy) { period = 4200f; amplitude = 5f; }
            else if (mood == Mood.Asleep) { period = 5200f; amplitude = 6f; }
            float blend = Math.Min(1f, deltaSeconds * 3f);
            breathPeriod += (period - breathPeriod) * blend;
            breathAmplitude += (amplitude - breathAmplitude) * blend;
            breathPhase = (float)((breathPhase + deltaSeconds * 2000.0 * Math.PI / breathPeriod) % (Math.PI * 2000.0));
        }

        private void UpdateGaze(double now, bool lively, float deltaSeconds)
        {
            float targetX = 0f;
            float targetY = 0f;
            if (lively && !dragging)
            {
                if (mood == Mood.Drowsy) targetY = 4f;
                else if (mood != Mood.Asleep)
                {
                    float dx;
                    float dy;
                    Point cursor = Control.MousePosition;
                    if (cursor != lastCursor) { lastCursor = cursor; lastCursorMove = now; }
                    if (mood == Mood.Idle && now - lastCursorMove > CursorStillMs)
                    {
                        // Nothing is happening: look around on her own.
                        if (now >= nextLookAround)
                        {
                            lookX = (float)random.NextDouble() * 2f - 1f;
                            lookY = ((float)random.NextDouble() - 0.4f) * 0.8f;
                            nextLookAround = now + 2200 + random.Next(2800);
                        }
                        dx = lookX * 400f;
                        dy = lookY * 400f;
                    }
                    else
                    {
                        // The head centre in screen pixels, mapped back to canvas units.
                        float scale = settings.DisplaySize / (float)Skin.CanvasSize;
                        dx = (cursor.X - (Location.X + HeadX * scale)) / scale;
                        dy = (cursor.Y - (Location.Y + HeadY * scale)) / scale;
                    }
                    float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (distance > 1f)
                    {
                        float reach = Math.Min(1f, distance / 360f);
                        targetX = dx / distance * reach * GazeReach;
                        targetY = dy / distance * reach * GazeReach * 0.5f;
                    }
                }
            }
            float blend = Math.Min(1f, deltaSeconds * 6f);
            gazeX += (targetX - gazeX) * blend;
            gazeY += (targetY - gazeY) * blend;
        }

        private void UpdateBlink(double now)
        {
            if (mood == Mood.Asleep || now < nextBlink) return;
            bool drowsy = mood == Mood.Drowsy;
            blinkUntil = now + (drowsy ? 260 : 115);
            nextBlink = now + (drowsy ? 1500 : 2800) + random.Next(drowsy ? 2600 : 2800);
        }

        private void UpdateSprings(float deltaSeconds, bool lively)
        {
            if (!lively)
            {
                springX = springY = springVelocityX = springVelocityY = squash = squashVelocity = 0f;
                return;
            }
            springVelocityX += (-SpringStiffness * springX - SpringDamping * springVelocityX) * deltaSeconds;
            springVelocityY += (-SpringStiffness * springY - SpringDamping * springVelocityY) * deltaSeconds;
            springX += springVelocityX * deltaSeconds;
            springY += springVelocityY * deltaSeconds;
            squashVelocity += (-SquashStiffness * squash - SquashDamping * squashVelocity) * deltaSeconds;
            squash += squashVelocity * deltaSeconds;
        }

        // A transformed DrawImage (fractional shift or rotation) forces GDI+ onto a slow
        // software path that costs a full CPU core at 30 fps. So the sprite is composed
        // in a margin buffer with those transforms, then blitted to the window on whole
        // pixels. The buffer must outlive the Graphics that wraps it.
        private Bitmap spriteBuffer;
        private int spriteMargin = 24;
        private int lastPoseKey = int.MinValue;
        private string lastFaceKey, lastLeftKey, lastRightKey;

        private void RenderFrame(double now)
        {
            if (surface == null || skin == null || !IsHandleCreated) return;
            int size = settings.DisplaySize;
            float scale = size / (float)Skin.CanvasSize;
            Dictionary<string, Bitmap> layers = skin.GetScaled(size);
            int margin = spriteMargin;
            int width = size + margin * 2;
            if (spriteBuffer == null || spriteBuffer.Width != width)
            {
                if (spriteBuffer != null) spriteBuffer.Dispose();
                spriteBuffer = new Bitmap(width, width, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }
            // Everything below is in whole device pixels; sub-pixel motion is invisible at
            // this sprite size and a fractional offset is exactly what triggers the slow path.
            int shiftX = (int)Math.Round((gazeX + springX) * scale);
            int shiftY = (int)Math.Round((gazeY + springY) * scale + Math.Sin(breathPhase) * breathAmplitude);
            float tilt = gazeX * 0.3f - springX * 0.22f;
            if (Math.Abs(tilt) < 0.15f) tilt = 0f;
            if (tilt > MaximumTilt) tilt = MaximumTilt;
            if (tilt < -MaximumTilt) tilt = -MaximumTilt;
            float flatten = Math.Abs(squash) > 0.002f ? squash : 0f;
            bool transformed = tilt != 0f || flatten != 0f;
            string faceKey = now < happyUntil ? "happy" : (now < blinkUntil || mood == Mood.Asleep) ? "blink" : "face";
            string leftKey = dragging || now >= leftUntil ? "leftUp" : "leftDown";
            string rightKey = dragging || now >= rightUntil ? "rightUp" : "rightDown";
            // Quantise the pose: the sprite is only re-composed when the lean actually changes
            // by a visible step, so a still mouse reuses the previous composed buffer instead
            // of paying for a rotated draw on every frame.
            int poseKey = transformed ? (int)Math.Round(tilt * 20f) * 1000 + (int)Math.Round(flatten * 50f) : 0;
            bool poseChanged = poseKey != lastPoseKey || faceKey != lastFaceKey || leftKey != lastLeftKey || rightKey != lastRightKey;
            lastPoseKey = poseKey; lastFaceKey = faceKey; lastLeftKey = leftKey; lastRightKey = rightKey;

            surface.BeginFrame();
            Graphics graphics = surface.Graphics;
            if (transformed)
            {
                // Compose the leaning sprite off-screen, then place it with a whole-pixel blit.
                if (poseChanged)
                {
                using (Graphics buffer = Graphics.FromImage(spriteBuffer))
                {
                    buffer.CompositingMode = CompositingMode.SourceCopy;
                    buffer.Clear(Color.Transparent);
                    buffer.CompositingMode = CompositingMode.SourceOver;
                    buffer.CompositingQuality = CompositingQuality.HighSpeed;
                    buffer.SmoothingMode = SmoothingMode.HighSpeed;
                    buffer.InterpolationMode = InterpolationMode.Bilinear;
                    buffer.PixelOffsetMode = PixelOffsetMode.None;
                    buffer.TranslateTransform(HeadX * scale + margin, PivotY * scale + margin);
                    buffer.RotateTransform(tilt);
                    buffer.ScaleTransform(1f + flatten * 0.6f, 1f - flatten);
                    buffer.TranslateTransform(-HeadX * scale - margin, -PivotY * scale - margin);
                    DrawLayer(buffer, layers["tail"], margin, margin, size);
                    DrawLayer(buffer, layers["body"], margin, margin, size);
                    DrawLayer(buffer, layers[faceKey], margin, margin, size);
                    DrawLayer(buffer, layers["keyboard"], margin, margin, size);
                    DrawLayer(buffer, layers[leftKey], margin, margin, size);
                    DrawLayer(buffer, layers[rightKey], margin, margin, size);
                }
                }
                graphics.DrawImageUnscaled(spriteBuffer, shiftX - margin, shiftY - margin);
            }
            else
            {
                DrawLayer(graphics, layers["tail"], shiftX, shiftY, size);
                DrawLayer(graphics, layers["body"], shiftX, shiftY, size);
                DrawLayer(graphics, layers[faceKey], shiftX, shiftY, size);
                DrawLayer(graphics, layers["keyboard"], shiftX, shiftY, size);
                DrawLayer(graphics, layers[leftKey], shiftX, shiftY, size);
                DrawLayer(graphics, layers[rightKey], shiftX, shiftY, size);
            }
            if (settings.EffectsEnabled && particles.Count > 0)
            {
                // Particles and glyphs are laid out in canvas units.
                // They are few and small, so they keep anti-aliased quality while layers use the fast path.
                GraphicsState particleState = graphics.Save();
                graphics.ScaleTransform(scale, scale);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                DrawParticles(graphics, now);
                graphics.Restore(particleState);
            }
            surface.Present(Handle, Location, settings.OpacityPercent);
        }

        private static void DrawLayer(Graphics graphics, Bitmap layer, int x, int y, int size)
        {
            // The explicit source rectangle avoids image-DPI metadata changing dimensions.
            graphics.DrawImage(layer, new Rectangle(x, y, size, size), 0, 0, size, size, GraphicsUnit.Pixel);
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

        private void SpawnEmote(string text, double now)
        {
            if (particles.Count >= 48) particles.RemoveAt(0);
            Particle particle = new Particle();
            particle.Text = text;
            bool sleeping = text == "z";
            particle.X = sleeping ? 468 : 428;
            particle.Y = sleeping ? 124 : 70;
            particle.VelocityX = sleeping ? 10 : 0;
            particle.VelocityY = sleeping ? -30 : -75;
            particle.Duration = sleeping ? 2200 : 900;
            particle.Born = now;
            particles.Add(particle);
        }

        private void DrawParticles(Graphics graphics, double now)
        {
            foreach (Particle particle in particles)
            {
                double remaining = Math.Max(0, 1.0 - (now - particle.Born) / particle.Duration);
                if (particle.Text != null)
                {
                    // A font failure must only drop the glyph, never stop the animation.
                    try { DrawEmote(graphics, particle, remaining); }
                    catch (Exception) { particle.Duration = 0; }
                    continue;
                }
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

        private void DrawEmote(Graphics graphics, Particle particle, double remaining)
        {
            int alpha = (int)(255 * Math.Min(1.0, remaining * 2.5));
            if (alpha <= 0) return;
            if (emoteFont == null)
                emoteFont = new Font(FontFamily.GenericSansSerif, 40f, FontStyle.Bold, GraphicsUnit.Pixel);
            PointF origin = new PointF(particle.X + (float)Math.Sin(particle.Phase) * 7f, particle.Y);
            using (GraphicsPath path = new GraphicsPath())
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
            using (Pen outline = new Pen(Color.FromArgb(alpha, 58, 78, 160), 5f))
            {
                path.AddString(particle.Text, emoteFont.FontFamily, (int)emoteFont.Style, emoteFont.Size,
                    origin, StringFormat.GenericTypographic);
                outline.LineJoin = LineJoin.Round;
                graphics.DrawPath(outline, path);
                graphics.FillPath(fill, path);
            }
        }

        private void BeginDrag(double now)
        {
            lastInputTime = now;
            // Lifted off the keyboard: a small upward tug on the body.
            springVelocityY -= 90f;
            PlayCue(SoundFeedback.Cue.Startle);
        }

        private void DragMoved(Point previous, Point current)
        {
            // The sprite trails behind the window while it is carried.
            float scale = Skin.CanvasSize / (float)settings.DisplaySize;
            springX = Limit(springX - (current.X - previous.X) * scale * 0.45f, 18f);
            springY = Limit(springY - (current.Y - previous.Y) * scale * 0.45f, 18f);
        }

        private void EndDrag(double now)
        {
            lastInputTime = now;
            // Landing: squash once, then spring back.
            squashVelocity += 1.8f;
            PlayCue(SoundFeedback.Cue.Land);
        }

        private static float Limit(float value, float maximum)
        {
            if (value > maximum) return maximum;
            if (value < -maximum) return -maximum;
            return value;
        }

        private bool OverHead(Point cursor)
        {
            float scale = settings.DisplaySize / (float)Skin.CanvasSize;
            float x = ((cursor.X - Location.X) / scale - HeadX) / HoverRadiusX;
            float y = ((cursor.Y - Location.Y) / scale - 230f) / HoverRadiusY;
            return x * x + y * y <= 1f;
        }

        private void RespondToHover(Point cursor, double now)
        {
            if (!settings.LivelyEnabled || settings.ClickThrough || !OverHead(cursor)) return;
            if (mood == Mood.Drowsy || mood == Mood.Asleep) lastInputTime = now;
            if (now - lastHoverSmile >= HoverSmileCooldownMs)
            {
                // Silent on purpose: the pointer crosses the head on the way to the taskbar,
                // so a sound here plays without the user asking for anything.
                lastHoverSmile = now;
                happyUntil = now + HoverSmileMs;
            }
        }
    }
}
