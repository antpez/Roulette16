// Program.cs - WinForms roulette (16 slices) compatible with .NET Framework / C# 7.3
// Features: bigger wheel, uniform label sizing, correct winner alignment, auto-sized center button, flashing result.

//Anthony 10/08/2025

using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Roulette16
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private const int SLICE_COUNT = 16;
        private const int TICK_MS = 16;          // ~60 FPS
        private const double DAMPING = 0.985;    // multiplicative damping per tick
        private const double STOP_OMEGA = 0.02;  // snap threshold (rad/s)
        private const double TAU = Math.PI * 2;

        private readonly Button spinButton = new Button();
        private readonly Timer timer = new Timer();
        private readonly Timer flashTimer = new Timer();
        private readonly Random rng = new Random();

        private double angle = 0.0;   // current wheel angle (radians), increases clockwise
        private double omega = 0.0;   // angular velocity (radians/sec)
        private bool spinning = false;

        // Flash state
        private int flashCount = 0;          // number of toggles
        private string lastResultText = "";  // caches "Result: X" for flashing

        // Labels: 2-line on wheel, 1-line on button
        private static readonly string[] LABELS_WHEEL = { "Clean\nRoom", "Do\nHomework", "Play\nPS5", "Eat\nCheese" };
        private static readonly string[] LABELS_BUTTON = { "Clean Room", "Do Homework", "Play PS5", "Eat Cheese" };

        public MainForm()
        {
            Text = "Roulette 16";
            ClientSize = new Size(900, 700);
            BackColor = Color.FromArgb(30, 30, 30);

            this.Icon = new Icon("roulette.ico");

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint, true);

            // Center button
            spinButton.Text = "SPIN";
            spinButton.AutoSize = false;
            spinButton.TextAlign = ContentAlignment.MiddleCenter;
            spinButton.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            spinButton.FlatStyle = FlatStyle.System; // ok; we flash by toggling Text, not colors
            spinButton.Click += delegate { StartSpin(); };
            Controls.Add(spinButton);

            // Spin timer
            timer.Interval = TICK_MS;
            timer.Tick += delegate { OnTick(); };

            // Flash timer (toggles text on/off for 3 flashes)
            flashTimer.Interval = 250; // 0.25s per toggle
            flashTimer.Tick += delegate
            {
                // Toggle between the cached result text and empty string
                if (spinButton.Text.Length == 0)
                    spinButton.Text = lastResultText;
                else
                    spinButton.Text = "";

                flashCount++;
                if (flashCount >= 6) // 6 toggles = 3 flashes
                {
                    flashTimer.Stop();
                    spinButton.Text = lastResultText; // restore
                    ResizeButtonToText(spinButton.Text); // ensure fit after flashing
                }
            };

            // Layout hooks
            Resize += delegate { LayoutControls(); };
            Shown += delegate { LayoutControls(); };
            ResizeButtonToText(spinButton.Text); // initial fit for "SPIN"
        }

        private void LayoutControls()
        {
            // keep the button centered and sized for current text on resize
            ResizeButtonToText(spinButton.Text);
            Invalidate();
        }

        private void ResizeButtonToText(string text)
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;

            int wheelSize = (int)(Math.Min(w, h) * 0.90);

            Size textSize = TextRenderer.MeasureText(
                text,
                spinButton.Font,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding
            );

            int padX = Math.Max(24, wheelSize / 30);
            int padY = Math.Max(12, wheelSize / 45);

            int btnW = textSize.Width + padX * 2;
            int btnH = textSize.Height + padY * 2;

            btnW = Math.Max(btnW, Math.Max(140, wheelSize / 4));
            btnH = Math.Max(btnH, Math.Max(50, wheelSize / 10));

            spinButton.SetBounds(w / 2 - btnW / 2, h / 2 - btnH / 2, btnW, btnH);
        }

        private static double Wrap(double a)
        {
            a %= TAU;
            if (a < 0) a += TAU;
            return a;
        }

        private static double NormalizeDeg(double d)
        {
            d = d % 360.0;
            if (d < -180.0) d += 360.0;
            if (d > 180.0) d -= 360.0;
            return d;
        }

        private void StartSpin()
        {
            if (spinning) return;
            omega = Lerp(8.0, 14.0, rng.NextDouble()); // rad/s
            spinning = true;
            spinButton.Text = "SPIN";
            flashTimer.Stop(); // stop any previous flashing
            timer.Start();
        }

        private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

        private void OnTick()
        {
            double dt = TICK_MS / 1000.0;
            angle = Wrap(angle + omega * dt);
            omega *= DAMPING;

            if (omega < STOP_OMEGA)
            {
                // Determine winner to line up with how we draw the slices
                double sliceDeg = 360.0 / SLICE_COUNT;
                double rotDeg = angle * 180.0 / Math.PI;

                int winnerIdx = (int)Math.Round((-rotDeg) / sliceDeg);
                winnerIdx %= SLICE_COUNT;
                if (winnerIdx < 0) winnerIdx += SLICE_COUNT;

                // Snap the wheel so the winner center is exactly at -90°
                double targetRotDeg = -winnerIdx * sliceDeg;
                double deltaDeg = NormalizeDeg(targetRotDeg - rotDeg);
                angle = Wrap(angle + (deltaDeg * Math.PI / 180.0));

                spinning = false;
                timer.Stop();

                // Show winning text
                string winnerText = LABELS_BUTTON[winnerIdx % LABELS_BUTTON.Length];
                lastResultText = "Result: " + winnerText;
                spinButton.Text = lastResultText;
                ResizeButtonToText(spinButton.Text);

                // Start flashing the text (3 flashes)
                flashCount = 0;
                flashTimer.Start();
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int size = (int)(Math.Min(w, h) * 0.90);
            int cx = w / 2;
            int cy = h / 2;
            int radius = size / 2;
            Rectangle wheelRect = new Rectangle(cx - radius, cy - radius, size, size);

            using (SolidBrush bg = new SolidBrush(Color.FromArgb(30, 30, 30)))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            using (Pen ringPen = new Pen(Color.FromArgb(220, 220, 220), 4f))
            {
                g.DrawEllipse(ringPen, wheelRect);
            }

            Color[] palette = new Color[]
            {
                Color.FromArgb(239, 83, 80),   // red -> Clean Room
                Color.FromArgb(129, 199, 132), // green -> Do Homework
                Color.FromArgb(79, 195, 247),  // blue -> Play PS5
                Color.FromArgb(255, 241, 118)  // yellow -> Eat Cheese
            };

            double sliceDeg = 360.0 / SLICE_COUNT;
            double startDegBase = -90.0 - (sliceDeg / 2.0); // slice 0 centered at top
            double rotDeg = angle * 180.0 / Math.PI;

            for (int i = 0; i < SLICE_COUNT; i++)
            {
                float start = (float)(startDegBase + rotDeg + i * sliceDeg);
                float sweep = (float)sliceDeg;

                using (SolidBrush br = new SolidBrush(palette[i % palette.Length]))
                using (Pen border = new Pen(Color.FromArgb(40, 40, 40), 1f))
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddPie(wheelRect, start, sweep);
                    g.FillPath(br, gp);
                    g.DrawPath(border, gp);
                }
            }

            // Uniform label sizing: pick one font size that fits ALL labels
            double sliceRad = (Math.PI * 2) / SLICE_COUNT;
            float labelRadius = (float)(radius * 0.58);
            float arcLen = (float)(labelRadius * sliceRad * 0.90);
            float maxWidth = arcLen;
            float maxHeight = (float)(radius * 0.32);

            float fs = size / 16f; // starting guess; tweak if desired
            Font font = new Font("Segoe UI", fs, FontStyle.Bold);
            StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            SizeF test;
            bool fitsAll;
            do
            {
                fitsAll = true;
                for (int i = 0; i < LABELS_WHEEL.Length; i++)
                {
                    test = g.MeasureString(LABELS_WHEEL[i], font);
                    if (test.Width > maxWidth || test.Height > maxHeight)
                    {
                        fitsAll = false;
                        break;
                    }
                }
                if (!fitsAll && fs > 6f)
                {
                    font.Dispose();
                    fs -= 1f;
                    font = new Font("Segoe UI", fs, FontStyle.Bold);
                }
            }
            while (!fitsAll && fs > 6f);

            using (SolidBrush textBr = new SolidBrush(Color.FromArgb(20, 20, 20)))
            {
                for (int i = 0; i < SLICE_COUNT; i++)
                {
                    double centerDeg = startDegBase + rotDeg + i * (360.0 / SLICE_COUNT) + (360.0 / SLICE_COUNT) / 2.0;
                    double centerRad = centerDeg * Math.PI / 180.0;

                    float tx = (float)(cx + labelRadius * Math.Cos(centerRad));
                    float ty = (float)(cy + labelRadius * Math.Sin(centerRad));

                    string label = LABELS_WHEEL[i % LABELS_WHEEL.Length];
                    SizeF sz = g.MeasureString(label, font);
                    RectangleF rect = new RectangleF(tx - sz.Width / 2f, ty - sz.Height / 2f, sz.Width, sz.Height);

                    g.DrawString(label, font, textBr, rect, sf);
                }
            }

            font.Dispose();
            sf.Dispose();

            int hubR = Math.Max(24, size / 12); // smaller hub to match smaller button
            using (SolidBrush hubBr = new SolidBrush(Color.FromArgb(245, 245, 245)))
            using (Pen hubRing = new Pen(Color.FromArgb(220, 220, 220), 4f))
            {
                g.FillEllipse(hubBr, cx - hubR, cy - hubR, hubR * 2, hubR * 2);
                g.DrawEllipse(hubRing, cx - hubR, cy - hubR, hubR * 2, hubR * 2);
            }

            Point p1 = new Point(cx, cy - radius - 10);
            Point p2 = new Point(cx - 12, cy - radius + 16);
            Point p3 = new Point(cx + 12, cy - radius + 16);
            using (SolidBrush ptrBr = new SolidBrush(Color.FromArgb(255, 90, 90)))
            using (Pen ring = new Pen(Color.FromArgb(220, 220, 220), 4f))
            {
                g.FillPolygon(ptrBr, new[] { p1, p2, p3 });
                g.DrawPolygon(ring, new[] { p1, p2, p3 });
            }
        }
    }
}
