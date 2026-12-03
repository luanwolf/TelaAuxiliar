# Gera assets/banner.png e assets/preview.png (cena simulada, nada de print real).
# Rode no Windows PowerShell: powershell -File scripts\build-images.ps1
$root = Split-Path $PSScriptRoot -Parent
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

public static class Img
{
    static readonly Color Accent = H("#4CC2FF"), Win = H("#202020"), Card = H("#2C2C2C"), Stroke = H("#3A3A3A"), Dim = H("#9D9D9D"), HoverC = H("#383838");
    static Color H(string s) { return ColorTranslator.FromHtml(s); }
    static Color A(int a, Color c) { return Color.FromArgb(a, c); }

    static GraphicsPath RR(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
    static void Fill(Graphics g, RectangleF r, float rad, Color c) { using (var p = RR(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
    static void Line(Graphics g, RectangleF r, float rad, Color c, float w) { using (var p = RR(r, rad)) using (var pen = new Pen(c, w)) g.DrawPath(pen, p); }
    static void Shadow(Graphics g, RectangleF r, float rad, int steps, int alpha)
    {
        for (int i = steps; i > 0; i--) { var s = r; s.Inflate(i * 2, i * 2); s.Offset(0, i); Fill(g, s, rad + i * 2, A(alpha / steps, Color.Black)); }
    }
    static Font F(float px, FontStyle st = FontStyle.Regular) { return new Font("Segoe UI Variable Text", px, st, GraphicsUnit.Pixel); }
    static Font Ico(float px) { return new Font("Segoe Fluent Icons", px, GraphicsUnit.Pixel); }
    static float T(Graphics g, string s, Font f, Color c, float x, float y) { using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic); return g.MeasureString(s, f, PointF.Empty, StringFormat.GenericTypographic).Width; }
    static float W(Graphics g, string s, Font f) { return g.MeasureString(s, f, PointF.Empty, StringFormat.GenericTypographic).Width; }

    static Graphics Setup(Bitmap b)
    {
        var g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        return g;
    }

    static void Cursor(Graphics g, float x, float y, float k)
    {
        float[,] pts = { { 0, 0 }, { 0, 62 }, { 16, 48 }, { 27, 72 }, { 39, 67 }, { 28, 43 }, { 48, 43 } };
        var pp = new PointF[7];
        for (int i = 0; i < 7; i++) pp[i] = new PointF(x + pts[i, 0] * k, y + pts[i, 1] * k);
        using (var pen = new Pen(H("#111111"), 6 * k) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, pp);
        g.FillPolygon(Brushes.White, pp);
    }

    // Os quadros do app.ico são PNG; o Icon.ToBitmap do .NET Framework não lê PNG de 256px, então lê direto.
    static Bitmap IcoFrame(string path, int size)
    {
        byte[] d = System.IO.File.ReadAllBytes(path);
        int n = BitConverter.ToUInt16(d, 4);
        for (int i = 0; i < n; i++)
        {
            int e = 6 + i * 16, w = d[e] == 0 ? 256 : d[e];
            if (w != size) continue;
            int len = BitConverter.ToInt32(d, e + 8), off = BitConverter.ToInt32(d, e + 12);
            return new Bitmap(new System.IO.MemoryStream(d, off, len));
        }
        throw new ArgumentException("tamanho não encontrado no .ico: " + size);
    }

    public static void Banner(string icoPath, string outPath)
    {
        var b = new Bitmap(1040, 300);
        using (var g = Setup(b))
        {
            var r = new RectangleF(0, 0, 1039, 299);
            using (var p = RR(r, 24)) using (var br = new LinearGradientBrush(r, H("#0E1626"), H("#1C3157"), 20f)) g.FillPath(br, p);
            using (var p = RR(r, 24)) { g.SetClip(p); using (var e = new GraphicsPath()) { e.AddEllipse(-120, -200, 620, 620); using (var pb = new PathGradientBrush(e) { CenterColor = A(70, Accent), SurroundColors = new[] { A(0, Accent) } }) g.FillPath(pb, e); } g.ResetClip(); }
            Line(g, r, 24, A(40, Color.White), 1.5f);
            using (var bm = IcoFrame(icoPath, 256)) g.DrawImage(bm, 56, 50, 200, 200);
            T(g, "Tela Auxiliar", F(68, FontStyle.Bold), Color.White, 290, 82);
            T(g, "Veja e controle o 2º monitor pela tela principal", F(26), H("#B8C6DD"), 294, 170);
        }
        b.Save(outPath, ImageFormat.Png);
    }

    public static void Preview(string icoPath, string outPath)
    {
        var b = new Bitmap(1600, 960);
        using (var g = Setup(b))
        {
            // Fundo estilo papel de parede do Windows 11
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, 1600, 960), H("#0A1120"), H("#1A2C50"), 35f)) g.FillRectangle(br, 0, 0, 1600, 960);
            using (var e = new GraphicsPath()) { e.AddEllipse(900, -300, 1100, 1000); using (var pb = new PathGradientBrush(e) { CenterColor = A(80, Accent), SurroundColors = new[] { A(0, Accent) } }) g.FillPath(pb, e); }

            var win = new RectangleF(160, 64, 1280, 832);
            Shadow(g, win, 10, 18, 160);
            Fill(g, win, 10, Win);

            // Barra de título
            using (var bm = IcoFrame(icoPath, 32)) g.DrawImage(bm, 176, 76, 20, 20);
            T(g, "Tela Auxiliar", F(13), Color.White, 206, 78);
            var cap = Ico(11);
            T(g, "", cap, Color.White, 1300, 81); T(g, "", cap, Color.White, 1346, 81); T(g, "", cap, Color.White, 1392, 81);

            // HUD
            float hy = 106;
            Fill(g, new RectangleF(170, hy + 6, 262, 38), 5, H("#2D2D2D"));
            T(g, "", Ico(16), Accent, 184, hy + 17);
            T(g, "DISPLAY2  ·  1920 × 1080", F(14), Color.White, 214, hy + 16);
            T(g, "", Ico(12), Dim, 406, hy + 20);
            float x = 1420;
            x -= 40; T(g, "", Ico(16), Color.White, x + 12, hy + 17);
            float w1 = W(g, "Fixado no topo", F(14)) + 58; x -= w1 + 4;
            Fill(g, new RectangleF(x, hy + 6, w1, 38), 5, H("#2D2D2D"));
            T(g, "", Ico(16), Accent, x + 12, hy + 17); T(g, "Fixado no topo", F(14), Accent, x + 40, hy + 16);
            float w0 = W(g, "Trazer janela", F(14)) + 58; x -= w0 + 4;
            T(g, "", Ico(16), Color.White, x + 12, hy + 17); T(g, "Trazer janela", F(14), Color.White, x + 40, hy + 16);
            using (var pen = new Pen(Stroke)) g.DrawLine(pen, 160, hy + 50, 1440, hy + 50);

            // Prévia do monitor do RPG (16:9)
            var v = new RectangleF(160, 164, 1280, 720);
            using (var clip = RR(new RectangleF(160, 164, 1280, 732), 10)) g.SetClip(clip);
            g.SetClip(v, CombineMode.Intersect);
            Scene(g, v);
            g.ResetClip();
            Line(g, win, 10, Stroke, 1);
        }
        b.Save(outPath, ImageFormat.Png);
    }

