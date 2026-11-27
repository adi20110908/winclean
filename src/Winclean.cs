using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

[assembly: AssemblyTitle("Winclean")]
[assembly: AssemblyDescription("Portable Windows application removal and leftovers cleaner")]
[assembly: AssemblyCompany("Winclean contributors")]
[assembly: AssemblyProduct("Winclean")]
[assembly: AssemblyVersion("5.4.0.0")]
[assembly: AssemblyFileVersion("5.4.0.0")]

namespace Winclean
{
    internal static class AppPreferences
    {
        private static readonly string DirectoryPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Winclean");
        private static readonly string AccentFile = Path.Combine(DirectoryPath, "accent.cfg");
        private static readonly string UserFile = Path.Combine(DirectoryPath, "user.cfg");
        private static readonly KeyValuePair<string, Color>[] Accents = new KeyValuePair<string, Color>[] {
            new KeyValuePair<string, Color>("Blue", Color.FromArgb(59, 130, 246)),
            new KeyValuePair<string, Color>("Green", Color.FromArgb(34, 197, 94)),
            new KeyValuePair<string, Color>("Aqua", Color.FromArgb(6, 182, 212)),
            new KeyValuePair<string, Color>("Red", Color.FromArgb(239, 68, 68)),
            new KeyValuePair<string, Color>("Purple", Color.FromArgb(168, 85, 247)),
            new KeyValuePair<string, Color>("Yellow", Color.FromArgb(234, 179, 8)),
            new KeyValuePair<string, Color>("White", Color.FromArgb(226, 232, 240)),
            new KeyValuePair<string, Color>("Gray", Color.FromArgb(148, 163, 184)),
            new KeyValuePair<string, Color>("Light Blue", Color.FromArgb(96, 165, 250)),
            new KeyValuePair<string, Color>("Light Green", Color.FromArgb(74, 222, 128)),
            new KeyValuePair<string, Color>("Light Aqua", Color.FromArgb(34, 211, 238)),
            new KeyValuePair<string, Color>("Light Red", Color.FromArgb(248, 113, 113)),
            new KeyValuePair<string, Color>("Light Purple", Color.FromArgb(192, 132, 252)),
            new KeyValuePair<string, Color>("Light Yellow", Color.FromArgb(250, 204, 21)),
            new KeyValuePair<string, Color>("Bright White", Color.FromArgb(255, 255, 255))
        };

        public static string DataDirectory { get { return DirectoryPath; } }
        public static string AccentName { get; private set; }
        public static string UserName { get; private set; }
        public static Color Accent { get { return Accents.First(item => item.Key == (String.IsNullOrEmpty(AccentName) ? "Light Aqua" : AccentName)).Value; } }
        public static string[] AccentNames { get { return Accents.Select(item => item.Key).ToArray(); } }
        public static Color GetAccentColor(string name) { return Accents.First(item => item.Key == name).Value; }

        public static void Load()
        {
            try { AccentName = File.Exists(AccentFile) ? File.ReadAllText(AccentFile, Encoding.UTF8).Trim() : "Light Aqua"; }
            catch { AccentName = "Light Aqua"; }
            if (!Accents.Any(item => item.Key == AccentName)) AccentName = "Light Aqua";
            try { UserName = File.Exists(UserFile) ? File.ReadAllText(UserFile, Encoding.UTF8).Trim() : Environment.UserName; }
            catch { UserName = Environment.UserName; }
            if (String.IsNullOrWhiteSpace(UserName)) UserName = Environment.UserName;
        }

        public static void SetAccent(string value)
        {
            if (!Accents.Any(item => item.Key == value)) throw new ArgumentException("Choose an accent from the available list.", "value");
            AccentName = value;
            Save(AccentFile, AccentName);
        }

        public static void SetUserName(string value)
        {
            UserName = (value ?? "").Trim();
            if (UserName.Length == 0) UserName = Environment.UserName;
            if (UserName.Length > 40) UserName = UserName.Substring(0, 40);
            Save(UserFile, UserName);
        }

        private static void Save(string path, string value)
        {
            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(path, value, Encoding.UTF8);
        }
    }

    internal static class UiTheme
    {
        public static readonly Color Background = Color.FromArgb(11, 17, 32);
        public static readonly Color Chrome = Color.FromArgb(15, 23, 42);
        public static readonly Color Surface = Color.FromArgb(21, 31, 50);
        public static readonly Color SurfaceHover = Color.FromArgb(28, 42, 66);
        public static readonly Color SurfacePressed = Color.FromArgb(35, 51, 79);
        public static readonly Color Elevated = Color.FromArgb(30, 41, 59);
        public static readonly Color ElevatedHover = Color.FromArgb(41, 55, 78);
        public static readonly Color Border = Color.FromArgb(38, 52, 73);
        public static readonly Color BorderStrong = Color.FromArgb(56, 73, 99);
        public static readonly Color Text = Color.FromArgb(241, 245, 249);
        public static readonly Color Muted = Color.FromArgb(148, 163, 184);
        public static readonly Color Subtle = Color.FromArgb(100, 116, 139);
        public static readonly Color Danger = Color.FromArgb(239, 68, 68);
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);
        public static readonly Color Success = Color.FromArgb(34, 197, 94);

        public static Color AccentText
        {
            get
            {
                Color lightText = Color.FromArgb(248, 250, 252);
                double accent = RelativeLuminance(AppPreferences.Accent);
                double darkContrast = (accent + 0.05) / (RelativeLuminance(Background) + 0.05);
                double lightContrast = (RelativeLuminance(lightText) + 0.05) / (accent + 0.05);
                return darkContrast >= lightContrast ? Background : lightText;
            }
        }

        private static double RelativeLuminance(Color color)
        {
            Func<double, double> linearize = delegate(double channel)
            {
                channel /= 255.0;
                return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
            };
            return 0.2126 * linearize(color.R) + 0.7152 * linearize(color.G) + 0.0722 * linearize(color.B);
        }

