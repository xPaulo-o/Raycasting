using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

namespace DoomCS
{
    static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new DoomCS.Form1()); // Verifique se o nome da classe é Form1
    }
}
    public partial class Form1 : Form
    {
        const int SW = 640, SH = 480;
        static int[,] MAP = {
            {1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1},
            {1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1},
            {1,0,2,2,0,0,0,0,0,0,3,3,0,0,0,1},
            {1,0,2,0,0,0,0,0,0,0,0,3,0,0,0,1},
            {1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1},
            {1,0,0,0,1,1,0,0,0,1,1,0,0,0,0,1},
            {1,0,0,0,1,0,0,0,0,0,1,0,0,0,0,1},
            {1,0,0,0,1,0,0,0,0,0,1,0,0,0,0,1},
            {1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1},
            {1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1}
        };
        const int MW = 16, MH = 10;

        double px = 8, py = 5, dx = -1, dy = 0, plx = 0, ply = 0.66;
        double[] ex = { 3.5, 11.5, 6.5 }, ey = { 3.5, 3.5, 6.5 };
        Color[] ec = { Color.LimeGreen, Color.OrangeRed, Color.HotPink };
        double[] zBuf = new double[SW];

        DateTime lastTime = DateTime.Now;
        bool[] keys = new bool[256];
        Bitmap buf = new Bitmap(SW, SH);

        public Form1()
        {
            ClientSize = new Size(SW, SH);
            Text = "DOOM.cs";
            DoubleBuffered = true;
            KeyPreview = true; // Importante para capturar teclas

            var t = new System.Windows.Forms.Timer { Interval = 16 };
            t.Tick += (s, e) => { UpdateGame(); Invalidate(); };
            t.Start();
        }

        void UpdateGame()
        {
            DateTime now = DateTime.Now;
            double dt = (now - lastTime).TotalSeconds;
            lastTime = now;
            double ms = 4.0 * dt, rs = 3.0 * dt;

            // Movimento com colisão simples
            if (keys[(int)Keys.W]) { 
                if (MAP[(int)py, (int)(px + dx * ms)] == 0) px += dx * ms;
                if (MAP[(int)(py + dy * ms), (int)px] == 0) py += dy * ms;
            }
            if (keys[(int)Keys.S]) { 
                if (MAP[(int)py, (int)(px - dx * ms)] == 0) px -= dx * ms;
                if (MAP[(int)(py - dy * ms), (int)px] == 0) py -= dy * ms;
            }
            if (keys[(int)Keys.Left]) Rot(rs);
            if (keys[(int)Keys.Right]) Rot(-rs);
        }

        void Rot(double a)
        {
            double c = Math.Cos(a), s = Math.Sin(a);
            double oldDx = dx;
            dx = dx * c - dy * s;
            dy = oldDx * s + dy * c;
            double oldPlx = plx;
            plx = plx * c - ply * s;
            ply = oldPlx * s + ply * c;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var g = Graphics.FromImage(buf))
            {
                // Teto e chão
                g.Clear(Color.Black);
                g.FillRectangle(Brushes.DimGray, 0, 0, SW, SH / 2);
                g.FillRectangle(Brushes.SaddleBrown, 0, SH / 2, SW, SH / 2);

                // Raycasting
                for (int x = 0; x < SW; x++)
                {
                    double cx = 2.0 * x / (double)SW - 1.0;
                    double rdx = dx + plx * cx, rdy = dy + ply * cx;
                    int mx = (int)px, my = (int)py;
                    double ddx = Math.Abs(1 / rdx), ddy = Math.Abs(1 / rdy);
                    double sdx, sdy; int sx, sy;

                    if (rdx < 0) { sx = -1; sdx = (px - mx) * ddx; }
                    else { sx = 1; sdx = (mx + 1.0 - px) * ddx; }
                    if (rdy < 0) { sy = -1; sdy = (py - my) * ddy; }
                    else { sy = 1; sdy = (my + 1.0 - py) * ddy; }

                    bool side = false; int wt = 0;
                    while (true)
                    {
                        if (sdx < sdy) { sdx += ddx; mx += sx; side = false; }
                        else { sdy += ddy; my += sy; side = true; }
                        
                        if (mx < 0 || mx >= MW || my < 0 || my >= MH) break;
                        if (MAP[my, mx] > 0) { wt = MAP[my, mx]; break; }
                    }

                    double dist = side ? (sdy - ddy) : (sdx - ddx);
                    zBuf[x] = dist;

                    int lh = (int)(SH / dist);
                    int s0 = Math.Max(0, SH / 2 - lh / 2);
                    int e0 = Math.Min(SH - 1, SH / 2 + lh / 2);

                    Color wc = wt switch {
                        1 => Color.Firebrick,
                        2 => Color.SteelBlue,
                        3 => Color.ForestGreen,
                        _ => Color.Gray
                    };

                    if (side) wc = Color.FromArgb(wc.R / 2, wc.G / 2, wc.B / 2);
                    using (var p = new Pen(wc)) g.DrawLine(p, x, s0, x, e0);
                }

                // Sprites (Inimigos)
                int n = ex.Length;
                int[] ord = new int[n];
                double[] dists = new double[n];
                for (int i = 0; i < n; i++) {
                    ord[i] = i;
                    dists[i] = Math.Pow(px - ex[i], 2) + Math.Pow(py - ey[i], 2);
                }
                Array.Sort(dists, ord);
                Array.Reverse(ord);

                double invD = 1.0 / (plx * dy - dx * ply);
                foreach (int i in ord) {
                    double sx = ex[i] - px, sy = ey[i] - py;
                    double tx = invD * (dy * sx - dx * sy);
                    double ty = invD * (-ply * sx + plx * sy);
                    if (ty <= 0) continue;

                    int scx = (int)((SW / 2) * (1 + tx / ty));
                    int sh = Math.Abs((int)(SH / ty));
                    int sy0 = Math.Max(0, SH / 2 - sh / 2);
                    int ey0 = Math.Min(SH - 1, SH / 2 + sh / 2);

                    for (int c = scx - sh / 2; c < scx + sh / 2; c++) {
                        if (c >= 0 && c < SW && ty < zBuf[c]) {
                            using (var p = new Pen(ec[i])) g.DrawLine(p, c, sy0, c, ey0);
                        }
                    }
                }
                g.DrawString("W,A,S,D p/ Mover | Setas p/ Olhar", new Font("Arial", 10), Brushes.White, 10, 10);
            }
            e.Graphics.DrawImage(buf, 0, 0);
        }

        protected override void OnKeyDown(KeyEventArgs e) { 
            if (e.KeyValue < 256) keys[e.KeyValue] = true;
            if (e.KeyCode == Keys.Escape) Close(); 
        }

        protected override void OnKeyUp(KeyEventArgs e) { 
            if (e.KeyValue < 256) keys[e.KeyValue] = false; 
        }
    }
}