    // Cena simulada: mapa de mesa virtual + janelas de iniciativa e música
    static void Scene(Graphics g, RectangleF v)
    {
        g.FillRectangle(new SolidBrush(H("#263326")), v);
        using (var pen = new Pen(A(22, Color.White), 1)) { for (float gx = v.X; gx < v.Right; gx += 40) g.DrawLine(pen, gx, v.Y, gx, v.Bottom); for (float gy = v.Y; gy < v.Bottom; gy += 40) g.DrawLine(pen, v.X, gy, v.Right, gy); }
        // rio
        using (var pen = new Pen(H("#2F5E7E"), 46) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawBezier(pen, v.X - 20, v.Y + 520, v.X + 240, v.Y + 420, v.X + 420, v.Y + 700, v.X + 720, v.Y + 760);
        // árvores
        var rnd = new Random(7);
        for (int i = 0; i < 26; i++) { float tx = v.X + 980 + rnd.Next(0, 300), ty = v.Y + 380 + rnd.Next(0, 340), tr = 22 + rnd.Next(0, 18); Fill(g, new RectangleF(tx - tr, ty - tr, tr * 2, tr * 2), tr, A(230, H(i % 2 == 0 ? "#2D4F31" : "#355C39"))); }
        // taverna
        var room = new RectangleF(v.X + 200, v.Y + 120, 560, 340);
        g.FillRectangle(new SolidBrush(H("#6A5843")), room);
        using (var pen = new Pen(A(40, Color.Black), 1)) for (float py = room.Y + 20; py < room.Bottom; py += 20) g.DrawLine(pen, room.X, py, room.Right, py);
        using (var pen = new Pen(H("#2E241B"), 12)) g.DrawRectangle(pen, room.X, room.Y, room.Width, room.Height);
        g.FillRectangle(new SolidBrush(H("#6A5843")), room.X + 240, room.Bottom - 8, 80, 16); // porta
        float[,] tables = { { 110, 90 }, { 300, 90 }, { 110, 240 }, { 300, 240 }, { 470, 170 } };
        for (int i = 0; i < 5; i++) Fill(g, new RectangleF(room.X + tables[i, 0] - 32, room.Y + tables[i, 1] - 32, 64, 64), 32, H("#8E6C49"));
        T(g, "Taverna do Corvo", F(16, FontStyle.Bold), A(220, H("#F3E6CF")), room.X + 16, room.Y + 14);
        // tokens
        string[] tc = { "#E5484D", "#46A758", "#3E8ED0", "#8E4EC6", "#E5484D" }; string[] tl = { "K", "L", "T", "M", "G" };
        float[,] tp = { { 175, 165 }, { 260, 300 }, { 395, 175 }, { 430, 330 }, { 640, 260 } };
        for (int i = 0; i < 5; i++)
        {
            var c = new RectangleF(room.X + tp[i, 0] - 20, room.Y + tp[i, 1] - 20, 40, 40);
            Fill(g, c, 20, H("#1C1C1C")); Line(g, c, 20, H(tc[i]), 4);
            T(g, tl[i], F(16, FontStyle.Bold), Color.White, c.X + 14, c.Y + 10);
        }

        // Janela "Iniciativa" (alvo do mouse)
        var ini = new RectangleF(v.X + 900, v.Y + 70, 300, 250);
        Shadow(g, ini, 8, 8, 90); Fill(g, ini, 8, H("#2B2B2B")); Line(g, ini, 8, Stroke, 1);
        string[] rows = { "Kael", "Goblin", "Lyra", "Thorn", "Mira" }; string[] rolls = { "19", "17", "14", "11", "9" };
        for (int i = 0; i < 5; i++)
        {
            float ry = ini.Y + 42 + i * 40;
            if (i == 0) Fill(g, new RectangleF(ini.X + 8, ry, ini.Width - 16, 34), 5, A(50, Accent));
            T(g, (i + 1) + "", F(14), Dim, ini.X + 20, ry + 8); T(g, rows[i], F(14), Color.White, ini.X + 48, ry + 8); T(g, rolls[i], F(14, FontStyle.Bold), i == 0 ? Accent : Color.White, ini.Right - 44, ry + 8);
        }

        // Janela "Música ambiente"
        var mus = new RectangleF(v.X + 40, v.Y + 560, 320, 120);
        Shadow(g, mus, 8, 8, 90); Fill(g, mus, 8, H("#2B2B2B")); Line(g, mus, 8, Stroke, 1);
        T(g, "Música ambiente", F(13), Dim, mus.X + 14, mus.Y + 10);
        T(g, "Taverna à noite", F(16, FontStyle.Bold), Color.White, mus.X + 14, mus.Y + 36);
        Fill(g, new RectangleF(mus.X + 14, mus.Y + 80, 230, 4), 2, H("#454545")); Fill(g, new RectangleF(mus.X + 14, mus.Y + 80, 140, 4), 2, Accent);
        T(g, "", Ico(20), Color.White, mus.Right - 48, mus.Y + 70);

        // Contorno de alvo (como o app desenha)
        var o = ini; o.Inflate(2, 2);
        Fill(g, o, 8, A(28, Accent)); Line(g, o, 8, Accent, 2.5f);
        float lw = W(g, "Iniciativa", F(13)) + 22;
        Fill(g, new RectangleF(o.X + 8, o.Y + 8, lw, 28), 14, A(235, Card));
        T(g, "Iniciativa", F(13), Color.White, o.X + 19, o.Y + 14);

        // Menu do botão direito
        float mx = v.X + 1000, my = v.Y + 236;
        Cursor(g, mx - 14, my - 18, 0.42f);
        string[] items = { "Iniciativa", "Maximizar", "Restaurar", "Minimizar", "Enviar ao monitor principal", "Fechar", "-", "Trazer janela para este monitor" };
        float ih = 34, mh = 8 + ih * 7 + 9 + 8;
        var menu = new RectangleF(mx, my, 268, mh);
        Shadow(g, menu, 8, 10, 120); Fill(g, menu, 8, Card); Line(g, menu, 8, H("#3F3F3F"), 1);
        float iy = my + 8;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] == "-") { using (var pen = new Pen(H("#3F3F3F"))) g.DrawLine(pen, mx + 8, iy + 4, mx + 260, iy + 4); iy += 9; continue; }
            if (i == 1) Fill(g, new RectangleF(mx + 5, iy + 1, 258, ih - 2), 4, HoverC);
            T(g, items[i], F(14), i == 0 ? Dim : Color.White, mx + 16, iy + 8);
            if (i == items.Length - 1) T(g, "", Ico(11), Color.White, mx + 244, iy + 12);
            iy += ih;
        }
    }
}
'@
$ico = Join-Path $root 'app.ico'
[Img]::Banner($ico, (Join-Path $root 'assets\banner.png'))
[Img]::Preview($ico, (Join-Path $root 'assets\preview.png'))
"ok"