        public static Color Blend(Color background, Color foreground, double amount)
        {
            double t = Math.Max(0.0, Math.Min(1.0, amount));
            int r = (int)Math.Round(background.R + (foreground.R - background.R) * t);
            int g = (int)Math.Round(background.G + (foreground.G - background.G) * t);
            int b = (int)Math.Round(background.B + (foreground.B - background.B) * t);
            return Color.FromArgb(255, Math.Max(0, Math.Min(255, r)), Math.Max(0, Math.Min(255, g)), Math.Max(0, Math.Min(255, b)));
        }

        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                path.AddRectangle(new Rectangle(bounds.X, bounds.Y, Math.Max(1, bounds.Width), Math.Max(1, bounds.Height)));
                return path;
            }
            int maxRadius = Math.Min(bounds.Width, bounds.Height) / 2;
            int r = Math.Max(1, Math.Min(radius, maxRadius));
            int d = r * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void ConfigureForm(Form form)
        {
            form.BackColor = Background;
            form.ForeColor = Text;
            form.Font = new Font("Segoe UI", 9.25F);
            ApplyDarkTitleBar(form);
        }

        public static void ApplyDarkTitleBar(Form form)
        {
            if (form == null) return;
            EventHandler apply = delegate
            {
                try
                {
                    if (!form.IsHandleCreated) return;
                    int useDark = 1;
                    if (DwmSetWindowAttribute(form.Handle, 20, ref useDark, 4) != 0)
                        DwmSetWindowAttribute(form.Handle, 19, ref useDark, 4);
                }
                catch { }
            };
            form.HandleCreated += apply;
            if (form.IsHandleCreated) apply(form, EventArgs.Empty);
        }

        public static void DrawVectorIcon(Graphics g, string iconKey, Rectangle bounds, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = bounds.X;
            float y = bounds.Y;
            float w = bounds.Width;
            float h = bounds.Height;
            float cx = x + w * 0.5f;
            float cy = y + h * 0.5f;

            using (var pen = new Pen(color, 1.65f))
            using (var brush = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (iconKey)
                {
                    case "logo":
                        var shield = new PointF[] {
                            new PointF(cx, y + h * 0.1f),
                            new PointF(x + w * 0.85f, y + h * 0.25f),
                            new PointF(x + w * 0.82f, y + h * 0.58f),
                            new PointF(cx, y + h * 0.9f),
                            new PointF(x + w * 0.18f, y + h * 0.58f),
                            new PointF(x + w * 0.15f, y + h * 0.25f)
                        };
                        g.DrawPolygon(pen, shield);
                        g.DrawLine(pen, cx - w * 0.14f, cy, cx - w * 0.02f, cy + h * 0.12f);
                        g.DrawLine(pen, cx - w * 0.02f, cy + h * 0.12f, cx + w * 0.18f, cy - h * 0.12f);
                        break;

                    case "temp":
                        g.DrawLine(pen, cx, y + h * 0.14f, cx, y + h * 0.44f);
                        g.DrawLine(pen, cx, y + h * 0.56f, cx, y + h * 0.86f);
                        g.DrawLine(pen, x + w * 0.14f, cy, x + w * 0.44f, cy);
                        g.DrawLine(pen, x + w * 0.56f, cy, x + w * 0.86f, cy);
                        g.DrawLine(pen, x + w * 0.24f, y + h * 0.24f, x + w * 0.39f, y + h * 0.39f);
                        g.DrawLine(pen, x + w * 0.61f, y + h * 0.61f, x + w * 0.76f, y + h * 0.76f);
                        g.DrawLine(pen, x + w * 0.76f, y + h * 0.24f, x + w * 0.61f, y + h * 0.39f);
                        g.DrawLine(pen, x + w * 0.39f, y + h * 0.61f, x + w * 0.24f, y + h * 0.76f);
                        break;

                    case "browser":
                        g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                        g.DrawEllipse(pen, x + w * 0.34f, y + h * 0.14f, w * 0.32f, h * 0.72f);
                        g.DrawLine(pen, x + w * 0.16f, cy, x + w * 0.84f, cy);
                        break;

                    case "update":
                        g.DrawLine(pen, cx, y + h * 0.16f, cx, y + h * 0.66f);
                        g.DrawLine(pen, cx - w * 0.18f, y + h * 0.48f, cx, y + h * 0.68f);
                        g.DrawLine(pen, cx + w * 0.18f, y + h * 0.48f, cx, y + h * 0.68f);
                        g.DrawLine(pen, x + w * 0.2f, y + h * 0.82f, x + w * 0.8f, y + h * 0.82f);
                        break;

                    case "trash":
                        g.DrawLine(pen, x + w * 0.2f, y + h * 0.28f, x + w * 0.8f, y + h * 0.28f);
                        g.DrawLine(pen, x + w * 0.38f, y + h * 0.18f, x + w * 0.62f, y + h * 0.18f);
                        g.DrawRectangle(pen, x + w * 0.27f, y + h * 0.28f, w * 0.46f, h * 0.56f);
                        g.DrawLine(pen, x + w * 0.42f, y + h * 0.42f, x + w * 0.42f, y + h * 0.72f);
                        g.DrawLine(pen, x + w * 0.58f, y + h * 0.42f, x + w * 0.58f, y + h * 0.72f);
                        break;

                    case "chart":
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.82f, x + w * 0.84f, y + h * 0.82f);
                        g.DrawRectangle(pen, x + w * 0.22f, y + h * 0.52f, w * 0.14f, h * 0.30f);
                        g.DrawRectangle(pen, x + w * 0.43f, y + h * 0.28f, w * 0.14f, h * 0.54f);
                        g.DrawRectangle(pen, x + w * 0.64f, y + h * 0.40f, w * 0.14f, h * 0.42f);
                        break;

                    case "layers":
                        g.DrawPolygon(pen, new PointF[] {
                            new PointF(cx, y + h * 0.16f),
                            new PointF(x + w * 0.84f, y + h * 0.34f),
                            new PointF(cx, y + h * 0.52f),
                            new PointF(x + w * 0.16f, y + h * 0.34f)
                        });
                        g.DrawLines(pen, new PointF[] {
                            new PointF(x + w * 0.16f, y + h * 0.54f),
                            new PointF(cx, y + h * 0.70f),
                            new PointF(x + w * 0.84f, y + h * 0.54f)
                        });
                        g.DrawLines(pen, new PointF[] {
                            new PointF(x + w * 0.16f, y + h * 0.70f),
                            new PointF(cx, y + h * 0.86f),
                            new PointF(x + w * 0.84f, y + h * 0.70f)
                        });
                        break;

                    case "package":
                        g.DrawRectangle(pen, x + w * 0.2f, y + h * 0.28f, w * 0.6f, h * 0.54f);
                        g.DrawLine(pen, x + w * 0.2f, y + h * 0.46f, x + w * 0.8f, y + h * 0.46f);
                        g.DrawLine(pen, cx, y + h * 0.28f, cx, y + h * 0.82f);
                        g.DrawLine(pen, x + w * 0.32f, y + h * 0.18f, x + w * 0.68f, y + h * 0.18f);
                        break;

                    case "star":
                        g.DrawLine(pen, cx, y + h * 0.18f, cx, y + h * 0.82f);
                        g.DrawLine(pen, x + w * 0.18f, cy, x + w * 0.82f, cy);
                        g.DrawEllipse(pen, x + w * 0.26f, y + h * 0.26f, w * 0.48f, h * 0.48f);
                        break;

                    case "disk":
                        g.DrawRectangle(pen, x + w * 0.16f, y + h * 0.28f, w * 0.68f, h * 0.44f);
                        g.DrawLine(pen, x + w * 0.26f, y + h * 0.58f, x + w * 0.48f, y + h * 0.58f);
                        g.FillEllipse(brush, x + w * 0.68f, y + h * 0.52f, 3.5f, 3.5f);
                        break;

                    case "workflow":
                        var bolt = new PointF[] {
                            new PointF(x + w * 0.54f, y + h * 0.12f),
                            new PointF(x + w * 0.24f, y + h * 0.54f),
                            new PointF(x + w * 0.49f, y + h * 0.54f),
                            new PointF(x + w * 0.44f, y + h * 0.88f),
                            new PointF(x + w * 0.76f, y + h * 0.44f),
                            new PointF(x + w * 0.51f, y + h * 0.44f)
                        };
                        g.DrawPolygon(pen, bolt);
                        break;

                    case "repair":
                        g.DrawPolygon(pen, new PointF[] {
                            new PointF(cx, y + h * 0.12f),
                            new PointF(x + w * 0.84f, y + h * 0.26f),
                            new PointF(x + w * 0.80f, y + h * 0.60f),
                            new PointF(cx, y + h * 0.88f),
                            new PointF(x + w * 0.20f, y + h * 0.60f),
                            new PointF(x + w * 0.16f, y + h * 0.26f)
                        });
                        g.DrawLine(pen, cx, y + h * 0.34f, cx, y + h * 0.64f);
                        g.DrawLine(pen, cx - w * 0.15f, y + h * 0.49f, cx + w * 0.15f, y + h * 0.49f);
                        break;

                    case "heart":
                        g.DrawRectangle(pen, x + w * 0.16f, y + h * 0.22f, w * 0.68f, h * 0.56f);
                        g.DrawLines(pen, new PointF[] {
                            new PointF(x + w * 0.24f, cy),
                            new PointF(x + w * 0.38f, cy),
                            new PointF(x + w * 0.46f, y + h * 0.34f),
                            new PointF(x + w * 0.54f, y + h * 0.66f),
                            new PointF(x + w * 0.62f, cy),
                            new PointF(x + w * 0.76f, cy)
                        });
                        break;

                    case "memory":
                        g.DrawRectangle(pen, x + w * 0.28f, y + h * 0.28f, w * 0.44f, h * 0.44f);
                        g.DrawLine(pen, x + w * 0.40f, y + h * 0.15f, x + w * 0.40f, y + h * 0.28f);
                        g.DrawLine(pen, x + w * 0.60f, y + h * 0.15f, x + w * 0.60f, y + h * 0.28f);
                        g.DrawLine(pen, x + w * 0.40f, y + h * 0.72f, x + w * 0.40f, y + h * 0.85f);
                        g.DrawLine(pen, x + w * 0.60f, y + h * 0.72f, x + w * 0.60f, y + h * 0.85f);
                        g.DrawLine(pen, x + w * 0.15f, y + h * 0.40f, x + w * 0.28f, y + h * 0.40f);
                        g.DrawLine(pen, x + w * 0.15f, y + h * 0.60f, x + w * 0.28f, y + h * 0.60f);
                        g.DrawLine(pen, x + w * 0.72f, y + h * 0.40f, x + w * 0.85f, y + h * 0.40f);
                        g.DrawLine(pen, x + w * 0.72f, y + h * 0.60f, x + w * 0.85f, y + h * 0.60f);
                        break;

                    case "restore":
                        g.DrawArc(pen, x + w * 0.18f, y + h * 0.18f, w * 0.64f, h * 0.64f, -210, 270);
                        g.DrawLine(pen, x + w * 0.18f, y + h * 0.24f, x + w * 0.18f, y + h * 0.44f);
                        g.DrawLine(pen, x + w * 0.18f, y + h * 0.44f, x + w * 0.36f, y + h * 0.44f);
                        g.DrawLine(pen, cx, y + h * 0.36f, cx, cy);
                        g.DrawLine(pen, cx, cy, cx + w * 0.16f, cy + h * 0.12f);
                        break;

                    case "info":
                        g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f);
                        g.FillEllipse(brush, cx - 1.5f, y + h * 0.30f, 3.0f, 3.0f);
                        g.DrawLine(pen, cx, y + h * 0.44f, cx, y + h * 0.70f);
                        break;

                    case "network":
                        g.DrawArc(pen, x + w * 0.14f, y + h * 0.24f, w * 0.72f, h * 0.72f, 225, 90);
                        g.DrawArc(pen, x + w * 0.28f, y + h * 0.40f, w * 0.44f, h * 0.44f, 225, 90);
                        g.FillEllipse(brush, cx - 2.2f, y + h * 0.72f, 4.4f, 4.4f);
                        break;

                    case "driver":
                        g.DrawLine(pen, x + w * 0.20f, y + h * 0.30f, x + w * 0.80f, y + h * 0.30f);
                        g.DrawLine(pen, x + w * 0.20f, cy, x + w * 0.80f, cy);
                        g.DrawLine(pen, x + w * 0.20f, y + h * 0.70f, x + w * 0.80f, y + h * 0.70f);
                        g.FillEllipse(brush, x + w * 0.32f, y + h * 0.22f, 4.8f, 4.8f);
                        g.FillEllipse(brush, x + w * 0.58f, y + h * 0.42f, 4.8f, 4.8f);
                        g.FillEllipse(brush, x + w * 0.38f, y + h * 0.62f, 4.8f, 4.8f);
                        break;

                    case "lock":
                        g.DrawArc(pen, x + w * 0.32f, y + h * 0.16f, w * 0.36f, h * 0.38f, 180, 180);
                        g.DrawRectangle(pen, x + w * 0.22f, y + h * 0.42f, w * 0.56f, h * 0.42f);
                        g.FillEllipse(brush, cx - 2.0f, y + h * 0.58f, 4.0f, 4.0f);
                        break;

                    case "log":
                        g.DrawRectangle(pen, x + w * 0.22f, y + h * 0.16f, w * 0.56f, h * 0.68f);
                        g.DrawLine(pen, x + w * 0.33f, y + h * 0.34f, x + w * 0.67f, y + h * 0.34f);
                        g.DrawLine(pen, x + w * 0.33f, cy, x + w * 0.67f, cy);
                        g.DrawLine(pen, x + w * 0.33f, y + h * 0.66f, x + w * 0.56f, y + h * 0.66f);
                        break;

                    case "warning":
                        g.DrawPolygon(pen, new PointF[] {
                            new PointF(cx, y + h * 0.16f),
                            new PointF(x + w * 0.86f, y + h * 0.82f),
                            new PointF(x + w * 0.14f, y + h * 0.82f)
                        });
                        g.DrawLine(pen, cx, y + h * 0.40f, cx, y + h * 0.60f);
                        g.FillEllipse(brush, cx - 1.5f, y + h * 0.68f, 3.0f, 3.0f);
                        break;

                    case "error":
                        g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f);
                        g.DrawLine(pen, x + w * 0.36f, y + h * 0.36f, x + w * 0.64f, y + h * 0.64f);
                        g.DrawLine(pen, x + w * 0.64f, y + h * 0.36f, x + w * 0.36f, y + h * 0.64f);
                        break;

                    case "question":
                        g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f);
                        g.DrawArc(pen, x + w * 0.36f, y + h * 0.28f, w * 0.28f, h * 0.24f, 180, 230);
                        g.DrawLine(pen, cx, y + h * 0.52f, cx, y + h * 0.58f);
                        g.FillEllipse(brush, cx - 1.5f, y + h * 0.67f, 3.0f, 3.0f);
                        break;

                    default:
                        g.DrawEllipse(pen, x + w * 0.20f, y + h * 0.20f, w * 0.60f, h * 0.60f);
                        break;
                }
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }

    internal sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    internal sealed class DoubleBufferedTableLayoutPanel : TableLayoutPanel
    {
        public DoubleBufferedTableLayoutPanel()
        {
            DoubleBuffered = true;
        }
    }

    internal sealed class DoubleBufferedDataGridView : DataGridView
    {
        public DoubleBufferedDataGridView()
        {
            DoubleBuffered = true;
        }
    }

    internal enum ModernButtonKind
    {
        Primary,
        Secondary,
        Ghost,
        Danger
    }

    internal sealed class ModernButton : Control, IButtonControl
    {
        private bool hovered;
        private bool pressed;
        private bool isDefault;
        private ModernButtonKind kind = ModernButtonKind.Secondary;
        private int cornerRadius = 7;

        public ModernButtonKind Kind
        {
            get { return kind; }
            set { kind = value; Invalidate(); }
        }

        public int CornerRadius
        {
            get { return cornerRadius; }
            set { cornerRadius = value; Invalidate(); }
        }

        public DialogResult DialogResult { get; set; }

        public ModernButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold);
            Size = new Size(120, 36);
        }

        public void NotifyDefault(bool value)
        {
            if (isDefault != value)
            {
                isDefault = value;
                Invalidate();
            }
        }

        public void PerformClick()
        {
            if (Enabled && Visible) OnClick(EventArgs.Empty);
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            Form form = FindForm();
            if (form != null && DialogResult != DialogResult.None)
                form.DialogResult = DialogResult;
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) { pressed = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { pressed = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                e.Handled = true;
                PerformClick();
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent == null ? UiTheme.Background : Parent.BackColor;
            using (var clear = new SolidBrush(parentBg))
                e.Graphics.FillRectangle(clear, ClientRectangle);

            Rectangle rect = new Rectangle(1, 1, Math.Max(2, Width - 3), Math.Max(2, Height - 3));
            Color fill;
            Color border;
            Color fore;

            if (!Enabled)
            {
                fill = UiTheme.Blend(UiTheme.Surface, UiTheme.Elevated, 0.35);
                border = UiTheme.Border;
                fore = UiTheme.Subtle;
            }
            else if (kind == ModernButtonKind.Primary)
            {
                Color accent = AppPreferences.Accent;
                fill = pressed ? UiTheme.Blend(accent, Color.Black, 0.18) : (hovered ? UiTheme.Blend(accent, Color.White, 0.14) : accent);
                border = fill;
                fore = UiTheme.AccentText;
            }
            else if (kind == ModernButtonKind.Danger)
            {
                Color danger = UiTheme.Danger;
                fill = pressed ? UiTheme.Blend(danger, Color.Black, 0.2) : (hovered ? UiTheme.Blend(danger, Color.White, 0.12) : danger);
                border = fill;
                fore = Color.White;
            }
            else if (kind == ModernButtonKind.Ghost)
            {
                fill = pressed ? UiTheme.SurfacePressed : (hovered ? UiTheme.Elevated : parentBg);
                border = hovered ? UiTheme.Border : Color.Transparent;
                fore = hovered ? UiTheme.Text : UiTheme.Muted;
            }
            else
            {
                fill = pressed ? UiTheme.SurfacePressed : (hovered ? UiTheme.ElevatedHover : UiTheme.Elevated);
                border = hovered ? UiTheme.BorderStrong : (isDefault ? AppPreferences.Accent : UiTheme.BorderStrong);
                fore = UiTheme.Text;
            }

            using (var path = UiTheme.RoundedRect(rect, cornerRadius))
            {
                using (var bg = new SolidBrush(fill)) e.Graphics.FillPath(bg, path);
                if (border != Color.Transparent)
                {
                    using (var pen = new Pen(Focused && Enabled ? AppPreferences.Accent : border, 1f))
                        e.Graphics.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(e.Graphics, Text ?? "", Font, rect, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class NavButton : Control
    {
        private bool active;
        private bool hovered;
        private bool isSubNav;

        public bool Active
        {
            get { return active; }
            set { if (active != value) { active = value; Invalidate(); } }
        }

        public bool IsSubNav
        {
            get { return isSubNav; }
            set { isSubNav = value; Invalidate(); }
        }

        public NavButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            Size = new Size(124, 36);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent == null ? UiTheme.Chrome : Parent.BackColor;
            using (var clear = new SolidBrush(parentBg))
                e.Graphics.FillRectangle(clear, ClientRectangle);

            Color accent = AppPreferences.Accent;
            Rectangle rect = new Rectangle(1, 2, Math.Max(2, Width - 3), Math.Max(2, Height - 5));
            Color fill = active
                ? UiTheme.Blend(parentBg, accent, isSubNav ? 0.16 : 0.18)
                : (hovered && Enabled ? UiTheme.SurfaceHover : parentBg);

            if (fill != parentBg)
            {
                using (var path = UiTheme.RoundedRect(rect, isSubNav ? 7 : 8))
                using (var brush = new SolidBrush(fill))
                    e.Graphics.FillPath(brush, path);
            }

            if (Focused && Enabled)
            {
                using (var path = UiTheme.RoundedRect(rect, isSubNav ? 7 : 8))
                using (var pen = new Pen(UiTheme.BorderStrong, 1f))
                    e.Graphics.DrawPath(pen, path);
            }

            Color textColor = !Enabled ? UiTheme.Subtle : (active ? accent : (hovered ? UiTheme.Text : UiTheme.Muted));
            TextRenderer.DrawText(e.Graphics, Text ?? "", Font, rect, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (active)
            {
                int barWidth = Math.Min(rect.Width - 22, isSubNav ? 48 : 54);
                int barX = rect.X + (rect.Width - barWidth) / 2;
                Rectangle bar = new Rectangle(barX, Height - 3, Math.Max(16, barWidth), 3);
                using (var barPath = UiTheme.RoundedRect(bar, 2))
                using (var barBrush = new SolidBrush(accent))
                    e.Graphics.FillPath(barBrush, barPath);
            }
        }
    }

    internal sealed class ActionCard : Control
    {
        private bool hovered;
        private bool pressed;

        public string Title { get; set; }
        public string Description { get; set; }
        public string IconKey { get; set; }
        public string BadgeText { get; set; }
        public string BadgeTone { get; set; }
        public bool HighlightWorkflow { get; set; }

        public ActionCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9F);
            Margin = new Padding(0, 0, 12, 10);
            Height = 84;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) { pressed = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { pressed = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled) base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent == null ? UiTheme.Background : Parent.BackColor;
            using (var clear = new SolidBrush(parentBg))
                e.Graphics.FillRectangle(clear, ClientRectangle);

            Color accent = AppPreferences.Accent;
            Rectangle card = new Rectangle(1, 1, Math.Max(4, Width - 3), Math.Max(4, Height - 3));
            Color fill = !Enabled
                ? UiTheme.Blend(UiTheme.Background, UiTheme.Surface, 0.72)
                : (pressed ? UiTheme.SurfacePressed : (hovered ? UiTheme.SurfaceHover : UiTheme.Surface));
            Color border = !Enabled
                ? UiTheme.Border
                : ((hovered || Focused) ? UiTheme.Blend(UiTheme.BorderStrong, accent, 0.45) : (HighlightWorkflow ? UiTheme.Blend(UiTheme.Border, accent, 0.35) : UiTheme.Border));

            using (var path = UiTheme.RoundedRect(card, 10))
            {
                using (var bg = new SolidBrush(fill)) e.Graphics.FillPath(bg, path);
                if (HighlightWorkflow)
                {
                    e.Graphics.SetClip(path);
                    using (var strip = new SolidBrush(Enabled ? accent : UiTheme.Subtle))
                        e.Graphics.FillRectangle(strip, card.X, card.Y, 4, card.Height);
                    e.Graphics.ResetClip();
                }
                using (var pen = new Pen(border, 1f)) e.Graphics.DrawPath(pen, path);
            }

            Rectangle chip = new Rectangle(card.X + 14, card.Y + (card.Height - 38) / 2, 38, 38);
            Color chipAccent = HighlightWorkflow ? accent : (BadgeTone == "caution" ? UiTheme.Warning : accent);
            Color chipBg = UiTheme.Blend(fill, chipAccent, Enabled ? 0.14 : 0.06);
            using (var chipPath = UiTheme.RoundedRect(chip, 9))
            using (var chipBrush = new SolidBrush(chipBg))
                e.Graphics.FillPath(chipBrush, chipPath);
            UiTheme.DrawVectorIcon(e.Graphics, IconKey ?? "info", new Rectangle(chip.X + 8, chip.Y + 8, 22, 22), Enabled ? chipAccent : UiTheme.Subtle);

            int textLeft = chip.Right + 12;
            int chevronArea = 18;
            int rightEdge = card.Right - 12 - chevronArea;

            int badgeWidth = 0;
            if (!String.IsNullOrEmpty(BadgeText))
            {
                using (var badgeFont = new Font("Segoe UI Semibold", 7.25F, FontStyle.Bold))
                {
                    Size measured = TextRenderer.MeasureText(e.Graphics, BadgeText, badgeFont, new Size(140, 20), TextFormatFlags.NoPrefix);
                    badgeWidth = measured.Width + 8;
                    Color tone = GetBadgeToneColor(accent);
                    Rectangle badgeRect = new Rectangle(Math.Max(textLeft + 60, rightEdge - badgeWidth), card.Y + 11, badgeWidth, 19);
                    using (var badgePath = UiTheme.RoundedRect(badgeRect, 9))
                    using (var badgeBrush = new SolidBrush(UiTheme.Blend(fill, tone, Enabled ? 0.16 : 0.08)))
                        e.Graphics.FillPath(badgeBrush, badgePath);
                    TextRenderer.DrawText(e.Graphics, BadgeText, badgeFont, badgeRect, Enabled ? tone : UiTheme.Subtle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }

            int titleWidth = Math.Max(40, rightEdge - textLeft - (badgeWidth > 0 ? badgeWidth + 6 : 0));
            Rectangle titleRect = new Rectangle(textLeft, card.Y + 10, titleWidth, 21);
            using (var titleFont = new Font("Segoe UI Semibold", 9.75F, FontStyle.Bold))
            {
                Color titleColor = !Enabled ? UiTheme.Subtle : UiTheme.Text;
                TextRenderer.DrawText(e.Graphics, Title ?? "", titleFont, titleRect, titleColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            Rectangle descRect = new Rectangle(textLeft, card.Y + 34, Math.Max(40, rightEdge - textLeft), card.Height - 42);
            TextRenderer.DrawText(e.Graphics, Description ?? "", Font, descRect, Enabled ? UiTheme.Muted : UiTheme.Subtle, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            Color chevronColor = !Enabled ? UiTheme.Subtle : (hovered ? accent : UiTheme.Subtle);
            using (var pen = new Pen(chevronColor, 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                int cx = card.Right - 18;
                int cy = card.Y + card.Height / 2;
                e.Graphics.DrawLines(pen, new Point[] {
                    new Point(cx - 3, cy - 5),
                    new Point(cx + 2, cy),
                    new Point(cx - 3, cy + 5)
                });
            }
        }

        private Color GetBadgeToneColor(Color accent)
        {
            if (BadgeTone == "caution") return UiTheme.Warning;
            if (BadgeTone == "admin") return Color.FromArgb(148, 163, 184);
            if (BadgeTone == "readonly") return UiTheme.Success;
            return accent;
        }
    }

    internal sealed class ModernInputBox : Control
    {
        private readonly TextBox inner = new TextBox();
        private readonly Label placeholderLabel = new Label();
        private readonly Label clearLabel = new Label();
        private bool inputFocused;
        private string placeholderText = "";
        private bool showClearButton;

        public event EventHandler InputTextChanged;

        public string InputText
        {
            get { return inner.Text; }
            set { inner.Text = value ?? ""; UpdateOverlayVisibility(); }
        }

        public string PlaceholderText
        {
            get { return placeholderText; }
            set { placeholderText = value ?? ""; placeholderLabel.Text = placeholderText; UpdateOverlayVisibility(); }
        }

        public bool ShowClearButton
        {
            get { return showClearButton; }
            set { showClearButton = value; LayoutInner(); UpdateOverlayVisibility(); }
        }

        public bool UseSystemPasswordChar
        {
            get { return inner.UseSystemPasswordChar; }
            set { inner.UseSystemPasswordChar = value; }
        }

        public int MaxLength
        {
            get { return inner.MaxLength; }
            set { inner.MaxLength = value; }
        }

        public ModernInputBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 36;
            Width = 260;

            inner.BorderStyle = BorderStyle.None;
            inner.BackColor = UiTheme.Elevated;
            inner.ForeColor = UiTheme.Text;
            inner.Font = new Font("Segoe UI", 9.5F);
            inner.GotFocus += delegate { inputFocused = true; UpdateOverlayVisibility(); Invalidate(); };
            inner.LostFocus += delegate { inputFocused = false; UpdateOverlayVisibility(); Invalidate(); };
            inner.TextChanged += delegate
            {
                UpdateOverlayVisibility();
                if (InputTextChanged != null) InputTextChanged(this, EventArgs.Empty);
            };
            Controls.Add(inner);

            placeholderLabel.AutoSize = false;
            placeholderLabel.UseMnemonic = false;
            placeholderLabel.BackColor = UiTheme.Elevated;
            placeholderLabel.ForeColor = UiTheme.Subtle;
            placeholderLabel.Font = new Font("Segoe UI", 9.25F);
            placeholderLabel.TextAlign = ContentAlignment.MiddleLeft;
            placeholderLabel.Cursor = Cursors.IBeam;
            placeholderLabel.Click += delegate { FocusInput(); };
            Controls.Add(placeholderLabel);
            placeholderLabel.BringToFront();

            clearLabel.Text = "\u00D7";
            clearLabel.AutoSize = false;
            clearLabel.Size = new Size(22, 22);
            clearLabel.TextAlign = ContentAlignment.MiddleCenter;
            clearLabel.BackColor = UiTheme.Elevated;
            clearLabel.ForeColor = UiTheme.Muted;
            clearLabel.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            clearLabel.Cursor = Cursors.Hand;
            clearLabel.Visible = false;
            clearLabel.MouseEnter += delegate { clearLabel.ForeColor = UiTheme.Text; };
            clearLabel.MouseLeave += delegate { clearLabel.ForeColor = UiTheme.Muted; };
            clearLabel.Click += delegate { ClearInput(); FocusInput(); };
            Controls.Add(clearLabel);
            clearLabel.BringToFront();

            Resize += delegate { LayoutInner(); };
            Click += delegate { FocusInput(); };
            LayoutInner();
            UpdateOverlayVisibility();
        }

        public void FocusInput()
        {
            inner.Focus();
        }

        public void ClearInput()
        {
            inner.Clear();
        }

        private void UpdateOverlayVisibility()
        {
            clearLabel.Visible = showClearButton && inner.TextLength > 0 && Enabled;
            placeholderLabel.Visible = inner.TextLength == 0 && !String.IsNullOrEmpty(placeholderText);
        }

        private void LayoutInner()
        {
            int rightMargin = showClearButton ? 32 : 12;
            int top = Math.Max(4, (Height - inner.PreferredHeight) / 2);
            int width = Math.Max(40, Width - 12 - rightMargin);
            inner.SetBounds(12, top, width, inner.PreferredHeight);
            placeholderLabel.SetBounds(12, 3, width, Math.Max(18, Height - 6));
            clearLabel.Location = new Point(Math.Max(10, Width - 28), Math.Max(4, (Height - 22) / 2));
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            inner.Enabled = Enabled;
            UpdateOverlayVisibility();
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent == null ? UiTheme.Background : Parent.BackColor;
            using (var clear = new SolidBrush(parentBg))
                e.Graphics.FillRectangle(clear, ClientRectangle);

            Rectangle rect = new Rectangle(1, 1, Math.Max(2, Width - 3), Math.Max(2, Height - 3));
            Color fill = Enabled ? UiTheme.Elevated : UiTheme.Surface;
            inner.BackColor = fill;
            placeholderLabel.BackColor = fill;
            clearLabel.BackColor = fill;
            Color border = inputFocused ? AppPreferences.Accent : UiTheme.BorderStrong;

            using (var path = UiTheme.RoundedRect(rect, 8))
            using (var bg = new SolidBrush(fill))
            using (var pen = new Pen(border, inputFocused ? 1.5f : 1f))
            {
                e.Graphics.FillPath(bg, path);
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    internal sealed class AccentSwatchTile : Control
    {
        private bool hovered;
        private bool selected;

        public string AccentName { get; set; }
        public Color SwatchColor { get; set; }

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        public AccentSwatchTile()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.5F);
            Size = new Size(138, 52);
            Margin = new Padding(0, 0, 10, 10);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent == null ? UiTheme.Surface : Parent.BackColor;
            using (var clear = new SolidBrush(parentBg))
                e.Graphics.FillRectangle(clear, ClientRectangle);

            Rectangle card = new Rectangle(1, 1, Math.Max(4, Width - 3), Math.Max(4, Height - 3));
            Color fill = selected
                ? UiTheme.Blend(UiTheme.Elevated, SwatchColor, 0.14)
                : (hovered ? UiTheme.ElevatedHover : UiTheme.Elevated);
            Color border = selected ? SwatchColor : ((hovered || Focused) ? UiTheme.BorderStrong : UiTheme.Border);

            using (var path = UiTheme.RoundedRect(card, 8))
            using (var bg = new SolidBrush(fill))
            using (var pen = new Pen(border, selected ? 1.6f : 1f))
            {
                e.Graphics.FillPath(bg, path);
                e.Graphics.DrawPath(pen, path);
            }

            Rectangle dot = new Rectangle(card.X + 12, card.Y + (card.Height - 20) / 2, 20, 20);
            using (var dotPath = UiTheme.RoundedRect(dot, 6))
            using (var dotBrush = new SolidBrush(SwatchColor))
            using (var dotBorder = new Pen(Color.FromArgb(80, 255, 255, 255), 1f))
            {
                e.Graphics.FillPath(dotBrush, dotPath);
                e.Graphics.DrawPath(dotBorder, dotPath);
            }

            Rectangle labelRect = new Rectangle(dot.Right + 10, card.Y + 2, Math.Max(20, card.Right - dot.Right - 26), card.Height - 4);
            using (var font = new Font(selected ? "Segoe UI Semibold" : "Segoe UI", 8.75F, selected ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, AccentName ?? "", font, labelRect, selected ? UiTheme.Text : UiTheme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (selected)
            {
                using (var pen = new Pen(SwatchColor, 1.8f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    int cx = card.Right - 16;
                    int cy = card.Y + card.Height / 2;
                    e.Graphics.DrawLines(pen, new Point[] {
                        new Point(cx - 4, cy),
                        new Point(cx - 1, cy + 3),
                        new Point(cx + 5, cy - 3)
                    });
                }
            }
        }
    }

    internal sealed class BusyProgressBar : Control
    {
        private readonly Timer timer = new Timer();
        private bool active;
        private int offset;

        public bool Active
        {
            get { return active; }
            set
            {
                active = value;
                if (active)
                {
                    offset = 0;
                    timer.Start();
                }
                else
                {
                    timer.Stop();
                }
                Invalidate();
            }
        }

        public BusyProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 3;
            timer.Interval = 30;
            timer.Tick += delegate
            {
                offset = (offset + 14) % Math.Max(120, Width + 160);
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Stop();
                timer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var bg = new SolidBrush(UiTheme.Border))
                e.Graphics.FillRectangle(bg, ClientRectangle);

            if (!active) return;
            int barWidth = Math.Max(90, Width / 4);
            int x = offset - barWidth;
            using (var accentBrush = new SolidBrush(AppPreferences.Accent))
                e.Graphics.FillRectangle(accentBrush, x, 0, barWidth, Height);
        }
    }

    internal sealed class DarkMessageDialog : Form
    {
        private DarkMessageDialog(string title, string message, string iconKey, string primaryText, string secondaryText, bool primaryIsDanger, string codePreview)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            UiTheme.ConfigureForm(this);

            bool hasSecondary = !String.IsNullOrEmpty(secondaryText);
            bool hasCode = !String.IsNullOrEmpty(codePreview);
            int width = hasCode ? 580 : 500;

            var bodyText = new TextBox {
                Multiline = true,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = UiTheme.Background,
                ForeColor = UiTheme.Text,
                Font = new Font("Segoe UI", 9.5F),
                Text = (message ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n"),
                TabStop = false
            };

            int textHeight;
            using (Graphics g = CreateGraphics())
            {
                Size measured = TextRenderer.MeasureText(g, bodyText.Text, bodyText.Font, new Size(width - 96, 1000), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                textHeight = Math.Max(42, Math.Min(230, measured.Height + 12));
                bodyText.ScrollBars = measured.Height > 220 ? ScrollBars.Vertical : ScrollBars.None;
            }

            int codeHeight = hasCode ? 76 : 0;
            int totalHeight = 24 + 44 + textHeight + (hasCode ? codeHeight + 16 : 0) + 64 + 16;
            ClientSize = new Size(width, Math.Min(540, Math.Max(190, totalHeight)));

            var root = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = hasCode ? 4 : 3, Padding = new Padding(22, 20, 22, 18), BackColor = UiTheme.Background };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            if (hasCode) root.RowStyles.Add(new RowStyle(SizeType.Absolute, codeHeight + 12));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(root);

            var header = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
            var iconChip = new DoubleBufferedPanel { Size = new Size(34, 34), Location = new Point(0, 2), BackColor = UiTheme.Background };
            Color iconTone = primaryIsDanger || iconKey == "warning" ? UiTheme.Warning : (iconKey == "error" ? UiTheme.Danger : AppPreferences.Accent);
            iconChip.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, 33, 33);
                using (var path = UiTheme.RoundedRect(r, 8))
                using (var bg = new SolidBrush(UiTheme.Blend(UiTheme.Background, iconTone, 0.16)))
                    e.Graphics.FillPath(bg, path);
                UiTheme.DrawVectorIcon(e.Graphics, iconKey ?? "info", new Rectangle(7, 7, 19, 19), iconTone);
            };
            var titleLabel = new Label {
                Text = title,
                Font = new Font("Segoe UI Semibold", 12.5F, FontStyle.Bold),
                ForeColor = UiTheme.Text,
                AutoEllipsis = true,
                Location = new Point(46, 5),
                Size = new Size(width - 96, 28)
            };
            header.Controls.Add(iconChip);
            header.Controls.Add(titleLabel);
            root.Controls.Add(header, 0, 0);

            var msgHost = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(46, 4, 0, 6), BackColor = UiTheme.Background };
            bodyText.Dock = DockStyle.Fill;
            msgHost.Controls.Add(bodyText);
            root.Controls.Add(msgHost, 0, 1);

            int nextRow = 2;
            if (hasCode)
            {
                var codeContainer = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(46, 4, 0, 8), BackColor = UiTheme.Background };
                var codeBoxWrap = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 8, 10, 8), BackColor = UiTheme.Surface };
                codeBoxWrap.Paint += delegate(object sender, PaintEventArgs e)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, codeBoxWrap.Width - 1, codeBoxWrap.Height - 1), 8))
                    using (var pen = new Pen(UiTheme.Border, 1f))
                        e.Graphics.DrawPath(pen, path);
                };
                var codeText = new TextBox {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ReadOnly = true,
                    BorderStyle = BorderStyle.None,
                    BackColor = UiTheme.Surface,
                    ForeColor = UiTheme.Muted,
                    Font = new Font("Consolas", 8.75F),
                    ScrollBars = ScrollBars.Vertical,
                    Text = codePreview
                };
                codeBoxWrap.Controls.Add(codeText);
                codeContainer.Controls.Add(codeBoxWrap);
                root.Controls.Add(codeContainer, 0, nextRow++);
            }

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.Background };
            var primary = new ModernButton {
                Text = String.IsNullOrEmpty(primaryText) ? "OK" : primaryText,
                Kind = primaryIsDanger ? ModernButtonKind.Danger : ModernButtonKind.Primary,
                Width = 120,
                Height = 36,
                DialogResult = DialogResult.OK,
                Margin = new Padding(10, 0, 0, 0)
            };
            buttons.Controls.Add(primary);

            if (hasSecondary)
            {
                var secondary = new ModernButton {
                    Text = secondaryText,
                    Kind = ModernButtonKind.Secondary,
                    Width = 104,
                    Height = 36,
                    DialogResult = DialogResult.Cancel,
                    Margin = new Padding(0)
                };
                buttons.Controls.Add(secondary);
                CancelButton = secondary;
                if (!primaryIsDanger) AcceptButton = primary;
                else
                {
                    Shown += delegate { secondary.Focus(); };
                }
            }
            else
            {
                AcceptButton = primary;
                CancelButton = primary;
            }
            root.Controls.Add(buttons, 0, nextRow);
        }

        public static DialogResult Show(IWin32Window owner, string title, string message, string iconKey, string primaryText, string secondaryText, bool primaryIsDanger, string codePreview)
        {
            using (var dialog = new DarkMessageDialog(title, message, iconKey, primaryText, secondaryText, primaryIsDanger, codePreview))
            {
                return owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            }
        }
    }

    internal sealed class DarkChoiceDialog : Form
    {
        public int SelectedChoice { get; private set; }

        public DarkChoiceDialog(string title, string subtitle, string iconKey, string[] optionTitles, string[] optionDescriptions)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            UiTheme.ConfigureForm(this);

            int count = optionTitles.Length;
            int width = 520;
            int height = 148 + count * 70;
            ClientSize = new Size(width, height);

            var root = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(22, 20, 22, 18), BackColor = UiTheme.Background };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            Controls.Add(root);

            var header = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
            var iconChip = new DoubleBufferedPanel { Size = new Size(34, 34), Location = new Point(0, 2), BackColor = UiTheme.Background };
            iconChip.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, 33, 33), 8))
                using (var bg = new SolidBrush(UiTheme.Blend(UiTheme.Background, AppPreferences.Accent, 0.16)))
                    e.Graphics.FillPath(bg, path);
                UiTheme.DrawVectorIcon(e.Graphics, iconKey ?? "info", new Rectangle(7, 7, 19, 19), AppPreferences.Accent);
            };
            header.Controls.Add(iconChip);
            header.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI Semibold", 12.5F, FontStyle.Bold), ForeColor = UiTheme.Text, Location = new Point(46, 0), Size = new Size(width - 94, 24) });
            header.Controls.Add(new Label { Text = subtitle, ForeColor = UiTheme.Muted, Location = new Point(46, 26), Size = new Size(width - 94, 34), AutoEllipsis = true });
            root.Controls.Add(header, 0, 0);

            var list = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = count, BackColor = UiTheme.Background, Padding = new Padding(0, 6, 0, 0) };
            for (int i = 0; i < count; i++)
            {
                int choiceIndex = i;
                list.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
                var card = new ActionCard {
                    Dock = DockStyle.Fill,
                    Title = optionTitles[i],
                    Description = optionDescriptions[i],
                    IconKey = iconKey,
                    Margin = new Padding(0, 0, 0, 8)
                };
                card.Click += delegate { SelectedChoice = choiceIndex; DialogResult = DialogResult.OK; Close(); };
                list.Controls.Add(card, 0, i);
            }
            root.Controls.Add(list, 0, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0), BackColor = UiTheme.Background };
            var cancel = new ModernButton { Text = "Cancel", Kind = ModernButtonKind.Secondary, Width = 96, Height = 34, DialogResult = DialogResult.Cancel };
            buttons.Controls.Add(cancel);
            root.Controls.Add(buttons, 0, 2);
            CancelButton = cancel;
        }
    }

    internal sealed class ReportDialog : Form
    {
        public ReportDialog(string title, string subtitle, string rawText, bool isDiskAnalysis)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(640, 420);
            Size = new Size(780, 520);
            UiTheme.ConfigureForm(this);

            var root = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(22, 20, 22, 18), BackColor = UiTheme.Background };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            Controls.Add(root);

            var header = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
            header.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI Semibold", 13.5F, FontStyle.Bold), ForeColor = UiTheme.Text, AutoSize = true, Location = new Point(0, 0) });
            header.Controls.Add(new Label { Text = subtitle, ForeColor = UiTheme.Muted, AutoSize = true, Location = new Point(2, 28) });
            root.Controls.Add(header, 0, 0);

            if (isDiskAnalysis)
            {
                var gridWrap = CreateSurfaceContainer();
                var grid = CreateStyledGrid();
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "LOCATION", FillWeight = 190 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SIZE", FillWeight = 60 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "FILES", FillWeight = 60 });

                foreach (string line in (rawText ?? "").Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] parts = line.Split('|');
                    if (parts.Length >= 3) grid.Rows.Add(parts[0], parts[1], parts[2]);
                    else grid.Rows.Add(line, "", "");
                }
                gridWrap.Controls.Add(grid);
                root.Controls.Add(gridWrap, 0, 1);
            }
            else
            {
                var boxWrap = CreateSurfaceContainer();
                var box = new TextBox {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ReadOnly = true,
                    BorderStyle = BorderStyle.None,
                    WordWrap = true,
                    ScrollBars = ScrollBars.Vertical,
                    BackColor = UiTheme.Surface,
                    ForeColor = UiTheme.Text,
                    Font = new Font("Consolas", 9.5F),
                    Text = (rawText ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n")
                };
                boxWrap.Padding = new Padding(14);
                boxWrap.Controls.Add(box);
                root.Controls.Add(boxWrap, 0, 1);
            }

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 12, 0, 0), BackColor = UiTheme.Background };
            var close = new ModernButton { Text = "Close", Kind = ModernButtonKind.Primary, Width = 104, Height = 36, DialogResult = DialogResult.OK, Margin = new Padding(10, 0, 0, 0) };
            var copy = new ModernButton { Text = "Copy report", Kind = ModernButtonKind.Secondary, Width = 120, Height = 36 };
            copy.Click += delegate
            {
                try { Clipboard.SetText(rawText ?? ""); copy.Text = "Copied"; }
                catch { }
            };
            buttons.Controls.Add(close);
            buttons.Controls.Add(copy);
            root.Controls.Add(buttons, 0, 2);
            AcceptButton = close;
            CancelButton = close;
        }

        private static DoubleBufferedPanel CreateSurfaceContainer()
        {
            var panel = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = UiTheme.Surface };
            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            return panel;
        }

        private static DoubleBufferedDataGridView CreateStyledGrid()
        {
            var grid = new DoubleBufferedDataGridView {
                Dock = DockStyle.Fill,
                BackgroundColor = UiTheme.Surface,
                GridColor = UiTheme.Border,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 36,
                EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            };
            grid.RowTemplate.Height = 34;
            grid.DefaultCellStyle.BackColor = UiTheme.Surface;
            grid.DefaultCellStyle.ForeColor = UiTheme.Text;
            grid.DefaultCellStyle.SelectionBackColor = UiTheme.Blend(UiTheme.Surface, AppPreferences.Accent, 0.22);
            grid.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grid.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.Elevated;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Muted;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            return grid;
        }
    }

    internal sealed class AppEntry
    {
        public string Name { get; set; }
        public string Publisher { get; set; }
        public string Version { get; set; }
        public string Source { get; set; }
        public string UninstallCommand { get; set; }
        public string RegistryPath { get; set; }
        public RegistryHive Hive { get; set; }
        public RegistryView View { get; set; }
        public string InstallLocation { get; set; }
        public string PackageFullName { get; set; }
        public string PackageFamilyName { get; set; }
        public bool IsProtected { get; set; }

        public string Identity
        {
            get
            {
                return Source == "Store app"
                    ? Source + "|" + PackageFullName
                    : Source + "|" + Hive + "|" + View + "|" + RegistryPath;
            }
        }

        public string LocationText
        {
            get { return String.IsNullOrWhiteSpace(InstallLocation) ? "Not listed" : InstallLocation; }
        }
    }

    internal sealed class CleanupCandidate
    {
        public string Label;
        public string Path;
        public bool IsRegistry;
        public RegistryHive Hive;
        public RegistryView View;
        public string RegistryPath;

        public override string ToString()
        {
            return Label + "  \u2014  " + Path;
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly DoubleBufferedPanel headerBar = new DoubleBufferedPanel();
        private readonly DoubleBufferedPanel statusBar = new DoubleBufferedPanel();
        private readonly BusyProgressBar busyBar = new BusyProgressBar();
        private readonly Label welcomeChip = new Label();
        private readonly Label globalStatusLabel = new Label();
        private readonly DoubleBufferedPanel statusDot = new DoubleBufferedPanel();
        private readonly ModernButton activityShortcutButton = new ModernButton();

        private readonly NavButton navMaintenance = new NavButton();
        private readonly NavButton navTools = new NavButton();
        private readonly NavButton subNavSystem = new NavButton();
        private readonly NavButton subNavApps = new NavButton();
        private readonly NavButton subNavPreferences = new NavButton();

        private readonly DoubleBufferedPanel maintenanceView = new DoubleBufferedPanel();
        private readonly DoubleBufferedPanel toolsView = new DoubleBufferedPanel();
        private readonly DoubleBufferedPanel toolsSubBar = new DoubleBufferedPanel();
        private readonly DoubleBufferedPanel systemToolsView = new DoubleBufferedPanel();
        private readonly DoubleBufferedPanel appManagerView = new DoubleBufferedPanel();
        private readonly DoubleBufferedPanel preferencesView = new DoubleBufferedPanel();

        private readonly DoubleBufferedDataGridView grid = new DoubleBufferedDataGridView();
        private readonly ModernInputBox searchInput = new ModernInputBox();
        private readonly NavButton filterAllButton = new NavButton();
        private readonly NavButton filterDesktopButton = new NavButton();
        private readonly NavButton filterStoreButton = new NavButton();
        private string appSourceFilter = "All";

        private readonly Label countLabel = new Label();
        private readonly Label detailName = new Label();
        private readonly Label detailBadge = new Label();
        private readonly Label detailPublisher = new Label();
        private readonly Label detailVersion = new Label();
        private readonly Label detailSource = new Label();
        private readonly Label detailLocation = new Label();
        private readonly Label status = new Label();
        private readonly ModernButton uninstallButton = new ModernButton();
        private readonly ModernButton refreshButton = new ModernButton();

        private readonly ModernInputBox userNameInput = new ModernInputBox();
        private readonly List<AccentSwatchTile> swatchTiles = new List<AccentSwatchTile>();
        private readonly List<ActionCard> actionCards = new List<ActionCard>();
        private readonly List<ModernButton> interactiveButtons = new List<ModernButton>();
        private readonly ToolTip tips = new ToolTip();
        private Action relayoutAppToolbar;

        private readonly List<AppEntry> allApps = new List<AppEntry>();
        private AppEntry selected;
        private bool busy;

        public MainForm()
        {
            AppPreferences.Load();
            Text = "Winclean";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(960, 660);
            Size = new Size(1220, 840);
            UiTheme.ConfigureForm(this);
            BuildLayout();
            SelectMainTab(true);
            SelectToolsSubTab(0);
            Shown += async delegate { await LoadAppsAsync(null); };
        }

        private void BuildLayout()
        {
            var root = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Background };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            Controls.Add(root);

            BuildHeaderBar();
            root.Controls.Add(headerBar, 0, 0);

            var contentHost = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
            BuildMaintenanceView();
            BuildToolsView();
            contentHost.Controls.Add(toolsView);
            contentHost.Controls.Add(maintenanceView);
            root.Controls.Add(contentHost, 0, 1);

            BuildStatusBar();
            root.Controls.Add(statusBar, 0, 2);
        }

        private void BuildHeaderBar()
        {
            headerBar.Dock = DockStyle.Fill;
            headerBar.BackColor = UiTheme.Chrome;
            headerBar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, headerBar.Height - 1, headerBar.Width, headerBar.Height - 1);
            };

            var logo = new DoubleBufferedPanel { Size = new Size(32, 32), Location = new Point(22, 14), BackColor = UiTheme.Chrome };
            logo.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, 31, 31), 8))
                using (var bg = new SolidBrush(UiTheme.Blend(UiTheme.Chrome, AppPreferences.Accent, 0.16)))
                    e.Graphics.FillPath(bg, path);
                UiTheme.DrawVectorIcon(e.Graphics, "logo", new Rectangle(6, 6, 20, 20), AppPreferences.Accent);
            };
            headerBar.Controls.Add(logo);

            var title = new Label { Text = "Winclean", Font = new Font("Segoe UI Semibold", 14F, FontStyle.Bold), ForeColor = UiTheme.Text, AutoSize = true, Location = new Point(64, 14) };
            headerBar.Controls.Add(title);

            var versionPill = new Label {
                Text = "v5.4.0",
                Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold),
                ForeColor = UiTheme.Muted,
                BackColor = UiTheme.Surface,
                AutoSize = false,
                Size = new Size(52, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(162, 19)
            };
            versionPill.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var bg = new SolidBrush(UiTheme.Chrome)) e.Graphics.FillRectangle(bg, versionPill.ClientRectangle);
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, versionPill.Width - 1, versionPill.Height - 1), 11))
                using (var fill = new SolidBrush(UiTheme.Surface))
                using (var border = new Pen(UiTheme.Border, 1f))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(border, path);
                }
                TextRenderer.DrawText(e.Graphics, versionPill.Text, versionPill.Font, versionPill.ClientRectangle, UiTheme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            headerBar.Controls.Add(versionPill);

            navMaintenance.Text = "Maintenance";
            navMaintenance.SetBounds(244, 12, 126, 36);
            navMaintenance.Click += delegate { SelectMainTab(true); };
            headerBar.Controls.Add(navMaintenance);

            navTools.Text = "Tools";
            navTools.SetBounds(378, 12, 102, 36);
            navTools.Click += delegate { SelectMainTab(false); };
            headerBar.Controls.Add(navTools);

            welcomeChip.Text = GetWelcomeText();
            welcomeChip.Font = new Font("Segoe UI", 8.75F);
            welcomeChip.ForeColor = UiTheme.Muted;
            welcomeChip.BackColor = UiTheme.Chrome;
            welcomeChip.AutoSize = false;
            welcomeChip.UseMnemonic = false;
            welcomeChip.Height = 30;
            welcomeChip.TextAlign = ContentAlignment.MiddleRight;
            welcomeChip.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var clear = new SolidBrush(UiTheme.Chrome)) e.Graphics.FillRectangle(clear, welcomeChip.ClientRectangle);
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, welcomeChip.Width - 1, welcomeChip.Height - 1), 15))
                using (var fill = new SolidBrush(UiTheme.Surface))
                using (var border = new Pen(UiTheme.Border, 1f))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(border, path);
                }
                TextRenderer.DrawText(e.Graphics, welcomeChip.Text, welcomeChip.Font, welcomeChip.ClientRectangle, UiTheme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            headerBar.Controls.Add(welcomeChip);

            Action layoutWelcome = delegate
            {
                int preferred = TextRenderer.MeasureText(welcomeChip.Text, welcomeChip.Font).Width + 28;
                int maxAllowed = Math.Max(140, headerBar.ClientSize.Width - 510);
                welcomeChip.Width = Math.Min(preferred, maxAllowed);
                welcomeChip.Location = new Point(Math.Max(495, headerBar.ClientSize.Width - welcomeChip.Width - 22), 15);
            };
            headerBar.Resize += delegate { layoutWelcome(); };
            layoutWelcome();
        }

        private void BuildStatusBar()
        {
            statusBar.Dock = DockStyle.Fill;
            statusBar.BackColor = UiTheme.Chrome;

            busyBar.Dock = DockStyle.Top;
            statusBar.Controls.Add(busyBar);

            statusDot.Size = new Size(10, 10);
            statusDot.Location = new Point(22, 12);
            statusDot.BackColor = UiTheme.Chrome;
            statusDot.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(busy ? AppPreferences.Accent : UiTheme.Success))
                    e.Graphics.FillEllipse(brush, 1, 1, 8, 8);
            };
            statusBar.Controls.Add(statusDot);

            globalStatusLabel.Text = "Ready";
            globalStatusLabel.Font = new Font("Segoe UI", 8.75F);
            globalStatusLabel.ForeColor = UiTheme.Muted;
            globalStatusLabel.Location = new Point(40, 8);
            globalStatusLabel.Size = new Size(560, 20);
            globalStatusLabel.AutoEllipsis = true;
            statusBar.Controls.Add(globalStatusLabel);

            var privacyLabel = new Label {
                Text = "Local only \u00B7 No telemetry",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = UiTheme.Subtle,
                AutoSize = true
            };
            statusBar.Controls.Add(privacyLabel);

            activityShortcutButton.Text = "Activity log";
            activityShortcutButton.Kind = ModernButtonKind.Ghost;
            activityShortcutButton.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
            activityShortcutButton.Size = new Size(92, 24);
            activityShortcutButton.Click += delegate { ShowActivityLog(); };
            interactiveButtons.Add(activityShortcutButton);
            statusBar.Controls.Add(activityShortcutButton);

            statusBar.Resize += delegate
            {
                activityShortcutButton.Location = new Point(Math.Max(300, statusBar.ClientSize.Width - activityShortcutButton.Width - 18), 5);
                privacyLabel.Location = new Point(Math.Max(220, activityShortcutButton.Left - privacyLabel.Width - 14), 9);
                globalStatusLabel.Width = Math.Max(160, privacyLabel.Left - globalStatusLabel.Left - 16);
            };
        }

        private void BuildMaintenanceView()
        {
            maintenanceView.Dock = DockStyle.Fill;
            maintenanceView.AutoScroll = true;
            maintenanceView.BackColor = UiTheme.Background;
            maintenanceView.Padding = new Padding(26, 16, 26, 18);

            var stack = new DoubleBufferedTableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 10,
                BackColor = UiTheme.Background
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            maintenanceView.Controls.Add(stack);

            int row = 0;
            stack.Controls.Add(CreatePageHeader("Maintenance", "Clean temporary files, manage Windows storage, and run guided maintenance workflows."), 0, row++);

            stack.Controls.Add(CreateSectionTitle("CLEANUP & ANALYSIS"), 0, row++);
            var cleanupGrid = CreateCardGrid(2, 2);
            cleanupGrid.Controls.Add(CreateCard("Temporary files", "Clean user, Windows and Public temp folders. Files in use are skipped.", "temp", "Admin", "admin", false, async delegate { await RunMaintenanceAsync("Temporary files", RemoveTemporaryFiles); }), 0, 0);
            cleanupGrid.Controls.Add(CreateCard("Browser cache", "Clear Chrome, Edge and Firefox caches. Cookies, history and passwords stay untouched.", "browser", null, null, false, async delegate { await RunMaintenanceAsync("Browser cache", RemoveBrowserCaches); }), 1, 0);
            cleanupGrid.Controls.Add(CreateCard("Disk analysis", "Measure temp, cache, update and Recycle Bin sizes without deleting anything.", "chart", "Read-only", "readonly", false, async delegate { await AnalyzeDiskAsync(); }), 0, 1);
            cleanupGrid.Controls.Add(CreateCard("Recycle Bin", "Review and confirm before permanently emptying the Recycle Bin.", "trash", "Caution", "caution", false, async delegate { await EmptyRecycleBinAsync(); }), 1, 1);
            stack.Controls.Add(cleanupGrid, 0, row++);

            stack.Controls.Add(CreateSectionTitle("WINDOWS STORAGE"), 0, row++);
            var storageGrid = CreateCardGrid(3, 1);
            storageGrid.Controls.Add(CreateCard("Windows Update downloads", "Clear downloaded update files, Delivery Optimization cache and component store.", "update", "Admin", "admin", false, async delegate { await RunMaintenanceAsync("Windows Update downloads", RemoveUpdateCache); }), 0, 0);
            storageGrid.Controls.Add(CreateCard("Disk Cleanup", "Run Windows Disk Cleanup on safe categories (excluding Recycle Bin and Downloads).", "disk", "Admin", "admin", false, async delegate { await RunMaintenanceAsync("Disk Cleanup", RunDiskCleanup); }), 1, 0);
            storageGrid.Controls.Add(CreateCard("Component cleanup", "Run DISM /StartComponentCleanup to reclaim space (not system repair).", "layers", "Admin", "admin", false, async delegate { await RunMaintenanceAsync("Component cleanup", RunComponentCleanup); }), 2, 0);
            stack.Controls.Add(storageGrid, 0, row++);

            stack.Controls.Add(CreateSectionTitle("APPS & PACKAGES"), 0, row++);
            var appsGrid = CreateCardGrid(2, 1);
            appsGrid.Controls.Add(CreateCard("Winget app updates", "Update installed apps with Windows Package Manager. Package agreements are accepted.", "package", null, null, false, async delegate { await RunMaintenanceAsync("App updates", RunWingetUpdates); }), 0, 0);
            appsGrid.Controls.Add(CreateCard("Recommended apps", "Install LocalSend or Oracle Java (JRE) through winget.", "star", null, null, false, async delegate { await InstallRecommendedAppAsync(); }), 1, 0);
            stack.Controls.Add(appsGrid, 0, row++);

            stack.Controls.Add(CreateSectionTitle("GUIDED WORKFLOWS"), 0, row++);
            var workflowGrid = CreateCardGrid(2, 1);
            workflowGrid.Controls.Add(CreateCard("Deep clean + repair", "Temp cleanup, Windows Update downloads, Disk Cleanup, and DISM/SFC system repair.", "workflow", "Workflow", "accent", true, async delegate { await RunDeepCleanAsync(); }), 0, 0);
            workflowGrid.Controls.Add(CreateCard("Run everything, then exit", "Full maintenance sequence plus winget app updates, then closes Winclean on success.", "workflow", "Workflow", "accent", true, async delegate { await RunEverythingAsync(); }), 1, 0);
            stack.Controls.Add(workflowGrid, 0, row++);

            stack.Controls.Add(CreateCalloutBanner("Long workflows confirm once before starting, may open Windows utilities or request UAC, and stop at the first failed step."), 0, row++);
        }

        private void BuildToolsView()
        {
            toolsView.Dock = DockStyle.Fill;
            toolsView.BackColor = UiTheme.Background;

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            toolsView.Controls.Add(layout);

            toolsSubBar.Dock = DockStyle.Fill;
            toolsSubBar.BackColor = UiTheme.Chrome;
            toolsSubBar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, toolsSubBar.Height - 1, toolsSubBar.Width, toolsSubBar.Height - 1);
            };
            subNavSystem.Text = "System tools";
            subNavSystem.IsSubNav = true;
            subNavSystem.SetBounds(24, 5, 128, 34);
            subNavSystem.Click += delegate { SelectToolsSubTab(0); };

            subNavApps.Text = "App manager";
            subNavApps.IsSubNav = true;
            subNavApps.SetBounds(160, 5, 132, 34);
            subNavApps.Click += delegate { SelectToolsSubTab(1); };

            subNavPreferences.Text = "Preferences";
            subNavPreferences.IsSubNav = true;
            subNavPreferences.SetBounds(300, 5, 124, 34);
            subNavPreferences.Click += delegate { SelectToolsSubTab(2); };

            toolsSubBar.Controls.Add(subNavSystem);
            toolsSubBar.Controls.Add(subNavApps);
            toolsSubBar.Controls.Add(subNavPreferences);
            layout.Controls.Add(toolsSubBar, 0, 0);

            var subHost = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
            BuildSystemToolsView();
            BuildAppManagerView();
            BuildPreferencesView();
            subHost.Controls.Add(preferencesView);
            subHost.Controls.Add(appManagerView);
            subHost.Controls.Add(systemToolsView);
            layout.Controls.Add(subHost, 0, 1);
        }

        private void BuildSystemToolsView()
        {
            systemToolsView.Dock = DockStyle.Fill;
            systemToolsView.AutoScroll = true;
            systemToolsView.BackColor = UiTheme.Background;
            systemToolsView.Padding = new Padding(26, 16, 26, 18);

            var stack = new DoubleBufferedTableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 8,
                BackColor = UiTheme.Background
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            systemToolsView.Controls.Add(stack);

            int row = 0;
            stack.Controls.Add(CreatePageHeader("System tools", "Built-in Windows diagnostics, repair utilities, driver backup, and folder access lock."), 0, row++);

            stack.Controls.Add(CreateSectionTitle("REPAIR & DIAGNOSTICS"), 0, row++);
            var diagGrid = CreateCardGrid(2, 2);
            diagGrid.Controls.Add(CreateCard("System file repair", "Run DISM /RestoreHealth followed by System File Checker (SFC /scannow).", "repair", "Admin", "admin", false, async delegate { await RunMaintenanceAsync("System file repair", RunRepair); }), 0, 0);
            diagGrid.Controls.Add(CreateCard("Disk health", "Run a read-only CHKDSK scan or opt in to /F repair on a selected drive.", "heart", null, null, false, async delegate { await RunDiskCheckAsync(); }), 1, 0);
            diagGrid.Controls.Add(CreateCard("Memory diagnostic", "Open Windows Memory Diagnostic to test RAM on next restart.", "memory", "Restart", "caution", false, delegate
            {
                if (DarkMessageDialog.Show(this, "Memory diagnostic", "Save your work first. Windows Memory Diagnostic can restart your PC to test memory.\r\n\r\nOpen the tool now?", "memory", "Open tool", "Cancel", false, null) == DialogResult.OK)
                    Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "mdsched.exe"));
                return Task.CompletedTask;
            }), 0, 1);
            diagGrid.Controls.Add(CreateCard("Network repair", "Flush the DNS cache or reset the Winsock catalog.", "network", null, null, false, async delegate { await RunNetworkToolsAsync(); }), 1, 1);
            stack.Controls.Add(diagGrid, 0, row++);

            stack.Controls.Add(CreateSectionTitle("PROTECTION & RECOVERY"), 0, row++);
            var protectGrid = CreateCardGrid(2, 1);
            protectGrid.Controls.Add(CreateCard("Restore point", "Request a Windows System Restore point (subject to System Protection settings).", "restore", "Admin", "admin", false, async delegate { await RunMaintenanceAsync("Restore point", CreateRestorePoint); }), 0, 0);
            protectGrid.Controls.Add(CreateCard("Folder locker", "Password-gated Windows ACL deny lock with local permission backup (not encryption).", "lock", "ACL lock", "caution", false, async delegate { await RunFolderLockerAsync(); }), 1, 0);
            stack.Controls.Add(protectGrid, 0, row++);

            stack.Controls.Add(CreateSectionTitle("SYSTEM & LOGS"), 0, row++);
            var infoGrid = CreateCardGrid(3, 1);
            infoGrid.Controls.Add(CreateCard("System information", "View Windows version, CPU, memory and fixed disk summary.", "info", "Read-only", "readonly", false, delegate { ShowSystemInfo(); return Task.CompletedTask; }), 0, 0);
            infoGrid.Controls.Add(CreateCard("Drivers", "Open Windows Update, list third-party driver packages, or export a driver backup.", "driver", null, null, false, async delegate { await RunDriverToolsAsync(); }), 1, 0);
            infoGrid.Controls.Add(CreateCard("Activity log", "View Winclean's local record of actions and results.", "log", "Read-only", "readonly", false, delegate { ShowActivityLog(); return Task.CompletedTask; }), 2, 0);
            stack.Controls.Add(infoGrid, 0, row++);
        }

        private void BuildAppManagerView()
        {
            appManagerView.Dock = DockStyle.Fill;
            appManagerView.BackColor = UiTheme.Background;
            appManagerView.Padding = new Padding(24, 18, 24, 18);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            appManagerView.Controls.Add(layout);

            var toolbar = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
            searchInput.PlaceholderText = "Search installed apps by name, publisher or type...";
            searchInput.ShowClearButton = true;
            searchInput.Location = new Point(0, 6);
            searchInput.Size = new Size(340, 38);
            searchInput.InputTextChanged += delegate { ShowFilteredApps(); };
            toolbar.Controls.Add(searchInput);

            filterAllButton.Text = "All";
            filterAllButton.IsSubNav = true;
            filterAllButton.Active = true;
            filterAllButton.Size = new Size(58, 34);
            filterAllButton.Click += delegate { SetAppSourceFilter("All"); };
            toolbar.Controls.Add(filterAllButton);

            filterDesktopButton.Text = "Desktop";
            filterDesktopButton.IsSubNav = true;
            filterDesktopButton.Size = new Size(76, 34);
            filterDesktopButton.Click += delegate { SetAppSourceFilter("Desktop"); };
            toolbar.Controls.Add(filterDesktopButton);

            filterStoreButton.Text = "Store";
            filterStoreButton.IsSubNav = true;
            filterStoreButton.Size = new Size(64, 34);
            filterStoreButton.Click += delegate { SetAppSourceFilter("Store"); };
            toolbar.Controls.Add(filterStoreButton);

            countLabel.AutoSize = true;
            countLabel.ForeColor = UiTheme.Muted;
            countLabel.Font = new Font("Segoe UI", 8.75F);
            toolbar.Controls.Add(countLabel);

            refreshButton.Text = "Refresh list";
            refreshButton.Kind = ModernButtonKind.Secondary;
            refreshButton.Size = new Size(116, 36);
            refreshButton.Click += async delegate { await LoadAppsAsync(selected == null ? null : selected.Identity); };
            interactiveButtons.Add(refreshButton);
            tips.SetToolTip(refreshButton, "Read the installed app list again from Windows.");
            toolbar.Controls.Add(refreshButton);

            relayoutAppToolbar = delegate
            {
                refreshButton.Location = new Point(Math.Max(520, toolbar.ClientSize.Width - refreshButton.Width), 7);
                countLabel.Location = new Point(Math.Max(420, refreshButton.Left - countLabel.Width - 14), 16);
                filterStoreButton.Location = new Point(Math.Max(340, countLabel.Left - filterStoreButton.Width - 14), 8);
                filterDesktopButton.Location = new Point(filterStoreButton.Left - filterDesktopButton.Width - 6, 8);
                filterAllButton.Location = new Point(filterDesktopButton.Left - filterAllButton.Width - 6, 8);
                searchInput.Width = Math.Max(200, filterAllButton.Left - 14);
            };
            toolbar.Resize += delegate { relayoutAppToolbar(); };
            layout.Controls.Add(toolbar, 0, 0);

            var mainCols = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = UiTheme.Background, Padding = new Padding(0, 8, 0, 0) };
            mainCols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
            mainCols.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 16));
            mainCols.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            layout.Controls.Add(mainCols, 0, 1);

            var gridCard = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = UiTheme.Surface };
            gridCard.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, gridCard.Width - 1, gridCard.Height - 1);
            };

            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = UiTheme.Surface;
            grid.GridColor = UiTheme.Border;
            grid.BorderStyle = BorderStyle.None;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 36;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.Elevated;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Muted;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.DefaultCellStyle.BackColor = UiTheme.Surface;
            grid.DefaultCellStyle.ForeColor = UiTheme.Text;
            grid.DefaultCellStyle.SelectionBackColor = UiTheme.Blend(UiTheme.Surface, AppPreferences.Accent, 0.22);
            grid.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "APPLICATION", DataPropertyName = "Name", FillWeight = 135 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "PUBLISHER", DataPropertyName = "Publisher", FillWeight = 100 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "VERSION", DataPropertyName = "Version", FillWeight = 62 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "TYPE", DataPropertyName = "Source", FillWeight = 78 });
            grid.SelectionChanged += delegate { UpdateSelection(); };
            grid.CellDoubleClick += async delegate { if (selected != null) await UninstallSelectedAsync(); };
            grid.DataBindingComplete += delegate
            {
                foreach (DataGridViewRow r in grid.Rows)
                {
                    var app = r.DataBoundItem as AppEntry;
                    if (app != null)
                    {
                        r.Cells[0].ToolTipText = app.Name;
                        r.Cells[1].ToolTipText = app.Publisher;
                        r.Cells[2].ToolTipText = app.Version;
                        r.Cells[3].ToolTipText = app.Source;
                    }
                }
            };
            gridCard.Controls.Add(grid);
            mainCols.Controls.Add(gridCard, 0, 0);

            var detailsCard = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Padding = new Padding(20) };
            detailsCard.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, detailsCard.Width - 1, detailsCard.Height - 1), 10))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            mainCols.Controls.Add(detailsCard, 2, 0);

            var detailsLayout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = UiTheme.Surface };
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            detailsCard.Controls.Add(detailsLayout);

            var detailsHeaderRow = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface };
            detailsHeaderRow.Controls.Add(new Label { Text = "APP DETAILS", Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold), ForeColor = UiTheme.Subtle, AutoSize = true, Location = new Point(0, 2) });
            detailBadge.AutoSize = false;
            detailBadge.Size = new Size(118, 20);
            detailBadge.Font = new Font("Segoe UI Semibold", 7.5F, FontStyle.Bold);
            detailBadge.ForeColor = UiTheme.Muted;
            detailBadge.BackColor = UiTheme.Surface;
            detailBadge.TextAlign = ContentAlignment.MiddleCenter;
            detailBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            detailBadge.Visible = false;
            detailBadge.Paint += delegate(object sender, PaintEventArgs e)
            {
                if (String.IsNullOrEmpty(detailBadge.Text)) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color tone = selected != null && selected.IsProtected ? UiTheme.Warning : AppPreferences.Accent;
                using (var clear = new SolidBrush(UiTheme.Surface)) e.Graphics.FillRectangle(clear, detailBadge.ClientRectangle);
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, detailBadge.Width - 1, detailBadge.Height - 1), 10))
                using (var fill = new SolidBrush(UiTheme.Blend(UiTheme.Surface, tone, 0.16)))
                    e.Graphics.FillPath(fill, path);
                TextRenderer.DrawText(e.Graphics, detailBadge.Text, detailBadge.Font, detailBadge.ClientRectangle, tone, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            detailsHeaderRow.Resize += delegate { detailBadge.Location = new Point(Math.Max(90, detailsHeaderRow.ClientSize.Width - detailBadge.Width), 0); };
            detailsHeaderRow.Controls.Add(detailBadge);
            detailsLayout.Controls.Add(detailsHeaderRow, 0, 0);

            detailName.Dock = DockStyle.Fill;
            detailName.Font = new Font("Segoe UI Semibold", 14.5F, FontStyle.Bold);
            detailName.ForeColor = UiTheme.Text;
            detailName.AutoEllipsis = true;
            detailName.Text = "No app selected";
            detailName.Padding = new Padding(0, 4, 0, 4);
            detailsLayout.Controls.Add(detailName, 0, 1);

            var metaPanel = new DoubleBufferedPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UiTheme.Surface, Padding = new Padding(0, 4, 0, 4) };
            var metaTable = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 8, BackColor = UiTheme.Surface };
            metaTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            AddDetailRow(metaTable, 0, "PUBLISHER", detailPublisher);
            AddDetailRow(metaTable, 2, "VERSION", detailVersion);
            AddDetailRow(metaTable, 4, "SOURCE", detailSource);
            AddDetailRow(metaTable, 6, "INSTALL LOCATION", detailLocation);
            detailLocation.MaximumSize = new Size(340, 80);
            metaPanel.Controls.Add(metaTable);
            metaPanel.Resize += delegate
            {
                int w = Math.Max(140, metaPanel.ClientSize.Width - 8);
                detailPublisher.MaximumSize = new Size(w, 40);
                detailVersion.MaximumSize = new Size(w, 40);
                detailSource.MaximumSize = new Size(w, 40);
                detailLocation.MaximumSize = new Size(w, 90);
            };
            detailsLayout.Controls.Add(metaPanel, 0, 2);

            var guidanceBox = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Elevated, Padding = new Padding(12, 10, 12, 10), Margin = new Padding(0, 4, 0, 8) };
            guidanceBox.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, guidanceBox.Width - 1, guidanceBox.Height - 1), 8))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            status.Dock = DockStyle.Fill;
            status.ForeColor = UiTheme.Muted;
            status.Font = new Font("Segoe UI", 8.5F);
            status.Text = "Select an app to see its details.";
            guidanceBox.Controls.Add(status);
            detailsLayout.Controls.Add(guidanceBox, 0, 3);

            uninstallButton.Text = "Uninstall selected\u2026";
            uninstallButton.Kind = ModernButtonKind.Primary;
            uninstallButton.Dock = DockStyle.Fill;
            uninstallButton.Enabled = false;
            uninstallButton.Click += async delegate { await UninstallSelectedAsync(); };
            tips.SetToolTip(uninstallButton, "Review the app's registered uninstaller before continuing. Leftover cleanup is a separate optional step.");
            detailsLayout.Controls.Add(uninstallButton, 0, 4);
        }

        private void BuildPreferencesView()
        {
            preferencesView.Dock = DockStyle.Fill;
            preferencesView.AutoScroll = true;
            preferencesView.BackColor = UiTheme.Background;
            preferencesView.Padding = new Padding(26, 16, 26, 18);

            var stack = new DoubleBufferedTableLayoutPanel {
                Dock = DockStyle.Top,
                Height = 610,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = UiTheme.Background
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 262));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 138));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 138));
            preferencesView.Controls.Add(stack);

            stack.Controls.Add(CreatePageHeader("Preferences", "Personalize Winclean's accent color and display name. Saved locally under %LOCALAPPDATA%\\Winclean."), 0, 0);

            var accentCard = CreateSettingsCard("Accent color", "Choose one of the 15 classic Winclean accent colors. Changes apply immediately.");
            var swatchGrid = new DoubleBufferedTableLayoutPanel {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 3,
                BackColor = UiTheme.Surface,
                Margin = new Padding(0, 6, 0, 0)
            };
            for (int c = 0; c < 5; c++) swatchGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            for (int r = 0; r < 3; r++) swatchGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            swatchTiles.Clear();
            string[] accentNames = AppPreferences.AccentNames;
            for (int i = 0; i < accentNames.Length; i++)
            {
                string currentName = accentNames[i];
                var tile = new AccentSwatchTile {
                    Dock = DockStyle.Fill,
                    AccentName = currentName,
                    SwatchColor = AppPreferences.GetAccentColor(currentName),
                    Selected = String.Equals(currentName, AppPreferences.AccentName, StringComparison.Ordinal),
                    Margin = new Padding(0, 0, (i % 5 == 4) ? 0 : 10, (i / 5 == 2) ? 0 : 8)
                };
                tile.Click += delegate { SelectAccent(currentName); };
                swatchTiles.Add(tile);
                swatchGrid.Controls.Add(tile, i % 5, i / 5);
            }
            accentCard.Controls.Add(swatchGrid);
            swatchGrid.BringToFront();
            stack.Controls.Add(accentCard, 0, 1);

            var nameCard = CreateSettingsCard("Display name", "Shown in the welcome badge in the top bar (up to 40 characters).");
            var nameRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, BackColor = UiTheme.Surface, Margin = new Padding(0, 6, 0, 0) };
            userNameInput.InputText = AppPreferences.UserName;
            userNameInput.MaxLength = 40;
            userNameInput.Size = new Size(250, 36);
            userNameInput.Margin = new Padding(0, 0, 10, 0);
            var saveName = new ModernButton { Text = "Save name", Kind = ModernButtonKind.Primary, Size = new Size(116, 36), Margin = new Padding(0, 0, 10, 0) };
            saveName.Click += delegate
            {
                AppPreferences.SetUserName(userNameInput.InputText);
                userNameInput.InputText = AppPreferences.UserName;
                welcomeChip.Text = GetWelcomeText();
                welcomeChip.Invalidate();
                ActivityLog.Write("Display name updated");
                SetGlobalStatus("Display name saved.");
            };
            var resetName = new ModernButton { Text = "Reset to Windows account", Kind = ModernButtonKind.Secondary, Size = new Size(198, 36), Margin = new Padding(0) };
            resetName.Click += delegate
            {
                AppPreferences.SetUserName(Environment.UserName);
                userNameInput.InputText = AppPreferences.UserName;
                welcomeChip.Text = GetWelcomeText();
                welcomeChip.Invalidate();
                SetGlobalStatus("Display name reset to Windows account.");
            };
            interactiveButtons.Add(saveName);
            interactiveButtons.Add(resetName);
            nameRow.Controls.Add(userNameInput);
            nameRow.Controls.Add(saveName);
            nameRow.Controls.Add(resetName);
            nameCard.Controls.Add(nameRow);
            nameRow.BringToFront();
            stack.Controls.Add(nameCard, 0, 2);

            var appCard = CreateSettingsCard("Application & privacy", "Winclean v5.4.0 \u00B7 Portable single-executable build \u00B7 Zero telemetry or background network calls.");
            var appRow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, BackColor = UiTheme.Surface, Margin = new Padding(0, 6, 0, 0) };
            var openData = new ModernButton { Text = "Open data folder", Kind = ModernButtonKind.Secondary, Size = new Size(146, 36), Margin = new Padding(0, 0, 10, 0) };
            openData.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(AppPreferences.DataDirectory);
                    Process.Start(new ProcessStartInfo { FileName = AppPreferences.DataDirectory, UseShellExecute = true });
                }
                catch (Exception ex) { DarkMessageDialog.Show(this, "Preferences", "Could not open the Winclean data folder.\r\n\r\n" + ex.Message, "error", "OK", null, false, null); }
            };
            var rate = new ModernButton { Text = "Rate Winclean\u2026", Kind = ModernButtonKind.Secondary, Size = new Size(142, 36), Margin = new Padding(0, 0, 10, 0) };
            rate.Click += delegate { ShowRating(); };
            var restart = new ModernButton { Text = "Restart Winclean", Kind = ModernButtonKind.Secondary, Size = new Size(148, 36), Margin = new Padding(0) };
            restart.Click += delegate
            {
                if (busy) return;
                if (DarkMessageDialog.Show(this, "Restart Winclean", "Close and reopen Winclean now?", "question", "Restart", "Cancel", false, null) == DialogResult.OK && !busy)
                    Application.Restart();
            };
            interactiveButtons.Add(openData);
            interactiveButtons.Add(rate);
            interactiveButtons.Add(restart);
            appRow.Controls.Add(openData);
            appRow.Controls.Add(rate);
            appRow.Controls.Add(restart);
            appCard.Controls.Add(appRow);
            appRow.BringToFront();
            stack.Controls.Add(appCard, 0, 3);
        }

        private DoubleBufferedPanel CreatePageHeader(string title, string subtitle)
        {
            var panel = new DoubleBufferedPanel { Dock = DockStyle.Top, Height = 48, BackColor = UiTheme.Background, Margin = new Padding(0, 0, 0, 4) };
            panel.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI Semibold", 15.5F, FontStyle.Bold), ForeColor = UiTheme.Text, AutoSize = true, UseMnemonic = false, Location = new Point(0, 0) });
            panel.Controls.Add(new Label { Text = subtitle, Font = new Font("Segoe UI", 9.25F), ForeColor = UiTheme.Muted, AutoSize = true, UseMnemonic = false, Location = new Point(1, 29) });
            return panel;
        }

        private Label CreateSectionTitle(string title)
        {
            return new Label {
                Text = title,
                Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold),
                ForeColor = UiTheme.Subtle,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(2, 8, 0, 6)
            };
        }

        private DoubleBufferedTableLayoutPanel CreateCardGrid(int columns, int rows)
        {
            var table = new DoubleBufferedTableLayoutPanel {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = columns,
                RowCount = rows,
                BackColor = UiTheme.Background,
                Margin = new Padding(0, 0, 0, 2)
            };
            float colWidth = 100f / columns;
            for (int c = 0; c < columns; c++)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, colWidth));
            for (int r = 0; r < rows; r++)
                table.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
            return table;
        }

        private ActionCard CreateCard(string title, string description, string iconKey, string badgeText, string badgeTone, bool isWorkflow, Func<Task> action)
        {
            var card = new ActionCard {
                Dock = DockStyle.Fill,
                Title = title,
                Description = description,
                IconKey = iconKey,
                BadgeText = badgeText,
                BadgeTone = badgeTone,
                HighlightWorkflow = isWorkflow,
                Margin = new Padding(0, 0, 12, 10)
            };
            card.Click += async delegate { if (!busy) await action(); };
            actionCards.Add(card);
            return card;
        }

        private DoubleBufferedPanel CreateCalloutBanner(string text)
        {
            var banner = new DoubleBufferedPanel {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = UiTheme.Surface,
                Padding = new Padding(14, 8, 14, 8),
                Margin = new Padding(0, 4, 12, 2)
            };
            banner.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, banner.Width - 1, banner.Height - 1), 9))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            banner.Controls.Add(new Label {
                Text = text,
                Dock = DockStyle.Fill,
                ForeColor = UiTheme.Muted,
                Font = new Font("Segoe UI", 8.5F),
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft
            });
            return banner;
        }

        private DoubleBufferedPanel CreateSettingsCard(string title, string subtitle)
        {
            var card = new DoubleBufferedPanel {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Surface,
                Padding = new Padding(20, 16, 20, 16),
                Margin = new Padding(0, 8, 0, 6)
            };
            card.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 10))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            var descLabel = new Label { Text = subtitle, Font = new Font("Segoe UI", 8.75F), ForeColor = UiTheme.Muted, UseMnemonic = false, Dock = DockStyle.Top, Height = 24 };
            var titleLabel = new Label { Text = title, Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold), ForeColor = UiTheme.Text, UseMnemonic = false, Dock = DockStyle.Top, Height = 24 };
            card.Controls.Add(descLabel);
            card.Controls.Add(titleLabel);
            return card;
        }

        private static void AddDetailRow(DoubleBufferedTableLayoutPanel table, int row, string caption, Label valueLabel)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(new Label {
                Text = caption,
                Font = new Font("Segoe UI Semibold", 7.75F, FontStyle.Bold),
                ForeColor = UiTheme.Subtle,
                AutoSize = true,
                Margin = new Padding(0, row == 0 ? 2 : 10, 0, 2)
            }, 0, row);
            valueLabel.Font = new Font("Segoe UI", 9.25F);
            valueLabel.ForeColor = UiTheme.Text;
            valueLabel.AutoSize = true;
            valueLabel.UseMnemonic = false;
            valueLabel.Margin = new Padding(0, 0, 0, 2);
            table.Controls.Add(valueLabel, 0, row + 1);
        }

        private void SelectMainTab(bool maintenance)
        {
            navMaintenance.Active = maintenance;
            navTools.Active = !maintenance;
            maintenanceView.Visible = maintenance;
            toolsView.Visible = !maintenance;
            if (maintenance) maintenanceView.BringToFront();
            else toolsView.BringToFront();
        }

        private void SelectToolsSubTab(int index)
        {
            subNavSystem.Active = index == 0;
            subNavApps.Active = index == 1;
            subNavPreferences.Active = index == 2;
            systemToolsView.Visible = index == 0;
            appManagerView.Visible = index == 1;
            preferencesView.Visible = index == 2;
            if (index == 0) systemToolsView.BringToFront();
            else if (index == 1) appManagerView.BringToFront();
            else preferencesView.BringToFront();
        }

        private void SetAppSourceFilter(string filter)
        {
            appSourceFilter = filter;
            filterAllButton.Active = filter == "All";
            filterDesktopButton.Active = filter == "Desktop";
            filterStoreButton.Active = filter == "Store";
            ShowFilteredApps();
        }

        private string GetWelcomeText()
        {
            string free = "unknown free";
            try
            {
                string root = Environment.GetEnvironmentVariable("SystemDrive") ?? Path.GetPathRoot(Environment.SystemDirectory);
                DriveInfo drive = new DriveInfo(root);
                if (drive.IsReady) free = String.Format("{0:0.0} GB free on {1}", drive.AvailableFreeSpace / 1073741824.0, drive.Name.TrimEnd('\\'));
            }
            catch { }
            return "Welcome, " + AppPreferences.UserName + "  \u00B7  " + free;
        }

        private void SelectAccent(string name)
        {
            try
            {
                AppPreferences.SetAccent(name);
                foreach (AccentSwatchTile tile in swatchTiles)
                    tile.Selected = String.Equals(tile.AccentName, AppPreferences.AccentName, StringComparison.Ordinal);
                grid.DefaultCellStyle.SelectionBackColor = UiTheme.Blend(UiTheme.Surface, AppPreferences.Accent, 0.22);
                Invalidate(true);
                ActivityLog.Write("Accent changed to " + AppPreferences.AccentName);
                SetGlobalStatus("Accent color changed to " + AppPreferences.AccentName + ".");
            }
            catch (Exception ex)
            {
                DarkMessageDialog.Show(this, "Preferences", "Could not save the accent color.\r\n\r\n" + ex.Message, "error", "OK", null, false, null);
            }
        }

        private async Task RunMaintenanceAsync(string title, Action action)
        {
            if (DarkMessageDialog.Show(this, title, "Run " + title + "?\r\n\r\nWinclean will call Windows' built-in tool and show its output. Check the output before closing it.", "question", "Run " + title, "Cancel", false, null) != DialogResult.OK)
                return;
            SetBusy(true, title + " is running...");
            ActivityLog.Write("Started: " + title);
            try
            {
                await Task.Run(action);
                ActivityLog.Write("Finished: " + title);
                SetBusy(false, title + " finished.");
                DarkMessageDialog.Show(this, title, title + " finished. Review Windows' output for details.", "info", "Done", null, false, null);
            }
            catch (Exception ex)
            {
                ActivityLog.Write("Failed: " + title + " (" + ex.Message + ")");
                SetBusy(false, title + " failed.");
                DarkMessageDialog.Show(this, title, title + " failed to run.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
            }
        }

        private async Task RunEverythingAsync()
        {
            string description = "This will run, in order:\r\n\u2022 Temporary file cleanup (user, Windows and Public temp)\r\n\u2022 Windows Update download cleanup (UAC may appear)\r\n\u2022 Windows Disk Cleanup (safe categories; UAC may appear)\r\n\u2022 DISM and System File Checker repair (UAC may appear)\r\n\u2022 All available winget app updates\r\n\r\nThis may take a long time. Continue?";
            if (DarkMessageDialog.Show(this, "Run all maintenance", description, "workflow", "Start workflow", "Cancel", true, null) != DialogResult.OK)
                return;

            Action[] actions = { RemoveTemporaryFiles, RemoveUpdateCache, RunDiskCleanup, RunRepair, RunWingetUpdates };
            string[] names = { "Temporary files", "Windows Update downloads", "Disk Cleanup", "System file repair", "Winget app updates" };
            string previousTitle = Text;
            string currentStep = "Starting maintenance";
            SetBusy(true, currentStep + "...");
            Text = "Winclean - Run all maintenance";
            ActivityLog.Write("Started: Run all maintenance");
            bool closeAfterRun = false;
            try
            {
                for (int i = 0; i < actions.Length; i++)
                {
                    currentStep = names[i];
                    string stepProgress = (i + 1).ToString() + "/" + actions.Length.ToString() + "  " + currentStep + "...";
                    Text = "Winclean - " + stepProgress;
                    SetGlobalStatus(stepProgress);
                    ActivityLog.Write("Started: " + currentStep + " (Run all)");
                    await Task.Run(actions[i]);
                    ActivityLog.Write("Finished: " + currentStep + " (Run all)");
                }
                ActivityLog.Write("Finished: Run all maintenance");
                SetBusy(false, "All maintenance steps finished.");
                DarkMessageDialog.Show(this, "Run everything", "All maintenance steps finished. Review each Windows tool's output for details.\r\n\r\nWinclean will now close.", "info", "Close Winclean", null, false, null);
                closeAfterRun = true;
            }
            catch (Exception ex)
            {
                ActivityLog.Write("Run all maintenance stopped at " + currentStep + ": " + ex.Message);
                SetBusy(false, "Maintenance stopped at " + currentStep + ".");
                DarkMessageDialog.Show(this, "Maintenance stopped", "Run all maintenance stopped at '" + currentStep + "'. Later steps were not run.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
            }
            finally
            {
                Text = previousTitle;
                if (busy) SetBusy(false, null);
                if (closeAfterRun) Close();
            }
        }

        private async Task RunDeepCleanAsync()
        {
            string description = "This will run, in order:\r\n\u2022 Temporary file cleanup (user, Windows and Public temp)\r\n\u2022 Windows Update download cleanup (UAC may appear)\r\n\u2022 Windows Disk Cleanup (safe categories; UAC may appear)\r\n\u2022 DISM and System File Checker repair (UAC may appear)\r\n\r\nThis may take a long time. Continue?";
            if (DarkMessageDialog.Show(this, "Deep clean + repair", description, "workflow", "Start workflow", "Cancel", true, null) != DialogResult.OK)
                return;

            Action[] actions = { RemoveTemporaryFiles, RemoveUpdateCache, RunDiskCleanup, RunRepair };
            string[] names = { "Temporary files", "Windows Update downloads", "Disk Cleanup", "System file repair" };
            string previousTitle = Text;
            string currentStep = "Starting maintenance";
            SetBusy(true, currentStep + "...");
            Text = "Winclean - Deep clean + repair";
            ActivityLog.Write("Started: Deep clean + repair");
            try
            {
                for (int i = 0; i < actions.Length; i++)
                {
                    currentStep = names[i];
                    string stepProgress = (i + 1).ToString() + "/" + actions.Length.ToString() + "  " + currentStep + "...";
                    Text = "Winclean - " + stepProgress;
                    SetGlobalStatus(stepProgress);
                    ActivityLog.Write("Started: " + currentStep + " (Deep clean + repair)");
                    await Task.Run(actions[i]);
                    ActivityLog.Write("Finished: " + currentStep + " (Deep clean + repair)");
                }
                ActivityLog.Write("Finished: Deep clean + repair");
                SetBusy(false, "Deep clean + repair finished.");
                DarkMessageDialog.Show(this, "Deep clean + repair", "Deep clean + repair finished. Review each Windows tool's output for details.", "info", "Done", null, false, null);
            }
            catch (Exception ex)
            {
                ActivityLog.Write("Deep clean + repair stopped at " + currentStep + ": " + ex.Message);
                SetBusy(false, "Maintenance stopped at " + currentStep + ".");
                DarkMessageDialog.Show(this, "Maintenance stopped", "Deep clean + repair stopped at '" + currentStep + "'. Later steps were not run.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
            }
            finally
            {
                Text = previousTitle;
                if (busy) SetBusy(false, null);
            }
        }

        private void ShowActivityLog()
        {
            using (var dialog = new ActivityLogDialog()) dialog.ShowDialog(this);
        }

        private void ShowRating()
        {
            using (var dialog = new RatingDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                ActivityLog.Write("User rating: " + dialog.Rating.ToString() + "/10 (local only)");
                SetGlobalStatus("Local rating recorded (" + dialog.Rating.ToString() + "/10).");
                DarkMessageDialog.Show(this, "Winclean feedback", "Thanks for the feedback (" + dialog.Rating.ToString() + "/10). The rating stays on this PC and is not sent anywhere.", "info", "Done", null, false, null);
            }
        }

        private async Task RunNetworkToolsAsync()
        {
            using (var dialog = new NetworkToolsDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedAction == 0) return;
                bool resetWinsock = dialog.SelectedAction == 2 || dialog.SelectedAction == 3;
                bool flushDns = dialog.SelectedAction == 1 || dialog.SelectedAction == 3;
                if (resetWinsock && DarkMessageDialog.Show(this, "Confirm Winsock reset", "Resetting Winsock may affect VPN, security, or network-filter software. You should restart Windows afterwards.\r\n\r\nContinue?", "warning", "Reset Winsock", "Cancel", true, null) != DialogResult.OK)
                    return;
                await RunMaintenanceAsync(flushDns && resetWinsock ? "Flush DNS and reset Winsock" : (flushDns ? "Flush DNS cache" : "Reset Winsock"), delegate
                {
                    if (flushDns)
                    {
                        string ipconfig = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "ipconfig.exe");
                        using (var process = Process.Start(new ProcessStartInfo { FileName = ipconfig, Arguments = "/flushdns", UseShellExecute = true }))
                        {
                            if (process == null) throw new InvalidOperationException("ipconfig did not start.");
                            process.WaitForExit();
                            if (process.ExitCode != 0) throw new InvalidOperationException("ipconfig returned " + process.ExitCode + ".");
                        }
                    }
                    if (resetWinsock) AppScanner.RunPowerShellElevated("netsh winsock reset; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }");
                });
            }
        }

        private async Task RunFolderLockerAsync()
        {
            using (var choice = new DarkChoiceDialog(
                "Folder locker",
                "ACL access-control lock (not encryption; administrators can still access files).",
                "lock",
                new string[] { "Lock a folder", "Unlock a folder" },
                new string[] {
                    "Choose a personal folder, set a password, and back up its original permissions locally.",
                    "Verify your password and restore saved permissions on a Winclean-locked folder."
                }))
            {
                if (choice.ShowDialog(this) != DialogResult.OK) return;
                if (choice.SelectedChoice == 0)
                {
                    using (var picker = new FolderBrowserDialog { Description = "Choose a personal folder to lock. Do not select Windows, application, or profile root folders.", ShowNewFolderButton = false })
                    {
                        if (picker.ShowDialog(this) != DialogResult.OK) return;
                        string password;
                        if (!PromptForPassword(this, "Set folder password", true, out password)) return;
                        SetBusy(true, "Locking folder...");
                        try
                        {
                            await Task.Run(delegate { FolderLockManager.Lock(picker.SelectedPath, password); });
                            ActivityLog.Write("Folder locked: " + picker.SelectedPath);
                            SetBusy(false, "Folder locked.");
                            DarkMessageDialog.Show(this, "Folder locked", "Folder locked. To unlock it later, choose Folder locker > Unlock and select the same folder. The original permissions are backed up locally.\r\n\r\nThis does not encrypt the files and is not a substitute for a backup.", "lock", "Done", null, false, null);
                        }
                        catch (Exception ex)
                        {
                            SetBusy(false, "Folder lock failed.");
                            DarkMessageDialog.Show(this, "Folder lock failed", "Winclean could not lock this folder. Its permissions were restored if the lock did not complete.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
                        }
                    }
                }
                else
                {
                    string[] folders = FolderLockManager.GetLockedFolders();
                    if (folders.Length == 0)
                    {
                        DarkMessageDialog.Show(this, "Folder locker", "No Winclean-locked folders were found for this Windows account.", "info", "OK", null, false, null);
                        return;
                    }
                    string path;
                    using (var picker = new LockedFolderDialog(folders))
                    {
                        if (picker.ShowDialog(this) != DialogResult.OK) return;
                        path = picker.SelectedPath;
                    }
                    string password;
                    if (!PromptForPassword(this, "Unlock folder", false, out password)) return;
                    SetBusy(true, "Unlocking folder...");
                    try
                    {
                        await Task.Run(delegate { FolderLockManager.Unlock(path, password); });
                        ActivityLog.Write("Folder unlocked: " + path);
                        SetBusy(false, "Folder unlocked.");
                        DarkMessageDialog.Show(this, "Folder unlocked", "Folder unlocked. Its original permissions have been restored.", "lock", "Done", null, false, null);
                    }
                    catch (Exception ex)
                    {
                        SetBusy(false, "Folder unlock failed.");
                        DarkMessageDialog.Show(this, "Folder unlock failed", "Winclean could not unlock this folder. The saved permissions are still available to retry.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
                    }
                }
            }
        }

        private static bool PromptForPassword(IWin32Window owner, string title, bool confirm, out string password)
        {
            using (var dialog = new PasswordDialog(title, confirm))
            {
                if (dialog.ShowDialog(owner) == DialogResult.OK)
                {
                    password = dialog.Password;
                    return true;
                }
            }
            password = null;
            return false;
        }

        private async Task RunDriverToolsAsync()
        {
            string driverCount = "Driver package count unavailable.";
            SetBusy(true, "Inspecting driver store...");
            try
            {
                string output = await Task.Run(delegate { return AppScanner.RunPowerShell("(& pnputil.exe /enum-drivers 2>$null | Select-String -Pattern 'oem[0-9]+\\.inf' | Measure-Object).Count", true); });
                int count;
                if (Int32.TryParse(output.Trim(), out count)) driverCount = count.ToString("N0") + " third-party driver packages are in the driver store.";
            }
            catch { }
            finally { SetBusy(false, null); }

            using (var choice = new DarkChoiceDialog(
                "Driver tools",
                driverCount,
                "driver",
                new string[] { "Open Windows Update", "List installed drivers", "Export driver backup" },
                new string[] {
                    "Check for driver and Windows updates in Windows Settings.",
                    "Open pnputil /enum-drivers to review third-party packages.",
                    "Export third-party driver packages to Desktop\\winclean-drivers (requires UAC)."
                }))
            {
                if (choice.ShowDialog(this) != DialogResult.OK) return;
                if (choice.SelectedChoice == 0)
                {
                    Process.Start(new ProcessStartInfo { FileName = "ms-settings:windowsupdate", UseShellExecute = true });
                    return;
                }
                if (choice.SelectedChoice == 1)
                {
                    await RunMaintenanceAsync("List installed drivers", delegate
                    {
                        using (var p = Process.Start(new ProcessStartInfo { FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "pnputil.exe"), Arguments = "/enum-drivers", UseShellExecute = true }))
                        {
                            if (p == null) throw new InvalidOperationException("pnputil did not start.");
                            p.WaitForExit();
                        }
                    });
                    return;
                }
                string destination = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "winclean-drivers");
                if (DarkMessageDialog.Show(this, "Driver backup", "Export third-party driver packages to:\r\n" + destination + "\r\n\r\nContinue?", "driver", "Export drivers", "Cancel", false, null) != DialogResult.OK)
                    return;
                await RunMaintenanceAsync("Driver backup", delegate
                {
                    AppScanner.RunPowerShellElevated("$p='" + destination.Replace("'", "''") + "'; New-Item -ItemType Directory -Force -Path $p | Out-Null; pnputil.exe /export-driver '*' $p; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }");
                });
            }
        }

        private async Task InstallRecommendedAppAsync()
        {
            using (var choice = new DarkChoiceDialog(
                "Recommended apps",
                "Winclean installs packages through winget and accepts package/source agreements.",
                "star",
                new string[] { "Install LocalSend", "Install Oracle Java (JRE)" },
                new string[] {
                    "Open-source local network file sharing (winget id: localsend).",
                    "Oracle Java Runtime Environment (winget id: Oracle.JavaRuntimeEnvironment)."
                }))
            {
                if (choice.ShowDialog(this) != DialogResult.OK) return;
                string package = choice.SelectedChoice == 0 ? "localsend" : "Oracle.JavaRuntimeEnvironment";
                await RunMaintenanceAsync("Install " + package, delegate
                {
                    EnsureWinget();
                    using (var p = Process.Start(new ProcessStartInfo { FileName = "winget.exe", Arguments = "install --id " + package + " -e --accept-package-agreements --accept-source-agreements", UseShellExecute = true }))
                    {
                        if (p == null) throw new InvalidOperationException("winget did not start.");
                        p.WaitForExit();
                        if (p.ExitCode != 0) throw new InvalidOperationException("winget returned " + p.ExitCode + ".");
                    }
                });
            }
        }

        private async Task EmptyRecycleBinAsync()
        {
            if (DarkMessageDialog.Show(this, "Empty Recycle Bin", "Empty the Recycle Bin for all drives?\r\n\r\nThis permanently deletes items in the Recycle Bin and cannot be undone.", "trash", "Empty Recycle Bin", "Cancel", true, null) != DialogResult.OK)
                return;
            SetBusy(true, "Emptying the Recycle Bin...");
            ActivityLog.Write("Started: Empty Recycle Bin");
            try
            {
                await Task.Run(delegate { AppScanner.RunPowerShell("Clear-RecycleBin -Force -ErrorAction Stop", false); });
                ActivityLog.Write("Finished: Empty Recycle Bin");
                SetBusy(false, "Recycle Bin emptied.");
                DarkMessageDialog.Show(this, "Recycle Bin", "Recycle Bin cleanup finished.", "info", "Done", null, false, null);
            }
            catch (Exception ex)
            {
                ActivityLog.Write("Failed: Empty Recycle Bin (" + ex.Message + ")");
                SetBusy(false, "Recycle Bin cleanup failed.");
                DarkMessageDialog.Show(this, "Recycle Bin", "Recycle Bin cleanup failed.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
            }
        }

        private async Task AnalyzeDiskAsync()
        {
            SetBusy(true, "Measuring cleanup targets (read-only)...");
            try
            {
                var report = await Task.Run(delegate
                {
                    string script = @"$targets=New-Object System.Collections.Generic.List[string];$targets.Add($env:TEMP);$targets.Add((Join-Path $env:WINDIR 'Temp'));$targets.Add((Join-Path $env:PUBLIC 'temp'));$targets.Add((Join-Path $env:SystemDrive '$Recycle.Bin'));$targets.Add((Join-Path $env:WINDIR 'SoftwareDistribution\\Download'));$targets.Add((Join-Path $env:ProgramData 'Microsoft\\Windows\\DeliveryOptimization\\Cache'));$targets.Add((Join-Path $env:ProgramData 'Microsoft\\Windows\\WER\\ReportArchive'));$roots=@(@{Path=(Join-Path $env:LOCALAPPDATA 'Google\\Chrome\\User Data');Caches=@('Cache','Code Cache','GPUCache')},@{Path=(Join-Path $env:LOCALAPPDATA 'Microsoft\\Edge\\User Data');Caches=@('Cache','Code Cache','GPUCache')},@{Path=(Join-Path $env:LOCALAPPDATA 'Mozilla\\Firefox\\Profiles');Caches=@('cache2')});foreach($root in $roots){if(Test-Path -LiteralPath $root.Path){foreach($profile in Get-ChildItem -LiteralPath $root.Path -Directory -Force -ErrorAction SilentlyContinue){foreach($cache in $root.Caches){$targets.Add((Join-Path $profile.FullName $cache))}}}};foreach($path in $targets){$bytes=0L;$count=0L;if(Test-Path -LiteralPath $path){Get-ChildItem -LiteralPath $path -Force -Recurse -File -ErrorAction SilentlyContinue|ForEach-Object{$bytes+=$_.Length;$count++}};'{0}|{1:N0} MB|{2:N0} files' -f $path,($bytes/1MB),$count }";
                    return AppScanner.RunPowerShell(script, true);
                });
                SetBusy(false, "Disk analysis complete (read-only).");
                using (var dialog = new ReportDialog("Disk analysis (read-only)", "Measured common cleanup locations without modifying any files.", report, true))
                    dialog.ShowDialog(this);
            }
            catch (Exception ex)
            {
                SetBusy(false, "Disk analysis failed.");
                DarkMessageDialog.Show(this, "Disk analysis", "Analysis failed. Nothing was changed.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
            }
        }

        private async Task RunDiskCheckAsync()
        {
            using (var dialog = new DiskCheckDialog(DriveInfo.GetDrives().Where(drive => drive.IsReady).Select(drive => drive.Name).ToArray()))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string drive = dialog.SelectedDrive;
                bool repair = dialog.RepairErrors;
                if (repair && DarkMessageDialog.Show(this, "Confirm disk repair", "CHKDSK /F changes filesystem metadata and may schedule the repair for your next restart. Back up important files first.\r\n\r\nContinue?", "warning", "Run CHKDSK /F", "Cancel", true, null) != DialogResult.OK)
                    return;
                await RunMaintenanceAsync((repair ? "Check and repair " : "Read-only disk check ") + drive, delegate
                {
                    string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "chkdsk.exe");
                    string args = drive.TrimEnd('\\') + (repair ? " /F" : "");
                    using (var p = Process.Start(new ProcessStartInfo { FileName = exe, Arguments = args, UseShellExecute = true, Verb = repair ? "runas" : null })) { if (p != null) p.WaitForExit(); }
                });
            }
        }

        private void ShowSystemInfo()
        {
            string script = "$os=Get-CimInstance Win32_OperatingSystem;$cpu=Get-CimInstance Win32_Processor|Select-Object -First 1;$cs=Get-CimInstance Win32_ComputerSystem; 'Windows: '+$os.Caption+' ('+$os.Version+' build '+$os.BuildNumber+')';'CPU: '+$cpu.Name;'Memory: '+[math]::Round($cs.TotalPhysicalMemory/1GB,1)+' GB';Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3'|ForEach-Object{'Disk '+$_.DeviceID+': '+[math]::Round($_.FreeSpace/1GB,1)+' GB free of '+[math]::Round($_.Size/1GB,1)+' GB'}";
            try
            {
                string output = AppScanner.RunPowerShell(script, true);
                using (var dialog = new ReportDialog("System information", "Hardware, operating system and fixed-drive summary for this PC.", output, false))
                    dialog.ShowDialog(this);
            }
            catch (Exception ex)
            {
                DarkMessageDialog.Show(this, "System information", ex.Message, "error", "Close", null, false, null);
            }
        }

        private static void RemoveTemporaryFiles()
        {
            RemoveContents(Path.GetTempPath());
            string script = "$roots=@((Join-Path $env:WINDIR 'Temp'),(Join-Path $env:PUBLIC 'temp'));foreach($root in $roots){if(-not(Test-Path -LiteralPath $root -PathType Container)){continue};try{if(([IO.File]::GetAttributes($root) -band [IO.FileAttributes]::ReparsePoint) -ne 0){continue}}catch{continue};$pending=New-Object 'System.Collections.Generic.Stack[string]';$dirs=New-Object 'System.Collections.Generic.List[string]';$pending.Push($root);while($pending.Count -gt 0){$current=$pending.Pop();try{foreach($entry in [IO.Directory]::EnumerateFileSystemEntries($current)){try{$attr=[IO.File]::GetAttributes($entry);if(($attr -band [IO.FileAttributes]::ReparsePoint) -ne 0){if(($attr -band [IO.FileAttributes]::Directory) -ne 0){[IO.Directory]::Delete($entry,$false)}else{[IO.File]::Delete($entry)};continue};if(($attr -band [IO.FileAttributes]::Directory) -ne 0){$dirs.Add($entry);$pending.Push($entry)}else{[IO.File]::SetAttributes($entry,[IO.FileAttributes]::Normal);[IO.File]::Delete($entry)}}catch{}}}catch{}};for($i=$dirs.Count-1;$i -ge 0;$i--){try{[IO.Directory]::Delete($dirs[$i],$false)}catch{}}}";
            AppScanner.RunPowerShellElevated(script);
        }

        private static void RemoveBrowserCaches()
        {
            string[] roots = {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Google", "Chrome", "User Data"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Edge", "User Data")
            };
            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (string profile in Directory.GetDirectories(root))
                    foreach (string pattern in new string[] { "Cache", "Code Cache", "GPUCache" })
                        RemoveContents(Path.Combine(profile, pattern));
            }
            string firefox = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mozilla", "Firefox", "Profiles");
            if (Directory.Exists(firefox))
                foreach (string profile in Directory.GetDirectories(firefox))
                {
                    RemoveContents(Path.Combine(profile, "cache2"));
                    RemoveContents(Path.Combine(profile, "startupCache"));
                }
        }

        private static void RemoveUpdateCache()
        {
            string script = "$ErrorActionPreference='Stop';$names=@('wuauserv','bits');$stopped=@();try{foreach($n in $names){$s=Get-Service -Name $n -ErrorAction SilentlyContinue;if($s -and $s.Status -eq 'Running'){Stop-Service -Name $n -Force -ErrorAction Stop;$stopped+=$n}};$p=Join-Path $env:WINDIR 'SoftwareDistribution\\Download';if(Test-Path -LiteralPath $p){Get-ChildItem -LiteralPath $p -Force -ErrorAction SilentlyContinue|Remove-Item -Force -Recurse -ErrorAction Stop};try{Delete-DeliveryOptimizationCache -Force -ErrorAction SilentlyContinue}catch{}}finally{foreach($n in $stopped){Start-Service -Name $n -ErrorAction SilentlyContinue}};$dism=Join-Path $env:WINDIR 'System32\\Dism.exe';& $dism /online /Cleanup-Image /StartComponentCleanup;if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}";
            AppScanner.RunPowerShellElevated(script);
        }

        private static void RunWingetUpdates()
        {
            EnsureWinget();
            using (var p = Process.Start(new ProcessStartInfo { FileName = "winget.exe", Arguments = "upgrade --all --accept-package-agreements --accept-source-agreements", UseShellExecute = true }))
            {
                if (p == null) throw new InvalidOperationException("winget did not start.");
                p.WaitForExit();
                if (p.ExitCode != 0) throw new InvalidOperationException("winget returned " + p.ExitCode + ".");
            }
        }

        private static void EnsureWinget()
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo { FileName = "where.exe", Arguments = "winget", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true }))
                {
                    p.WaitForExit();
                    if (p.ExitCode != 0) throw new InvalidOperationException("winget was not found. Install or update App Installer from Microsoft Store.");
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                throw new InvalidOperationException("winget was not found. Install or update App Installer from Microsoft Store.");
            }
        }

        private static void RunDiskCleanup()
        {
            string cleanmgr = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "cleanmgr.exe");
            if (!File.Exists(cleanmgr)) throw new InvalidOperationException("Windows Disk Cleanup (cleanmgr.exe) is not available on this system.");
            string script = "$ErrorActionPreference='Stop';$root='HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VolumeCaches';$protected=@('Recycle Bin','Previous Installations','Windows ESD installation files','User file versions','Downloads');$saved=@{};Get-ChildItem -LiteralPath $root -ErrorAction Stop|ForEach-Object{$key=Get-Item -LiteralPath $_.PSPath;$exists=$key.GetValueNames() -contains 'StateFlags0001';$saved[$_.PSPath]=[pscustomobject]@{Exists=$exists;Value=$(if($exists){$key.GetValue('StateFlags0001',$null,'DoNotExpandEnvironmentNames')});Kind=$(if($exists){$key.GetValueKind('StateFlags0001')})};if($protected -contains $_.PSChildName){Remove-ItemProperty -LiteralPath $_.PSPath -Name StateFlags0001 -ErrorAction SilentlyContinue}else{New-ItemProperty -LiteralPath $_.PSPath -Name StateFlags0001 -PropertyType DWord -Value 2 -Force|Out-Null}};try{$p=Start-Process -FilePath '" + cleanmgr.Replace("'", "''") + "' -ArgumentList '/sagerun:1' -Wait -PassThru;if($p.ExitCode -ne 0){exit $p.ExitCode}}finally{foreach($path in $saved.Keys){$state=$saved[$path];if($state.Exists){New-ItemProperty -LiteralPath $path -Name StateFlags0001 -PropertyType $state.Kind -Value $state.Value -Force|Out-Null}else{Remove-ItemProperty -LiteralPath $path -Name StateFlags0001 -ErrorAction SilentlyContinue}}}";
            AppScanner.RunPowerShellElevated(script);
        }

        private static void RunComponentCleanup()
        {
            using (var p = Process.Start(new ProcessStartInfo { FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "Dism.exe"), Arguments = "/Online /Cleanup-Image /StartComponentCleanup", UseShellExecute = true, Verb = "runas" }))
            {
                if (p == null) throw new InvalidOperationException("DISM did not start.");
                p.WaitForExit();
                if (p.ExitCode != 0) throw new InvalidOperationException("DISM returned " + p.ExitCode + ".");
            }
        }

        private static void RunRepair()
        {
            string dism = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "Dism.exe");
            using (var p = Process.Start(new ProcessStartInfo { FileName = dism, Arguments = "/Online /Cleanup-Image /RestoreHealth", UseShellExecute = true, Verb = "runas" }))
            {
                if (p == null) throw new InvalidOperationException("DISM did not start.");
                p.WaitForExit();
                if (p.ExitCode != 0) throw new InvalidOperationException("DISM returned " + p.ExitCode + ". SFC was not run because the component store repair failed.");
            }
            using (var p = Process.Start(new ProcessStartInfo { FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "sfc.exe"), Arguments = "/scannow", UseShellExecute = true, Verb = "runas" }))
            {
                if (p == null) throw new InvalidOperationException("SFC did not start.");
                p.WaitForExit();
                if (p.ExitCode != 0) throw new InvalidOperationException("SFC returned " + p.ExitCode + ".");
            }
        }

        private static void CreateRestorePoint()
        {
            AppScanner.RunPowerShellElevated("$ErrorActionPreference='Stop'; Checkpoint-Computer -Description 'Winclean' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop");
        }

        private static void RemoveContents(string path)
        {
            if (!Directory.Exists(path)) return;
            DirectoryInfo root;
            try { root = new DirectoryInfo(path); if ((root.Attributes & FileAttributes.ReparsePoint) != 0) return; }
            catch { return; }
            foreach (string file in Directory.GetFiles(path))
            {
                try
                {
                    if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue;
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                }
                catch { }
            }
            foreach (string directory in Directory.GetDirectories(path))
            {
                try
                {
                    var child = new DirectoryInfo(directory);
                    if ((child.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    RemoveContents(directory);
                    Directory.Delete(directory, false);
                }
                catch { }
            }
        }

        private async Task LoadAppsAsync(string preserveIdentity)
        {
            if (busy) return;
            SetBusy(true, "Reading installed applications...");
            status.Text = "Reading installed applications...";
            try
            {
                var result = await Task.Run(delegate { return AppScanner.Load(); });
                allApps.Clear();
                allApps.AddRange(result);
                ShowFilteredApps();
                if (!String.IsNullOrEmpty(preserveIdentity))
                {
                    for (int i = 0; i < grid.Rows.Count; i++)
                    {
                        var item = grid.Rows[i].DataBoundItem as AppEntry;
                        if (item != null && item.Identity == preserveIdentity)
                        {
                            grid.Rows[i].Selected = true;
                            break;
                        }
                    }
                }
                SetBusy(false, allApps.Count.ToString("N0") + " applications loaded.");
                SetStatus(allApps.Count.ToString("N0") + " applications found. Select one to see options.");
            }
            catch (Exception ex)
            {
                SetBusy(false, "Could not read installed apps.");
                SetStatus("Could not read the installed-app list: " + ex.Message);
            }
        }

        private void ShowFilteredApps()
        {
            string term = (searchInput.InputText ?? "").Trim();
            IEnumerable<AppEntry> filtered = allApps;
            if (appSourceFilter == "Desktop")
                filtered = filtered.Where(a => a.Source != "Store app");
            else if (appSourceFilter == "Store")
                filtered = filtered.Where(a => a.Source == "Store app");

            if (term.Length > 0)
                filtered = filtered.Where(a => Contains(a.Name, term) || Contains(a.Publisher, term) || Contains(a.Source, term));

            grid.DataSource = null;
            grid.DataSource = filtered.OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            countLabel.Text = grid.Rows.Count.ToString("N0") + " shown  /  " + allApps.Count.ToString("N0") + " total";
            if (relayoutAppToolbar != null) relayoutAppToolbar();
            UpdateSelection();
        }

        private static bool Contains(string text, string term)
        {
            return !String.IsNullOrEmpty(text) && text.IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void UpdateSelection()
        {
            if (grid.CurrentRow != null && grid.CurrentRow.DataBoundItem is AppEntry)
                selected = (AppEntry)grid.CurrentRow.DataBoundItem;
            else
                selected = null;

            detailName.Text = selected == null ? "No app selected" : selected.Name;
            detailPublisher.Text = selected == null ? "-" : (String.IsNullOrWhiteSpace(selected.Publisher) ? "Unknown" : selected.Publisher);
            detailVersion.Text = selected == null ? "-" : (String.IsNullOrWhiteSpace(selected.Version) ? "Not listed" : selected.Version);
            detailSource.Text = selected == null ? "-" : selected.Source;
            detailLocation.Text = selected == null ? "-" : selected.LocationText;

            if (selected == null)
            {
                detailBadge.Visible = false;
                detailBadge.Text = "";
            }
            else
            {
                detailBadge.Text = selected.IsProtected ? "PROTECTED" : (selected.Source == "Store app" ? "STORE APP" : "DESKTOP");
                detailBadge.Visible = true;
                detailBadge.Invalidate();
            }

            bool hasUninstaller = selected != null && (selected.Source == "Store app" || !String.IsNullOrWhiteSpace(selected.UninstallCommand));
            status.Text = selected == null
                ? "Select an app to see its details."
                : (selected.IsProtected ? "This is a Windows component marked as non-removable."
                    : (!hasUninstaller ? "Windows has no registered uninstaller for this entry. Use Settings > Apps to manage it."
                    : "Uninstall opens the app's own uninstaller. Deep clean is a separate, reviewed step."));
            uninstallButton.Enabled = hasUninstaller && !selected.IsProtected && !busy;
        }

        private async Task UninstallSelectedAsync()
        {
            AppEntry app = selected;
            if (app == null || app.IsProtected || busy) return;
            string explanation = app.Source == "Store app"
                ? "Winclean will remove this package from the current Windows account only. Its local app data may remain until you review the optional deep-clean scan."
                : "Winclean will open the uninstaller registered by this application. It will not run a silent uninstall. Review the command below before continuing.";
            string command = app.Source == "Store app" ? "Remove-AppxPackage -Package '" + app.PackageFullName + "' (current account only)" : AppScanner.GetUninstallPreview(app);
            if (command.StartsWith("Not supported by Winclean:", StringComparison.Ordinal))
            {
                DarkMessageDialog.Show(this, "Use Windows Settings", app.Name + "\r\n\r\n" + explanation + "\r\n\r\nUse Windows Settings > Apps > Installed apps to remove it instead.", "info", "OK", null, false, command);
                return;
            }
            if (DarkMessageDialog.Show(this, "Uninstall " + app.Name, app.Name + "\r\n\r\n" + explanation, "warning", "Run uninstaller", "Cancel", true, command) != DialogResult.OK)
                return;

            SetBusy(true, "Waiting for the uninstaller to finish...");
            ActivityLog.Write("Uninstall requested: " + app.Name);
            try
            {
                int exitCode = await Task.Run(delegate { return AppScanner.Uninstall(app); });
                if (exitCode != 0 && exitCode != 3010 && exitCode != 1641)
                {
                    ActivityLog.Write("Uninstaller failed: " + app.Name + " (exit code " + exitCode.ToString() + ")");
                    SetBusy(false, "Uninstaller exited with code " + exitCode.ToString() + ".");
                    DarkMessageDialog.Show(this, "Uninstall result", "The uninstaller returned exit code " + exitCode + ". The app may still be installed. Winclean will refresh the list, but will not clean leftovers automatically.", "info", "OK", null, false, null);
                    await LoadAppsAsync(null);
                    return;
                }
                SetBusy(false, "Uninstaller finished.");
                ActivityLog.Write("Uninstaller finished: " + app.Name + " (exit code " + exitCode.ToString() + ")");
                await LoadAppsAsync(null);
                if (exitCode == 3010 || exitCode == 1641)
                {
                    DarkMessageDialog.Show(this, "Restart required", "The uninstaller requested a restart. Winclean will not offer deep cleanup until after Windows restarts. Refresh the app list afterwards to check for leftovers.", "info", "OK", null, false, null);
                    return;
                }
                bool stillInstalled = allApps.Any(a => String.Equals(a.Identity, app.Identity, StringComparison.OrdinalIgnoreCase));
                if (stillInstalled)
                {
                    DarkMessageDialog.Show(this, "App still installed", "The uninstaller finished, but this app is still listed in Windows. Winclean will not offer deep cleanup because the uninstall may not have completed.", "info", "OK", null, false, null);
                    return;
                }
                if (DarkMessageDialog.Show(this, "Deep clean leftovers?", "Uninstall finished. Do a deep-clean scan for leftover files and registry entries?\r\n\r\nYou will review every candidate before anything is removed. Nothing is selected automatically.", "question", "Scan leftovers", "Skip", false, null) == DialogResult.OK)
                    await ScanAndCleanAsync(app, true);
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                ActivityLog.Write("Uninstall could not start: " + app.Name + " (" + ex.Message + ")");
                SetBusy(false, "Uninstall cancelled.");
                DarkMessageDialog.Show(this, "Uninstall cancelled", "The uninstaller could not be started or its elevation was cancelled.\r\n\r\n" + ex.Message, "info", "OK", null, false, null);
            }
            catch (Exception ex)
            {
                ActivityLog.Write("Uninstall failed: " + app.Name + " (" + ex.Message + ")");
                SetBusy(false, "Uninstall failed.");
                DarkMessageDialog.Show(this, "Uninstall failed", "Winclean could not complete the uninstall request.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
            }
        }

        private async Task ScanAndCleanAsync(AppEntry app, bool launchedAfterUninstall)
        {
            if (app == null || busy) return;
            SetBusy(true, "Checking for exact-name leftovers...");
            status.Text = "Checking for exact-name leftovers...";
            List<CleanupCandidate> candidates;
            ActivityLog.Write("Deep-clean scan started: " + app.Name);
            try
            {
                candidates = await Task.Run(delegate { return AppScanner.FindLeftovers(app); });
                SetBusy(false, "Leftover scan complete.");
            }
            catch (Exception ex)
            {
                ActivityLog.Write("Deep-clean scan failed: " + app.Name + " (" + ex.Message + ")");
                SetBusy(false, "Leftover scan failed.");
                DarkMessageDialog.Show(this, "Scan failed", "The leftover scan failed. Nothing was changed.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
                return;
            }

            if (candidates.Count == 0)
            {
                ActivityLog.Write("Deep-clean scan found no candidates: " + app.Name);
                DarkMessageDialog.Show(this, "Deep-clean scan", launchedAfterUninstall ? "Uninstall finished. No exact-name leftovers were found." : "No exact-name leftovers were found. Nothing was changed.", "info", "OK", null, false, null);
                return;
            }
            using (var dialog = new CleanupForm(app, candidates))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                List<CleanupCandidate> selectedCandidates = dialog.SelectedCandidates;
                SetBusy(true, "Backing up registry entries and cleaning selected leftovers...");
                ActivityLog.Write("Deep-clean confirmed: " + selectedCandidates.Count.ToString() + " candidates for " + app.Name);
                try
                {
                    var result = await Task.Run(delegate { return AppScanner.Clean(selectedCandidates); });
                    var text = String.Join(Environment.NewLine, result.ToArray());
                    ActivityLog.Write("Deep-clean finished: " + app.Name + " (" + result.Count.ToString() + " result lines)");
                    SetBusy(false, "Deep clean finished.");
                    DarkMessageDialog.Show(this, "Deep-clean results", "Registry backups are kept in the Winclean Backups folder. Deleted folders were sent to the Recycle Bin.", "info", "Done", null, false, text);
                }
                catch (Exception ex)
                {
                    ActivityLog.Write("Deep-clean failed: " + app.Name + " (" + ex.Message + ")");
                    SetBusy(false, "Deep clean stopped with error.");
                    DarkMessageDialog.Show(this, "Deep-clean error", "Cleanup stopped. Any registry keys removed before the error were exported first.\r\n\r\n" + ex.Message, "error", "Close", null, false, null);
                }
            }
        }

        private void SetBusy(bool value, string message)
        {
            busy = value;
            Cursor = value ? Cursors.WaitCursor : Cursors.Default;
            busyBar.Active = value;
            statusDot.Invalidate();
            foreach (ActionCard card in actionCards) card.Enabled = !value;
            foreach (ModernButton btn in interactiveButtons) btn.Enabled = !value;
            navMaintenance.Enabled = !value;
            navTools.Enabled = !value;
            subNavSystem.Enabled = !value;
            subNavApps.Enabled = !value;
            subNavPreferences.Enabled = !value;
            UpdateSelection();
            if (message != null) SetGlobalStatus(message);
        }

        private void SetGlobalStatus(string text)
        {
            globalStatusLabel.Text = String.IsNullOrEmpty(text) ? "Ready" : text;
        }

        private void SetStatus(string text)
        {
            if (selected == null) status.Text = text;
        }
    }

    internal static class ActivityLog
    {
        private static readonly string LogDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Winclean", "Logs");
        private static readonly string LogFile = Path.Combine(LogDirectory, "activity.log");

        public static void Write(string message)
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
                File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + (message ?? "") + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        public static string ReadRecent()
        {
            if (!File.Exists(LogFile)) return "No activity has been recorded yet.";
            const int maxBytes = 262144;
            using (var stream = new FileStream(LogFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long start = Math.Max(0, stream.Length - maxBytes);
                stream.Position = start;
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    string text = reader.ReadToEnd();
                    if (start > 0)
                    {
                        int firstLine = text.IndexOfAny(new char[] { '\r', '\n' });
                        text = firstLine < 0 ? "" : text.Substring(firstLine + 1).TrimStart('\r', '\n');
                        return "(Showing the most recent activity; older entries were omitted.)" + Environment.NewLine + text;
                    }
                    return text;
                }
            }
        }

        public static string DirectoryPath { get { return LogDirectory; } }
    }

    internal sealed class ActivityLogDialog : Form
    {
        private readonly TextBox content = new TextBox();

        public ActivityLogDialog()
        {
            Text = "Winclean activity";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(640, 420);
            Size = new Size(800, 540);
            UiTheme.ConfigureForm(this);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 20, 22, 18), ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            Controls.Add(layout);

            var header = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background };
            header.Controls.Add(new Label { Text = "Recent Winclean activity", Font = new Font("Segoe UI Semibold", 13.5F, FontStyle.Bold), ForeColor = UiTheme.Text, AutoSize = true, Location = new Point(0, 0) });
            header.Controls.Add(new Label { Text = ActivityLog.DirectoryPath, Font = new Font("Segoe UI", 8.5F), ForeColor = UiTheme.Muted, AutoSize = true, Location = new Point(2, 26) });
            layout.Controls.Add(header, 0, 0);

            var logWrap = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = UiTheme.Surface };
            logWrap.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, logWrap.Width - 1, logWrap.Height - 1), 8))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            content.Dock = DockStyle.Fill;
            content.Multiline = true;
            content.ReadOnly = true;
            content.BorderStyle = BorderStyle.None;
            content.WordWrap = false;
            content.ScrollBars = ScrollBars.Both;
            content.BackColor = UiTheme.Surface;
            content.ForeColor = UiTheme.Text;
            content.Font = new Font("Consolas", 9.25F);
            logWrap.Controls.Add(content);
            layout.Controls.Add(logWrap, 0, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 12, 0, 0), BackColor = UiTheme.Background };
            var close = new ModernButton { Text = "Close", Kind = ModernButtonKind.Primary, Width = 96, Height = 36, DialogResult = DialogResult.Cancel, Margin = new Padding(10, 0, 0, 0) };
            var openFolder = new ModernButton { Text = "Open log folder", Kind = ModernButtonKind.Secondary, Width = 134, Height = 36, Margin = new Padding(10, 0, 0, 0) };
            var refresh = new ModernButton { Text = "Refresh", Kind = ModernButtonKind.Secondary, Width = 96, Height = 36 };
            openFolder.Click += delegate { Process.Start(new ProcessStartInfo { FileName = ActivityLog.DirectoryPath, UseShellExecute = true }); };
            refresh.Click += delegate { LoadContent(); };
            buttons.Controls.Add(close);
            buttons.Controls.Add(openFolder);
            buttons.Controls.Add(refresh);
            layout.Controls.Add(buttons, 0, 2);
            AcceptButton = close;
            CancelButton = close;
            LoadContent();
        }

        private void LoadContent()
        {
            try { content.Text = ActivityLog.ReadRecent(); content.SelectionStart = content.TextLength; content.ScrollToCaret(); }
            catch (Exception ex) { content.Text = "Could not read the activity log: " + ex.Message; }
        }
    }

    internal sealed class PasswordDialog : Form
    {
        private readonly ModernInputBox password = new ModernInputBox();
        private readonly ModernInputBox confirmation = new ModernInputBox();
        private readonly Label warningLabel = new Label();
        private readonly bool confirmPassword;

        public string Password { get { return password.InputText; } }

        public PasswordDialog(string title, bool confirm)
        {
            confirmPassword = confirm;
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            UiTheme.ConfigureForm(this);
            ClientSize = new Size(440, confirm ? 250 : 185);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 16), ColumnCount = 1, RowCount = confirm ? 6 : 4, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            if (confirm)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            }
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            layout.Controls.Add(new Label { Text = confirm ? "Choose a password (at least 8 characters):" : "Enter the folder password:", AutoSize = true, ForeColor = UiTheme.Text }, 0, 0);
            password.Dock = DockStyle.Fill;
            password.UseSystemPasswordChar = true;
            password.MaxLength = 256;
            password.PlaceholderText = confirm ? "Minimum 8 characters" : "Folder password";
            layout.Controls.Add(password, 0, 1);

            int nextRow = 2;
            if (confirm)
            {
                layout.Controls.Add(new Label { Text = "Confirm password:", AutoSize = true, ForeColor = UiTheme.Text }, 0, nextRow++);
                confirmation.Dock = DockStyle.Fill;
                confirmation.UseSystemPasswordChar = true;
                confirmation.MaxLength = 256;
                confirmation.PlaceholderText = "Re-enter password";
                layout.Controls.Add(confirmation, 0, nextRow++);
            }

            warningLabel.AutoSize = true;
            warningLabel.ForeColor = UiTheme.Warning;
            warningLabel.Font = new Font("Segoe UI", 8.5F);
            layout.Controls.Add(warningLabel, 0, nextRow++);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0), BackColor = UiTheme.Background };
            var ok = new ModernButton { Text = "Continue", Kind = ModernButtonKind.Primary, Width = 104, Height = 36, Margin = new Padding(10, 0, 0, 0) };
            var cancel = new ModernButton { Text = "Cancel", Kind = ModernButtonKind.Secondary, Width = 92, Height = 36, DialogResult = DialogResult.Cancel };
            ok.Click += delegate
            {
                if (confirmPassword && password.InputText.Length < 8)
                {
                    warningLabel.Text = "Use a password of at least 8 characters.";
                    password.FocusInput();
                    return;
                }
                if (confirmPassword && !String.Equals(password.InputText, confirmation.InputText, StringComparison.Ordinal))
                {
                    warningLabel.Text = "The passwords do not match.";
                    confirmation.ClearInput();
                    confirmation.FocusInput();
                    return;
                }
                if (password.InputText.Length == 0)
                {
                    warningLabel.Text = "Enter the folder password.";
                    password.FocusInput();
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, nextRow);
            AcceptButton = ok;
            CancelButton = cancel;
            Shown += delegate { password.FocusInput(); };
        }
    }

    internal sealed class LockedFolderDialog : Form
    {
        private readonly ListBox folders = new ListBox();
        public string SelectedPath { get { return folders.SelectedItem as string; } }

        public LockedFolderDialog(IEnumerable<string> paths)
        {
            Text = "Choose a locked folder";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            UiTheme.ConfigureForm(this);
            ClientSize = new Size(560, 260);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 16), ColumnCount = 1, RowCount = 3, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(layout);

            layout.Controls.Add(new Label { Text = "Select the folder whose original permissions you want to restore:", AutoSize = true, ForeColor = UiTheme.Text }, 0, 0);

            var listWrap = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(6), BackColor = UiTheme.Surface };
            listWrap.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, listWrap.Width - 1, listWrap.Height - 1), 8))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            folders.Dock = DockStyle.Fill;
            folders.BorderStyle = BorderStyle.None;
            folders.BackColor = UiTheme.Surface;
            folders.ForeColor = UiTheme.Text;
            folders.Font = new Font("Segoe UI", 9.5F);
            foreach (string path in paths) folders.Items.Add(path);
            if (folders.Items.Count > 0) folders.SelectedIndex = 0;
            listWrap.Controls.Add(folders);
            layout.Controls.Add(listWrap, 0, 1);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.Background };
            var ok = new ModernButton { Text = "Continue", Kind = ModernButtonKind.Primary, Width = 104, Height = 36, DialogResult = DialogResult.OK, Margin = new Padding(10, 0, 0, 0) };
            var cancel = new ModernButton { Text = "Cancel", Kind = ModernButtonKind.Secondary, Width = 92, Height = 36, DialogResult = DialogResult.Cancel };
            ok.Enabled = folders.Items.Count > 0;
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 2);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    internal sealed class NetworkToolsDialog : Form
    {
        public int SelectedAction { get; private set; }

        public NetworkToolsDialog()
        {
            Text = "Network repair";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            UiTheme.ConfigureForm(this);
            ClientSize = new Size(520, 345);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 16), ColumnCount = 1, RowCount = 5, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            Controls.Add(layout);

            layout.Controls.Add(new Label { Text = "Choose a network repair action. Resetting Winsock may affect VPN or security filters and requires a restart.", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted }, 0, 0);
            layout.Controls.Add(CreateOption("Flush DNS cache", "Run ipconfig /flushdns to clear stale local DNS entries.", "network", null, null, 1), 0, 1);
            layout.Controls.Add(CreateOption("Reset Winsock", "Run netsh winsock reset (requires UAC and Windows restart).", "repair", "Admin", "admin", 2), 0, 2);
            layout.Controls.Add(CreateOption("Flush DNS + Reset Winsock", "Run both DNS flush and Winsock catalog reset.", "workflow", "Admin", "admin", 3), 0, 3);

            var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0), BackColor = UiTheme.Background };
            var cancel = new ModernButton { Text = "Cancel", Kind = ModernButtonKind.Secondary, Width = 96, Height = 34, DialogResult = DialogResult.Cancel };
            footer.Controls.Add(cancel);
            layout.Controls.Add(footer, 0, 4);
            CancelButton = cancel;
        }

        private ActionCard CreateOption(string title, string desc, string icon, string badge, string tone, int action)
        {
            var card = new ActionCard { Dock = DockStyle.Fill, Title = title, Description = desc, IconKey = icon, BadgeText = badge, BadgeTone = tone, Margin = new Padding(0, 0, 0, 8) };
            card.Click += delegate { SelectedAction = action; DialogResult = DialogResult.OK; Close(); };
            return card;
        }
    }

    internal sealed class DiskCheckDialog : Form
    {
        private readonly ComboBox drive = new ComboBox();
        private readonly CheckBox repair = new CheckBox();
        public string SelectedDrive { get { return drive.SelectedItem as string; } }
        public bool RepairErrors { get { return repair.Checked; } }

        public DiskCheckDialog(string[] drives)
        {
            Text = "Disk health check";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            UiTheme.ConfigureForm(this);
            ClientSize = new Size(470, 215);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 16), ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(layout);

            layout.Controls.Add(new Label { Text = "Choose a drive to check:", AutoSize = true, ForeColor = UiTheme.Text }, 0, 0);
            drive.DropDownStyle = ComboBoxStyle.DropDownList;
            drive.BackColor = UiTheme.Elevated;
            drive.ForeColor = UiTheme.Text;
            drive.FlatStyle = FlatStyle.Flat;
            drive.Font = new Font("Segoe UI", 9.5F);
            drive.Width = 170;
            foreach (string item in drives) drive.Items.Add(item);
            if (drive.Items.Count > 0) drive.SelectedIndex = 0;
            layout.Controls.Add(drive, 0, 1);

            var repairWrap = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Padding = new Padding(12, 8, 12, 8) };
            repairWrap.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, repairWrap.Width - 1, repairWrap.Height - 1), 8))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            repair.Text = "Attempt to fix file-system errors (/F; may require restart)";
            repair.Dock = DockStyle.Fill;
            repair.BackColor = UiTheme.Surface;
            repair.ForeColor = UiTheme.Text;
            repairWrap.Controls.Add(repair);
            layout.Controls.Add(repairWrap, 0, 2);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.Background };
            var ok = new ModernButton { Text = "Run check", Kind = ModernButtonKind.Primary, Width = 110, Height = 36, DialogResult = DialogResult.OK, Margin = new Padding(10, 0, 0, 0) };
            var cancel = new ModernButton { Text = "Cancel", Kind = ModernButtonKind.Secondary, Width = 92, Height = 36, DialogResult = DialogResult.Cancel };
            ok.Enabled = drives.Length > 0;
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 0, 3);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    internal sealed class CleanupForm : Form
    {
        private readonly CheckedListBox items = new CheckedListBox();
        private readonly Label selectedCount = new Label();

        public List<CleanupCandidate> SelectedCandidates
        {
            get { return items.CheckedItems.Cast<CleanupCandidate>().ToList(); }
        }

        public CleanupForm(AppEntry app, List<CleanupCandidate> candidates)
        {
            Text = "Review leftovers - " + app.Name;
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(680, 470);
            Size = new Size(820, 560);
            UiTheme.ConfigureForm(this);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 20, 22, 18), RowCount = 4, ColumnCount = 1, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            Controls.Add(layout);

            layout.Controls.Add(new Label { Text = "Review leftovers for " + app.Name, Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold), AutoEllipsis = true, Dock = DockStyle.Fill, ForeColor = UiTheme.Text }, 0, 0);

            var banner = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface, Padding = new Padding(12, 8, 12, 8), Margin = new Padding(0, 4, 0, 8) };
            banner.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, banner.Width - 1, banner.Height - 1), 8))
                using (var pen = new Pen(UiTheme.Blend(UiTheme.Border, UiTheme.Warning, 0.4), 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            banner.Controls.Add(new Label {
                Text = "Only exact app-name matches are listed and nothing is selected by default. App data can contain personal files. Registry keys are exported to Backups before removal; folders are moved to the Recycle Bin.",
                Dock = DockStyle.Fill,
                ForeColor = UiTheme.Muted,
                Font = new Font("Segoe UI", 8.75F)
            });
            layout.Controls.Add(banner, 0, 1);

            var listWrap = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = UiTheme.Surface };
            listWrap.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiTheme.RoundedRect(new Rectangle(0, 0, listWrap.Width - 1, listWrap.Height - 1), 8))
                using (var pen = new Pen(UiTheme.Border, 1f))
                    e.Graphics.DrawPath(pen, path);
            };
            items.Dock = DockStyle.Fill;
            items.CheckOnClick = true;
            items.IntegralHeight = false;
            items.BorderStyle = BorderStyle.None;
            items.BackColor = UiTheme.Surface;
            items.ForeColor = UiTheme.Text;
            items.Font = new Font("Segoe UI", 9.25F);
            foreach (var candidate in candidates) items.Items.Add(candidate, false);
            items.ItemCheck += delegate
            {
                BeginInvoke((MethodInvoker)delegate { UpdateSelectedLabel(); });
            };
            listWrap.Controls.Add(items);
            layout.Controls.Add(listWrap, 0, 2);

            var footer = new DoubleBufferedPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0), BackColor = UiTheme.Background };
            selectedCount.AutoSize = true;
            selectedCount.ForeColor = UiTheme.Muted;
            selectedCount.Location = new Point(0, 20);
            footer.Controls.Add(selectedCount);

            var clearBtn = new ModernButton { Text = "Clear selection", Kind = ModernButtonKind.Ghost, Size = new Size(124, 36) };
            clearBtn.Click += delegate
            {
                for (int i = 0; i < items.Items.Count; i++) items.SetItemChecked(i, false);
                UpdateSelectedLabel();
            };
            footer.Controls.Add(clearBtn);

            var cancel = new ModernButton { Text = "Cancel", Kind = ModernButtonKind.Secondary, Width = 96, Height = 36, DialogResult = DialogResult.Cancel };
            var clean = new ModernButton { Text = "Clean selected", Kind = ModernButtonKind.Danger, Width = 140, Height = 36 };
            clean.Click += delegate
            {
                if (items.CheckedItems.Count == 0)
                    DarkMessageDialog.Show(this, "Nothing selected", "Select at least one leftover candidate to clean, or click Cancel.", "info", "OK", null, false, null);
                else
                    DialogResult = DialogResult.OK;
            };
            footer.Controls.Add(cancel);
            footer.Controls.Add(clean);
            footer.Resize += delegate
            {
                clean.Location = new Point(footer.ClientSize.Width - clean.Width, 12);
                cancel.Location = new Point(clean.Left - cancel.Width - 10, 12);
                clearBtn.Location = new Point(cancel.Left - clearBtn.Width - 10, 12);
            };
            layout.Controls.Add(footer, 0, 3);
            AcceptButton = clean;
            CancelButton = cancel;
            UpdateSelectedLabel();
        }

        private void UpdateSelectedLabel()
        {
            selectedCount.Text = items.CheckedItems.Count.ToString("N0") + " of " + items.Items.Count.ToString("N0") + " selected";
        }
    }

    internal sealed class RatingDialog : Form
    {
        private readonly List<ModernButton> pills = new List<ModernButton>();
        public int Rating { get; private set; }

        public RatingDialog()
        {
            Rating = 10;
            Text = "Rate Winclean";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            UiTheme.ConfigureForm(this);
            ClientSize = new Size(470, 210);

            var layout = new DoubleBufferedTableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 18, 22, 16), ColumnCount = 1, RowCount = 4, BackColor = UiTheme.Background };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            Controls.Add(layout);

            layout.Controls.Add(new Label { Text = "How would you rate Winclean?", AutoSize = true, Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold), ForeColor = UiTheme.Text }, 0, 0);

            var row = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = UiTheme.Background, Margin = new Padding(0, 4, 0, 0) };
            for (int i = 1; i <= 10; i++)
            {
                int score = i;
                var pill = new ModernButton {
                    Text = score.ToString(),
                    Width = 36,
                    Height = 36,
                    CornerRadius = 8,
                    Margin = new Padding(0, 0, 5, 0),
                    Kind = score == Rating ? ModernButtonKind.Primary : ModernButtonKind.Secondary
                };
                pill.Click += delegate
                {
                    Rating = score;
                    for (int idx = 0; idx < pills.Count; idx++)
                        pills[idx].Kind = (idx + 1) == Rating ? ModernButtonKind.Primary : ModernButtonKind.Secondary;
                };
                pills.Add(pill);
                row.Controls.Add(pill);
            }
            layout.Controls.Add(row, 0, 1);

            layout.Controls.Add(new Label { Text = "Your rating is recorded locally in activity.log only; it is never sent.", AutoSize = true, ForeColor = UiTheme.Muted, Anchor = AnchorStyles.Left }, 0, 2);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0), BackColor = UiTheme.Background };
            var submit = new ModernButton { Text = "Save rating", Kind = ModernButtonKind.Primary, Width = 114, Height = 36, DialogResult = DialogResult.OK, Margin = new Padding(10, 0, 0, 0) };
            var skip = new ModernButton { Text = "Cancel", Kind = ModernButtonKind.Secondary, Width = 92, Height = 36, DialogResult = DialogResult.Cancel };
            buttons.Controls.Add(submit);
            buttons.Controls.Add(skip);
            layout.Controls.Add(buttons, 0, 3);
            AcceptButton = submit;
            CancelButton = skip;
        }
    }

    internal static class AppScanner
    {
        private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private static readonly string[] CorePackages = new string[] {
            "Microsoft.WindowsStore", "Microsoft.DesktopAppInstaller", "Microsoft.WindowsTerminal",
            "Microsoft.SecHealthUI", "Microsoft.Windows.StartMenuExperienceHost",
            "Microsoft.Windows.ShellExperienceHost", "Microsoft.AAD.BrokerPlugin", "Microsoft.LockApp",
            "Microsoft.AccountsControl", "Microsoft.BioEnrollment", "Microsoft.CredDialogHost",
            "Microsoft.ECApp", "Microsoft.Windows.CloudExperienceHost", "Microsoft.UI.Xaml",
            "Microsoft.VCLibs", "Microsoft.Win32WebViewHost", "Microsoft.Windows.Apprep.ChxApp"
        };

        public static List<AppEntry> Load()
        {
            var apps = new List<AppEntry>();
            foreach (RegistryHive hive in new RegistryHive[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
            {
                foreach (RegistryView view in new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 })
                {
                    try
                    {
                        using (var baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (var root = baseKey.OpenSubKey(UninstallKey))
                        {
                            if (root == null) continue;
                            foreach (string subName in root.GetSubKeyNames())
                            {
                                try
                                {
                                    using (var key = root.OpenSubKey(subName))
                                    {
                                        if (key == null) continue;
                                        string name = Value(key, "DisplayName");
                                        if (String.IsNullOrWhiteSpace(name) || Dword(key, "SystemComponent") == 1 ||
                                            Dword(key, "NoRemove") == 1 ||
                                            !String.IsNullOrWhiteSpace(Value(key, "ParentKeyName")) ||
                                            String.Equals(Value(key, "ReleaseType"), "Update", StringComparison.OrdinalIgnoreCase)) continue;
                                        string uninstall = Value(key, "UninstallString");
                                        bool msi = Dword(key, "WindowsInstaller") == 1;
                                        if (String.IsNullOrWhiteSpace(uninstall) && msi && IsGuid(subName))
                                            uninstall = "msiexec.exe /x " + subName;
                                        string registryPath = UninstallKey + "\\" + subName;
                                        var entry = new AppEntry {
                                            Name = name.Trim(), Publisher = Value(key, "Publisher"), Version = Value(key, "DisplayVersion"),
                                            Source = hive == RegistryHive.CurrentUser ? "Desktop app (user)" : "Desktop app (device)",
                                            UninstallCommand = Environment.ExpandEnvironmentVariables(uninstall ?? ""), RegistryPath = registryPath,
                                            Hive = hive, View = view, InstallLocation = Environment.ExpandEnvironmentVariables(Value(key, "InstallLocation") ?? ""),
                                            IsProtected = IsProtectedDesktopComponent(name, Value(key, "Publisher"), Value(key, "ReleaseType"))
                                        };
                                        apps.Add(entry);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
            apps.AddRange(LoadStoreApps());
            return apps
                .GroupBy(a => a.Identity, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        private static bool IsProtectedDesktopComponent(string name, string publisher, string releaseType)
        {
            if (!String.IsNullOrWhiteSpace(releaseType)) return true;
            if (String.IsNullOrWhiteSpace(name)) return false;
            string normalized = name.Trim();
            string[] protectedPrefixes = {
                "Update for ", "Security Update for ", "Hotfix for ", "Service Pack for ",
                "Microsoft Visual C++", "Microsoft .NET", ".NET Runtime", ".NET Desktop Runtime",
                "Microsoft Windows Desktop Runtime", "Microsoft Edge WebView2 Runtime", "Windows Driver Package"
            };
            if (protectedPrefixes.Any(prefix => normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) return true;
            if (!String.IsNullOrWhiteSpace(publisher) && publisher.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0
                && (normalized.IndexOf("Security Update", StringComparison.OrdinalIgnoreCase) >= 0
                    || normalized.IndexOf("Service Pack", StringComparison.OrdinalIgnoreCase) >= 0
                    || normalized.IndexOf("Hotfix", StringComparison.OrdinalIgnoreCase) >= 0)) return true;
            return false;
        }

        private static List<AppEntry> LoadStoreApps()
        {
            var apps = new List<AppEntry>();
            string script = "$ErrorActionPreference='Stop'; Get-AppxPackage | ForEach-Object { $v=$_.Version.ToString(); $n=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_.Name)); $f=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_.PackageFullName)); $p=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_.Publisher)); $l=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_.InstallLocation)); $family=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($_.PackageFamilyName)); $fw=[int]$_.IsFramework; $nr=[int]$_.NonRemovable; Write-Output ($n+'|'+$f+'|'+$p+'|'+$v+'|'+$l+'|'+$family+'|'+$fw+'|'+$nr) }";
            try
            {
                string output = RunPowerShell(script, true);
                foreach (string line in output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] p = line.Trim().Split('|');
                    if (p.Length != 8) continue;
                    string name = Decode(p[0]);
                    if (String.IsNullOrWhiteSpace(name) || p[6] == "1") continue;
                    var entry = new AppEntry {
                        Name = name, PackageFullName = Decode(p[1]), Publisher = Decode(p[2]), Version = p[3],
                        InstallLocation = Decode(p[4]), PackageFamilyName = Decode(p[5]), Source = "Store app",
                        IsProtected = p[7] == "1" || CorePackages.Contains(name, StringComparer.OrdinalIgnoreCase)
                    };
                    apps.Add(entry);
                }
            }
            catch { }
            return apps;
        }

        public static int Uninstall(AppEntry app)
        {
            if (app == null) throw new ArgumentNullException("app");
            if (app.IsProtected) throw new InvalidOperationException("This Windows component is protected from removal by Winclean.");
            if (app.Source == "Store app")
            {
                string package = (app.PackageFullName ?? "").Replace("'", "''");
                string script = "$ErrorActionPreference='Stop'; Remove-AppxPackage -Package '" + package + "' -ErrorAction Stop";
                RunPowerShell("try { " + script + "; exit 0 } catch { [Console]::Error.WriteLine($_); exit 1 }", false);
                return 0;
            }

            List<string> values = PrepareUninstallCommand(app.UninstallCommand);
            string workingDirectory = Path.GetDirectoryName(values[0]);
            var info = new ProcessStartInfo { FileName = values[0], Arguments = String.Join(" ", values.Skip(1).Select(QuoteArgument).ToArray()), UseShellExecute = true, WorkingDirectory = String.IsNullOrWhiteSpace(workingDirectory) ? Environment.CurrentDirectory : workingDirectory };
            using (var process = Process.Start(info))
            {
                if (process == null) throw new InvalidOperationException("Windows did not start the registered uninstaller.");
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        public static string GetUninstallPreview(AppEntry app)
        {
            if (app == null) return "Not supported by Winclean: no app was selected.";
            if (app.IsProtected) return "Not supported by Winclean: this Windows component is protected from removal.";
            try
            {
                var values = PrepareUninstallCommand(app.UninstallCommand);
                return String.Join(" ", values.Select(QuoteArgument).ToArray());
            }
            catch (Exception ex) { return "Not supported by Winclean: " + ex.Message; }
        }

        private static List<string> PrepareUninstallCommand(string original)
        {
            List<string> values = RemoveSilentSwitches(ParseUninstallCommand(original));
            ValidateUninstaller(values);
            if (String.Equals(Path.GetFileName(values[0]), "msiexec.exe", StringComparison.OrdinalIgnoreCase))
            {
                Guid productCode = Guid.Empty;
                bool found = values.Skip(1).Any(value => Guid.TryParse(value, out productCode));
                if (!found) throw new InvalidOperationException("The registered Windows Installer command does not contain a valid product code.");
                return new List<string> {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "msiexec.exe"),
                    "/x", productCode.ToString("B")
                };
            }
            return values;
        }

        private static List<string> ParseUninstallCommand(string original)
        {
            string command = Environment.ExpandEnvironmentVariables(original ?? "");
            int brace = command.IndexOf('{');
            if (command.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0 && brace >= 0)
            {
                int end = command.IndexOf('}', brace);
                if (end > brace) command = "msiexec.exe /x " + command.Substring(brace, end - brace + 1);
            }
            if (String.IsNullOrWhiteSpace(command)) throw new InvalidOperationException("No uninstall command was registered.");
            int argc;
            IntPtr argv = CommandLineToArgvW(command, out argc);
            if (argv == IntPtr.Zero || argc < 1) throw new InvalidOperationException("The registered uninstall command could not be parsed.");
            try
            {
                var values = new List<string>();
                for (int i = 0; i < argc; i++) values.Add(Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * IntPtr.Size)));
                return values;
            }
            finally { LocalFree(argv); }
        }

        private static List<string> RemoveSilentSwitches(List<string> values)
        {
            var silent = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "/s", "-s", "/silent", "-silent", "/verysilent", "-verysilent", "/suppressmsgboxes", "-suppressmsgboxes", "/qn", "/quiet", "-quiet", "--quiet", "/passive", "-passive", "/norestart", "-norestart" };
            var result = new List<string>();
            for (int i = 0; i < values.Count; i++)
            {
                if (i == 0 || !silent.Contains(values[i])) { result.Add(values[i]); continue; }
                if (i + 1 < values.Count && String.Equals(values[i], "/quiet", StringComparison.OrdinalIgnoreCase) && String.Equals(values[i + 1], "/uninstall", StringComparison.OrdinalIgnoreCase))
                { result.Add(values[++i]); }
                else if (i + 1 < values.Count && String.Equals(values[i], "/s", StringComparison.OrdinalIgnoreCase) && values[i + 1].StartsWith("-", StringComparison.Ordinal)) { result.Add(values[++i]); }
            }
            return result;
        }

        private static void ValidateUninstaller(List<string> values)
        {
            if (values == null || values.Count == 0) throw new InvalidOperationException("No uninstaller command was registered.");
            string executable = Path.GetFileName(values[0]).ToLowerInvariant();
            string[] blocked = { "cmd.exe", "command.com", "powershell.exe", "pwsh.exe", "wscript.exe", "cscript.exe", "mshta.exe", "rundll32.exe", "regsvr32.exe" };
            if (blocked.Contains(executable)) throw new InvalidOperationException("This app registered a script or command interpreter as its uninstaller. For safety, use Windows Settings > Apps to uninstall it.");
            if (!executable.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Winclean only starts registered .exe uninstallers. Use Windows Settings > Apps for this app.");
            if (executable != "msiexec.exe" && !Path.IsPathRooted(values[0])) throw new InvalidOperationException("Winclean only starts an uninstaller executable with an explicit path. Use Windows Settings > Apps for this app.");
            if (executable != "msiexec.exe" && !File.Exists(values[0])) throw new InvalidOperationException("The registered uninstaller file could not be found: " + values[0]);
        }

        public static List<CleanupCandidate> FindLeftovers(AppEntry app)
        {
            if (app == null) throw new ArgumentNullException("app");
            var candidates = new List<CleanupCandidate>();
            var roots = new List<string> { Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) };
            if (!String.IsNullOrWhiteSpace(app.PackageFamilyName))
                AddDirectory(candidates, "Store app data", Path.Combine(roots[0], "Packages", app.PackageFamilyName), roots[0]);

            string appFolder = SafeFolderName(app.Name);
            if (!String.IsNullOrEmpty(appFolder))
                foreach (string root in roots)
                    AddDirectory(candidates, "App data / settings", Path.Combine(root, appFolder), root);

            string installRoot = String.IsNullOrWhiteSpace(app.InstallLocation) ? null : GetInstallRoot(Environment.ExpandEnvironmentVariables(app.InstallLocation));
            if (!String.IsNullOrWhiteSpace(app.InstallLocation) && installRoot != null && IsSafeInstallLocation(app.InstallLocation, app.Name))
                AddDirectory(candidates, "Application install folder", app.InstallLocation, installRoot);

            if (!String.IsNullOrWhiteSpace(app.RegistryPath) && RegistryPathExists(app.Hive, app.View, app.RegistryPath))
                candidates.Add(new CleanupCandidate { Label = "Uninstall registration", Path = HiveName(app.Hive) + "\\" + DisplayRegistryPath(app.RegistryPath), IsRegistry = true, Hive = app.Hive, View = app.View, RegistryPath = app.RegistryPath });

            string leaf = SanitizeRegistryName(app.Name);
            if (leaf.Length >= 3)
            {
                foreach (RegistryHive hive in new RegistryHive[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
                    foreach (RegistryView view in new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 })
                    {
                        string path = @"SOFTWARE\" + leaf;
                        if (RegistryPathExists(hive, view, path) && !candidates.Any(c => c.IsRegistry && c.Hive == hive && c.View == view && String.Equals(c.RegistryPath, path, StringComparison.OrdinalIgnoreCase)))
                            candidates.Add(new CleanupCandidate { Label = "App settings registry key", Path = HiveName(hive) + "\\" + DisplayRegistryPath(path), IsRegistry = true, Hive = hive, View = view, RegistryPath = path });
                    }
            }
            return candidates.GroupBy(c => (c.IsRegistry ? "R|" + c.Hive + "|" + c.View + "|" + c.RegistryPath : "D|" + c.Path), StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
        }

        private static void AddDirectory(List<CleanupCandidate> list, string label, string path, string root)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(path) || !Directory.Exists(path) || !IsWithin(path, root) || IsRoot(path, root) || HasReparsePoint(path)) return;
                list.Add(new CleanupCandidate { Label = label, Path = Path.GetFullPath(path), IsRegistry = false });
            }
            catch { }
        }

        public static List<string> Clean(List<CleanupCandidate> candidates)
        {
            var results = new List<string>();
            string backupRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Winclean", "Backups", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            foreach (var candidate in candidates)
            {
                try
                {
                    if (candidate.IsRegistry)
                    {
                        Directory.CreateDirectory(backupRoot);
                        string backup = Path.Combine(backupRoot, SafeFileName(candidate.Label + "-" + candidate.Hive + "-" + candidate.RegistryPath + "-" + candidate.View) + "-" + Guid.NewGuid().ToString("N") + ".reg");
                        if (!ExportRegistry(candidate, backup))
                        {
                            results.Add("Skipped registry key (backup failed): " + candidate.Path);
                            continue;
                        }
                        string regPath = HiveName(candidate.Hive) + "\\" + DisplayRegistryPath(candidate.RegistryPath);
                        string deleteArgs = "delete " + QuoteArgument(regPath) + " /f /reg:" + (candidate.View == RegistryView.Registry32 ? "32" : "64");
                        var deleteInfo = new ProcessStartInfo { FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "reg.exe"), Arguments = deleteArgs, UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden };
                        if (candidate.Hive == RegistryHive.LocalMachine) deleteInfo.Verb = "runas";
                        using (var process = Process.Start(deleteInfo))
                        {
                            if (process == null) { results.Add("Could not start registry cleanup: " + candidate.Path); continue; }
                            process.WaitForExit();
                            if (process.ExitCode != 0) { results.Add("Registry key was not removed (exit " + process.ExitCode + "): " + candidate.Path); continue; }
                        }
                        results.Add("Removed registry key (backup saved): " + candidate.Path);
                    }
                    else
                    {
                        if (!Directory.Exists(candidate.Path)) { results.Add("Already gone: " + candidate.Path); continue; }
                        if (HasReparsePoint(candidate.Path)) { results.Add("Skipped folder containing a junction/symlink: " + candidate.Path); continue; }
                        FileSystem.DeleteDirectory(candidate.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
                        results.Add("Sent folder to Recycle Bin: " + candidate.Path);
                    }
                }
                catch (Exception ex) { results.Add("Could not clean " + candidate.Path + " - " + ex.Message); }
            }
            if (results.Count == 0) results.Add("Nothing selected; no changes made.");
            return results;
        }

        private static bool ExportRegistry(CleanupCandidate candidate, string output)
        {
            string regPath = HiveName(candidate.Hive) + "\\" + DisplayRegistryPath(candidate.RegistryPath);
            var info = new ProcessStartInfo { FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "reg.exe"), Arguments = "export " + QuoteArgument(regPath) + " " + QuoteArgument(output) + " /y /reg:" + (candidate.View == RegistryView.Registry32 ? "32" : "64"), UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden };
            if (candidate.Hive == RegistryHive.LocalMachine) info.Verb = "runas";
            using (var process = Process.Start(info)) { if (process == null) return false; process.WaitForExit(); return process.ExitCode == 0 && File.Exists(output); }
        }

        private static bool RegistryPathExists(RegistryHive hive, RegistryView view, string path)
        {
            try { using (var root = RegistryKey.OpenBaseKey(hive, view)) using (var key = root.OpenSubKey(path)) return key != null; }
            catch { return false; }
        }

        private static bool IsSafeInstallLocation(string location, string appName)
        {
            try
            {
                string full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(location)).TrimEnd(Path.DirectorySeparatorChar);
                string leaf = Path.GetFileName(full);
                if (Normalize(leaf) != Normalize(appName)) return false;
                return GetInstallRoot(full) != null;
            }
            catch { return false; }
        }

        private static string GetInstallRoot(string path)
        {
            string full = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path)).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string[] allowed = new string[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) };
            return allowed.FirstOrDefault(r => !String.IsNullOrWhiteSpace(r) && IsWithin(full, r));
        }

        private static bool IsWithin(string path, string root)
        {
            if (String.IsNullOrWhiteSpace(path) || String.IsNullOrWhiteSpace(root)) return false;
            string p = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return p.StartsWith(r, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRoot(string path, string root)
        {
            return String.Equals(Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasReparsePoint(string path)
        {
            try
            {
                var pending = new Stack<string>();
                pending.Push(path);
                while (pending.Count > 0)
                {
                    var dir = new DirectoryInfo(pending.Pop());
                    if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) return true;
                    foreach (var child in dir.GetFileSystemInfos())
                    {
                        if ((child.Attributes & FileAttributes.ReparsePoint) != 0) return true;
                        if ((child.Attributes & FileAttributes.Directory) != 0) pending.Push(child.FullName);
                    }
                }
            }
            catch { return true; }
            return false;
        }

        private static string SafeFolderName(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string name = value.Trim();
            if (name == "." || name == ".." || name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
            return name;
        }

        private static string SanitizeRegistryName(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return "";
            string name = value.Trim().TrimEnd('.');
            if (name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0 || name == "." || name == "..") return "";
            return name;
        }

        private static string Normalize(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return "";
            var chars = value.Where(Char.IsLetterOrDigit).Select(Char.ToLowerInvariant).ToArray();
            return new String(chars);
        }

        private static string SafeFileName(string value)
        {
            var invalid = Path.GetInvalidFileNameChars();
            string clean = new String(value.Select(c => invalid.Contains(c) || c == '\\' || c == '/' || c == ':' ? '_' : c).ToArray());
            return clean.Length > 100 ? clean.Substring(0, 100) : clean;
        }

        private static bool IsGuid(string value)
        {
            Guid ignored;
            return Guid.TryParse(value, out ignored);
        }

        private static string Value(RegistryKey key, string name)
        {
            try { object o = key.GetValue(name); return o == null ? null : Convert.ToString(o); }
            catch { return null; }
        }

        private static int Dword(RegistryKey key, string name)
        {
            try { return Convert.ToInt32(key.GetValue(name, 0)); }
            catch { return 0; }
        }

        private static string Decode(string text)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(text)); }
            catch { return ""; }
        }

        private static string HiveName(RegistryHive hive)
        {
            return hive == RegistryHive.CurrentUser ? "HKEY_CURRENT_USER" : "HKEY_LOCAL_MACHINE";
        }

        private static string DisplayRegistryPath(string path)
        {
            if (path.StartsWith("SOFTWARE\\", StringComparison.OrdinalIgnoreCase)) return path;
            return path;
        }

        public static void RunPowerShellElevated(string script)
        {
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
            var info = new ProcessStartInfo { FileName = ps, Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded, UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Normal };
            using (var process = Process.Start(info))
            {
                if (process == null) throw new InvalidOperationException("Windows PowerShell could not be started.");
                process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException("The elevated operation returned exit code " + process.ExitCode + ".");
            }
        }

        public static string RunPowerShell(string script, bool capture)
        {
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
            var info = new ProcessStartInfo { FileName = ps, Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = capture, RedirectStandardError = capture };
            using (var process = Process.Start(info))
            {
                if (process == null) throw new InvalidOperationException("Windows PowerShell could not be started.");
                if (!capture)
                {
                    process.WaitForExit();
                    if (process.ExitCode != 0) throw new InvalidOperationException("PowerShell returned exit code " + process.ExitCode + ".");
                    return "";
                }
                Task<string> stderrTask = Task.Run(delegate { return process.StandardError.ReadToEnd(); });
                string stdout = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                string stderr = stderrTask.Result;
                if (process.ExitCode != 0) throw new InvalidOperationException(String.IsNullOrWhiteSpace(stderr) ? "PowerShell returned exit code " + process.ExitCode + "." : stderr);
                return stdout;
            }
        }

        private static string QuoteArgument(string value)
        {
            if (value == null) return "\"\"";
            if (value.Length > 0 && value.All(c => !Char.IsWhiteSpace(c) && c != '"')) return value;
            var b = new StringBuilder("\"");
            int slashes = 0;
            foreach (char c in value)
            {
                if (c == 92) { slashes++; continue; }
                if (c == '"') { b.Append((char)92, slashes * 2 + 1); b.Append('"'); slashes = 0; continue; }
                b.Append((char)92, slashes); slashes = 0; b.Append(c);
            }
            b.Append((char)92, slashes * 2);
            b.Append('"');
            return b.ToString();
        }

        [DllImport("shell32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CommandLineToArgvW([MarshalAs(UnmanagedType.LPWStr)] string commandLine, out int argc);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);
    }

    internal static class FolderLockManager
    {
        private sealed class LockRecord
        {
            public string Path;
            public byte[] Salt;
            public byte[] PasswordHash;
            public string BackupFile;
        }

        private static readonly string DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Winclean", "Locks");
        private static readonly string RecordFile = Path.Combine(DataDirectory, "folders.dat");

        public static string[] GetLockedFolders()
        {
            return LoadRecords().Select(record => record.Path).OrderBy(path => path, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        public static void Lock(string path, string password)
        {
            string full = ValidateFolder(path);
            if (String.IsNullOrWhiteSpace(password) || password.Length < 8) throw new InvalidOperationException("Use a password of at least 8 characters.");
            List<LockRecord> records = LoadRecords();
            if (records.Any(record => String.Equals(record.Path, full, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Winclean already manages a lock for this folder.");

            DirectorySecurity security = new DirectoryInfo(full).GetAccessControl(AccessControlSections.Access);
            byte[] originalDescriptor = security.GetSecurityDescriptorBinaryForm();
            byte[] salt = new byte[16];
            using (var random = new RNGCryptoServiceProvider()) random.GetBytes(salt);
            byte[] hash;
            using (var derive = new Rfc2898DeriveBytes(password, salt, 120000)) hash = derive.GetBytes(32);
            string backupName = Guid.NewGuid().ToString("N") + ".acl";
            Directory.CreateDirectory(DataDirectory);
            string backupPath = Path.Combine(DataDirectory, backupName);
            File.WriteAllBytes(backupPath, originalDescriptor);

            try
            {
                security.AddAccessRule(new FileSystemAccessRule(
                    new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None, AccessControlType.Deny));
                new DirectoryInfo(full).SetAccessControl(security);
                records.Add(new LockRecord { Path = full, Salt = salt, PasswordHash = hash, BackupFile = backupName });
                SaveRecords(records);
            }
            catch
            {
                RestoreAccess(full, originalDescriptor);
                try { File.Delete(backupPath); } catch { }
                throw;
            }
        }

        public static void Unlock(string path, string password)
        {
            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
            List<LockRecord> records = LoadRecords();
            LockRecord record = records.FirstOrDefault(item => String.Equals(item.Path, full, StringComparison.OrdinalIgnoreCase));
            if (record == null) throw new InvalidOperationException("This folder is not listed as locked by Winclean for this account.");
            byte[] actual;
            using (var derive = new Rfc2898DeriveBytes(password ?? "", record.Salt, 120000)) actual = derive.GetBytes(record.PasswordHash.Length);
            if (!ConstantTimeEquals(actual, record.PasswordHash)) throw new InvalidOperationException("The password is incorrect.");
            Guid backupId;
            if (record.BackupFile == null || !record.BackupFile.EndsWith(".acl", StringComparison.OrdinalIgnoreCase)
                || !Guid.TryParseExact(record.BackupFile.Substring(0, record.BackupFile.Length - 4), "N", out backupId))
                throw new InvalidOperationException("The saved permissions backup entry is invalid; Winclean will not alter this folder's access rules.");
            string backupPath = Path.Combine(DataDirectory, record.BackupFile);
            if (!File.Exists(backupPath)) throw new InvalidOperationException("The saved original permissions backup is missing; Winclean will not alter this folder's access rules.");
            RestoreAccess(full, File.ReadAllBytes(backupPath));
            records.Remove(record);
            SaveRecords(records);
            try { File.Delete(backupPath); } catch { }
        }

        private static string ValidateFolder(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) throw new InvalidOperationException("Choose an existing folder.");
            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
            if (String.IsNullOrEmpty(full) || String.Equals(full, Path.GetPathRoot(full).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Drive roots cannot be locked.");
            var info = new DirectoryInfo(full);
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("Junctions and symbolic links cannot be locked.");
            for (DirectoryInfo parent = info; parent != null; parent = parent.Parent)
                if ((parent.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("A parent folder is a junction or symbolic link; choose a direct path instead.");

            string profileRoot = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (String.Equals(full, Path.GetFullPath(profileRoot).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The Windows profile root is protected; choose a folder inside it instead.");
            string[] protectedRoots = new string[] {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                DataDirectory
            };
            foreach (string root in protectedRoots)
                if (!String.IsNullOrWhiteSpace(root) && IsSameOrWithin(full, root))
                    throw new InvalidOperationException("Windows, application data, program files and Winclean data folders are protected.");
            return full;
        }

        private static bool IsSameOrWithin(string path, string root)
        {
            string normalizedPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
            string normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
            return String.Equals(normalizedPath, normalizedRoot, StringComparison.OrdinalIgnoreCase)
                || normalizedPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static void RestoreAccess(string path, byte[] descriptor)
        {
            var security = new DirectorySecurity();
            security.SetSecurityDescriptorBinaryForm(descriptor, AccessControlSections.Access);
            new DirectoryInfo(path).SetAccessControl(security);
        }

        private static List<LockRecord> LoadRecords()
        {
            var records = new List<LockRecord>();
            if (!File.Exists(RecordFile)) return records;
            foreach (string line in File.ReadAllLines(RecordFile, Encoding.UTF8))
            {
                string[] fields = line.Split('|');
                if (fields.Length != 4) continue;
                try
                {
                    Guid backupId;
                    string backupFile = fields[3];
                    if (!backupFile.EndsWith(".acl", StringComparison.OrdinalIgnoreCase)
                        || !Guid.TryParseExact(backupFile.Substring(0, backupFile.Length - 4), "N", out backupId)) continue;
                    records.Add(new LockRecord {
                        Path = Encoding.UTF8.GetString(Convert.FromBase64String(fields[0])),
                        Salt = Convert.FromBase64String(fields[1]),
                        PasswordHash = Convert.FromBase64String(fields[2]),
                        BackupFile = backupFile
                    });
                }
                catch { }
            }
            return records;
        }

        private static void SaveRecords(List<LockRecord> records)
        {
            Directory.CreateDirectory(DataDirectory);
            string temp = RecordFile + ".tmp";
            File.WriteAllLines(temp, records.Select(record =>
                Convert.ToBase64String(Encoding.UTF8.GetBytes(record.Path)) + "|" +
                Convert.ToBase64String(record.Salt) + "|" +
                Convert.ToBase64String(record.PasswordHash) + "|" + record.BackupFile).ToArray(), Encoding.UTF8);
            if (File.Exists(RecordFile)) File.Replace(temp, RecordFile, null);
            else File.Move(temp, RecordFile);
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e) { LogCrash(e.Exception); DarkMessageDialog.Show(null, "Winclean error", "Winclean hit an unexpected error. Details were saved under %LOCALAPPDATA%\\Winclean\\Logs.\r\n\r\n" + e.Exception.Message, "error", "OK", null, false, null); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) { LogCrash(e.ExceptionObject as Exception); };
            try { Application.Run(new MainForm()); }
            catch (Exception ex) { LogCrash(ex); DarkMessageDialog.Show(null, "Winclean startup error", "Winclean could not start. Details were saved under %LOCALAPPDATA%\\Winclean\\Logs.\r\n\r\n" + ex.ToString(), "error", "Close", null, false, null); }
        }

        private static void LogCrash(Exception exception)
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Winclean", "Logs");
                Directory.CreateDirectory(folder);
                File.AppendAllText(Path.Combine(folder, "app-error.log"), DateTime.Now.ToString("u") + Environment.NewLine + (exception == null ? "Unknown exception" : exception.ToString()) + Environment.NewLine + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
