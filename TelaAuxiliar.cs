// Tela Auxiliar: espelha o 2º monitor numa janela e repassa o mouse para ele.
// Compilar: build.cmd  (usa o csc.exe que já vem no Windows, sem dependências)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Tela Auxiliar")]
[assembly: System.Reflection.AssemblyProduct("Tela Auxiliar")]
[assembly: System.Reflection.AssemblyVersion("1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0")]

class TelaAuxiliar : Form
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern void mouse_event(uint f, int dx, int dy, int data, IntPtr extra);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    struct POINT { public int X, Y; }
    struct RECT { public int L, T, R, B; }

    const uint LEFTDOWN = 0x2, LEFTUP = 0x4, WHEEL = 0x800;
    const uint NOSIZE = 0x1, NOZORDER = 0x4, NOACTIVATE = 0x10;
    const int SW_MAX = 3, SW_MIN = 6, SW_RESTORE = 9;

    // Paleta do tema escuro do Windows 11
    static readonly Color Bg = Color.FromArgb(0x20, 0x20, 0x20), Card = Color.FromArgb(0x2C, 0x2C, 0x2C),
        Stroke = Color.FromArgb(0x3A, 0x3A, 0x3A), Hover = Color.FromArgb(0x33, 0x33, 0x33),
        Dim = Color.FromArgb(0x9D, 0x9D, 0x9D), Accent = ReadAccent();
    static readonly string TextFace = PickFont("Segoe UI Variable Text", "Segoe UI");
    static readonly string IconFace = PickFont("Segoe Fluent Icons", "Segoe MDL2 Assets");
    static readonly ToolStripRenderer MenuLook = new DarkRenderer();

    Screen mon;
    Bitmap frame;
    System.Windows.Forms.Timer timer;
    MouseButtons downBtn = MouseButtons.None;
    Point downAt;
    bool dragging, ctrlDrag;
    IntPtr dragWin, hoverWin;
    RECT dragStart;
    int hoverBtn = -1, pressBtn = -1;
    float fontScale;
    Font uiFont, uiBold, iconFont;

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--test") { Environment.Exit(SelfTest() ? 0 : 1); }
        // Calibração: sem isso, com escala de 125%/150% os cliques caem no lugar errado.
        try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch (EntryPointNotFoundException) { }
        Screen target = null;
        // Começa no primeiro monitor não-principal; dá para trocar pelo seletor na barra.
        foreach (Screen s in Screen.AllScreens) if (!s.Primary) { target = s; break; }
        if (target == null) { MessageBox.Show("Nenhum segundo monitor encontrado.", "Tela Auxiliar"); return; }
        Application.EnableVisualStyles();
        Application.Run(new TelaAuxiliar(target));
    }

    TelaAuxiliar(Screen m)
    {
        mon = m;
        Text = "Tela Auxiliar";
        // .ico completo embutido: o ExtractAssociatedIcon só entrega 32px e a barra de título fica sem ícone.
        System.IO.Stream ico = typeof(TelaAuxiliar).Assembly.GetManifestResourceStream("app.ico");
        if (ico != null) Icon = new Icon(ico);
        DoubleBuffered = true;
        BackColor = Bg;
        ClientSize = new Size(m.Bounds.Width / 2, m.Bounds.Height / 2 + 44);
        MinimumSize = new Size(420, 260);
        frame = new Bitmap(m.Bounds.Width, m.Bounds.Height);
        timer = new System.Windows.Forms.Timer();
        timer.Interval = 100; // ~10 fps, leve
        timer.Tick += delegate { Grab(); Invalidate(); };
        timer.Start();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = 1;
        DwmSetWindowAttribute(Handle, 20, ref on, 4); // barra de título escura
    }

    float F { get { return GetDpiForWindow(Handle) / 96f; } }
    int Bar { get { return (int)(44 * F); } }

    void EnsureFonts()
    {
        float f = F;
        if (f == fontScale) return;
        fontScale = f;
        uiFont = new Font(TextFace, 13 * f, GraphicsUnit.Pixel);
        uiBold = new Font(TextFace, 13 * f, FontStyle.Bold, GraphicsUnit.Pixel);
        iconFont = new Font(IconFace, 14 * f, GraphicsUnit.Pixel);
    }

    void Grab()
    {
        if (WindowState == FormWindowState.Minimized) return;
        try { using (Graphics g = Graphics.FromImage(frame)) g.CopyFromScreen(mon.Bounds.Location, Point.Empty, mon.Bounds.Size); }
        catch (System.ComponentModel.Win32Exception) { } // tela de UAC/bloqueio: mantém o último quadro
    }

    // ---------- desenho ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        EnsureFonts();
        Graphics g = e.Graphics;
        Rectangle v = View();
        g.InterpolationMode = InterpolationMode.Bilinear;
        g.DrawImage(frame, v);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        IntPtr w = dragging && !ctrlDrag ? dragWin : hoverWin;
        if (w != IntPtr.Zero) DrawTarget(g, w, v);
        DrawBar(g);
        if (hoverBtn == 2) DrawHelp(g);
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

    void DrawBar(Graphics g)
    {
        float f = F;
        int bar = Bar;
        using (SolidBrush b = new SolidBrush(Bg)) g.FillRectangle(b, 0, 0, ClientSize.Width, bar);
        using (Pen p = new Pen(Stroke)) g.DrawLine(p, 0, bar - 1, ClientSize.Width, bar - 1);
        Rectangle[] btns = Buttons();
        for (int i = 0; i < btns.Length; i++)
        {
            Rectangle r = btns[i];
            if (i == hoverBtn || (i == 1 && TopMost))
                using (SolidBrush b = new SolidBrush(i == pressBtn ? Stroke : Hover)) using (GraphicsPath p = RoundRect(r, 4 * f)) g.FillPath(b, p);
            Color c = i == 1 && TopMost ? Accent : Color.White;
            int ix = r.X + (int)(10 * f);
            TextRenderer.DrawText(g, Glyph(i), iconFont, new Rectangle(ix, r.Y, (int)(16 * f), r.Height), i == 3 ? Accent : c, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            if (i == 3) // seta do seletor de monitor
                TextRenderer.DrawText(g, "", iconFont, new Rectangle(r.Right - (int)(26 * f), r.Y, (int)(16 * f), r.Height), Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            if (Label(i).Length > 0)
                TextRenderer.DrawText(g, Label(i), uiFont, new Rectangle(ix + (int)(24 * f), r.Y, r.Width, r.Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // Bot\u00F5es: 0 trazer janela, 1 fixar, 2 ajuda, 3 seletor de monitor (\u00E0 esquerda)
    string Glyph(int i) { return i == 0 ? "\uE8A7" : i == 1 ? (TopMost ? "\uE840" : "\uE718") : i == 2 ? "\uE897" : "\uE7F4"; }
    string Label(int i) { return i == 0 ? "Trazer janela" : i == 1 ? (TopMost ? "Fixado no topo" : "Fixar no topo") : i == 2 ? "" : MonName(mon); }

    static string MonName(Screen s) { return s.DeviceName.Replace(@"\\.\", "") + "  \u00B7  " + s.Bounds.Width + " \u00D7 " + s.Bounds.Height; }

    Rectangle[] Buttons()
    {
        EnsureFonts();
        float f = F;
        int h = (int)(32 * f), y = (Bar - h) / 2, right = ClientSize.Width - (int)(8 * f);
        Rectangle[] r = new Rectangle[4];
        for (int i = 3; i >= 0; i--)
        {
            string t = Label(i);
            int w = (int)(36 * f) + (t.Length > 0 ? TextRenderer.MeasureText(t, uiFont, Size.Empty, TextFormatFlags.NoPadding).Width + (int)(22 * f) : 0);
            if (i == 3) { r[i] = new Rectangle((int)(6 * f), y, w + (int)(20 * f), h); continue; }
            right -= w;
            r[i] = new Rectangle(right, y, w, h);
            right -= (int)(4 * f);
        }
        return r;
    }

    void DrawTarget(Graphics g, IntPtr w, Rectangle v)
    {
        RECT r;
        if (!GetWindowRect(w, out r)) return;
        Rectangle sr = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
        sr.Intersect(mon.Bounds);
        if (sr.Width <= 0 || sr.Height <= 0) return;
        Rectangle pr = new Rectangle(v.X + (int)((long)(sr.X - mon.Bounds.X) * v.Width / mon.Bounds.Width),
                                     v.Y + (int)((long)(sr.Y - mon.Bounds.Y) * v.Height / mon.Bounds.Height),
                                     (int)((long)sr.Width * v.Width / mon.Bounds.Width),
                                     (int)((long)sr.Height * v.Height / mon.Bounds.Height));
        float f = F;
        using (GraphicsPath p = RoundRect(pr, 6 * f))
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(28, Accent))) g.FillPath(b, p);
            using (Pen pen = new Pen(Accent, 2 * f)) g.DrawPath(pen, p);
        }
        string t = Short(Str(w, false));
        if (t.Length == 0) return;
        Size ts = TextRenderer.MeasureText(t, uiFont, Size.Empty, TextFormatFlags.NoPadding);
        Rectangle pill = new Rectangle(pr.X + (int)(8 * f), pr.Y + (int)(8 * f), ts.Width + (int)(20 * f), ts.Height + (int)(10 * f));
        using (SolidBrush b = new SolidBrush(Color.FromArgb(235, Card))) using (GraphicsPath p = RoundRect(pill, pill.Height / 2f)) g.FillPath(b, p);
        TextRenderer.DrawText(g, t, uiFont, new Point(pill.X + (int)(10 * f), pill.Y + (int)(5 * f)), Color.White, Card, TextFormatFlags.NoPadding);
    }

    static readonly string[,] HelpLines = {
        { "Clique", "clica no monitor do RPG" },
        { "Arrastar", "move a janela" },
        { "Ctrl + arrastar", "arrasta dentro do app (tokens, arquivos)" },
        { "Rodinha", "rola o conteúdo" },
        { "Botão direito", "menu da janela" },
        { "Teclado", "vai para a última janela clicada" } };

    void DrawHelp(Graphics g)
    {
        float f = F;
        int line = (int)(26 * f), pad = (int)(16 * f), keyW = (int)(120 * f), w = (int)(400 * f);
        Rectangle r = new Rectangle(ClientSize.Width - w - (int)(8 * f), Bar + (int)(8 * f), w, pad * 2 + line * HelpLines.GetLength(0));
        using (GraphicsPath p = RoundRect(r, 8 * f))
        {
            using (SolidBrush b = new SolidBrush(Card)) g.FillPath(b, p);
            using (Pen pen = new Pen(Stroke)) g.DrawPath(pen, p);
        }
        for (int i = 0; i < HelpLines.GetLength(0); i++)
        {
            int y = r.Y + pad + i * line;
            TextRenderer.DrawText(g, HelpLines[i, 0], uiBold, new Point(r.X + pad, y), Accent, Card, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, HelpLines[i, 1], uiFont, new Point(r.X + pad + keyW, y), Color.White, Card, TextFormatFlags.NoPadding);
        }
    }

    internal static GraphicsPath RoundRect(Rectangle r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Max(1f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // ---------- geometria ----------

    Rectangle View() { int b = Bar; return Fit(new Rectangle(0, b, ClientSize.Width, Math.Max(1, ClientSize.Height - b)), mon.Bounds.Size); }

    static Rectangle Fit(Rectangle area, Size b)
    {
        bool wide = (long)area.Width * b.Height <= (long)area.Height * b.Width;
        int w = Math.Max(1, wide ? area.Width : (int)((long)area.Height * b.Width / b.Height));
        int h = Math.Max(1, wide ? (int)((long)area.Width * b.Height / b.Width) : area.Height);
        return new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
    }

    static Point Map(Point p, Rectangle view, Rectangle screen)
    {
        return new Point(screen.X + (int)((long)(p.X - view.X) * screen.Width / view.Width),
                         screen.Y + (int)((long)(p.Y - view.Y) * screen.Height / view.Height));
    }

    Point ToMon(Point client) { return Map(client, View(), mon.Bounds); }

    // Evento com posição absoluta embutida: a ordem fica garantida na fila de entrada do Windows.
    static void Inject(Point p, uint flags, int data)
    {
        Rectangle v = SystemInformation.VirtualScreen;
        int nx = (int)((long)(p.X - v.Left) * 65535 / Math.Max(1, v.Width - 1));
        int ny = (int)((long)(p.Y - v.Top) * 65535 / Math.Max(1, v.Height - 1));
        mouse_event(flags | 0x1 | 0x8000 | 0x4000, nx, ny, data, IntPtr.Zero); // MOVE|ABSOLUTE|VIRTUALDESK
    }

    int ButtonAt(Point p)
    {
        Rectangle[] b = Buttons();
        for (int i = 0; i < b.Length; i++) if (b[i].Contains(p)) return i;
        return -1;
    }

    // ---------- mouse ----------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Y < Bar) { pressBtn = ButtonAt(e.Location); Invalidate(); return; }
        if (!View().Contains(e.Location)) return;
        downBtn = e.Button; downAt = e.Location; dragging = false;
        ctrlDrag = (ModifierKeys & Keys.Control) != 0;
        dragWin = e.Button == MouseButtons.Left ? RootAt(ToMon(e.Location)) : IntPtr.Zero;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (downBtn == MouseButtons.None)
        {
            int hb = e.Y < Bar ? ButtonAt(e.Location) : -1;
            IntPtr hw = hb < 0 && View().Contains(e.Location) ? RootAt(ToMon(e.Location)) : IntPtr.Zero;
            if (hb != hoverBtn || hw != hoverWin) { hoverBtn = hb; hoverWin = hw; Invalidate(); }
            Cursor = hb >= 0 ? Cursors.Hand : Cursors.Default;
            return;
        }
        if (downBtn != MouseButtons.Left) return;
        if (!dragging)
        {
            if (Math.Abs(e.X - downAt.X) + Math.Abs(e.Y - downAt.Y) < 5) return;
            dragging = true;
            if (!ctrlDrag && dragWin != IntPtr.Zero)
            {
                if (IsZoomed(dragWin)) ShowWindow(dragWin, SW_RESTORE);
                GetWindowRect(dragWin, out dragStart);
                Cursor = Cursors.SizeAll;
            }
        }
        if (ctrlDrag || dragWin == IntPtr.Zero) return;
        Rectangle v = View();
        int dx = (int)((long)(e.X - downAt.X) * mon.Bounds.Width / v.Width);
        int dy = (int)((long)(e.Y - downAt.Y) * mon.Bounds.Height / v.Height);
        SetWindowPos(dragWin, IntPtr.Zero, dragStart.L + dx, dragStart.T + dy, 0, 0, NOSIZE | NOZORDER | NOACTIVATE);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (downBtn != MouseButtons.None) return;
        hoverBtn = -1; hoverWin = IntPtr.Zero; Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (pressBtn >= 0)
        {
            int b0 = pressBtn; pressBtn = -1;
            if (ButtonAt(e.Location) == b0) ClickButton(b0);
            Invalidate();
            return;
        }
        MouseButtons b = downBtn;
        downBtn = MouseButtons.None;
        Cursor = Cursors.Default;
        Point back = Cursor.Position;
        if (b == MouseButtons.Left && !dragging)
        {
            Point p = ToMon(downAt);
            Inject(p, LEFTDOWN, 0); Inject(p, LEFTUP, 0); Inject(back, 0, 0);
        }
        else if (b == MouseButtons.Left && ctrlDrag)
        {
            // shortcut: o arrasto é reproduzido ao soltar, não ao vivo; serve para tokens/arquivos, não para desenhar.
            Point a = ToMon(downAt), z = ToMon(View().Contains(e.Location) ? e.Location : downAt);
            Inject(a, LEFTDOWN, 0);
            for (int i = 1; i <= 10; i++) { Thread.Sleep(10); Inject(new Point(a.X + (z.X - a.X) * i / 10, a.Y + (z.Y - a.Y) * i / 10), 0, 0); }
            Inject(z, LEFTUP, 0); Inject(back, 0, 0);
        }
        else if (b == MouseButtons.Right) ShowMenu(e.Location);
        dragging = false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (!View().Contains(e.Location)) return;
        Point back = Cursor.Position;
        Inject(ToMon(e.Location), WHEEL, e.Delta); Inject(back, 0, 0);
    }

    void ClickButton(int i)
    {
        if (i == 0)
        {
            ContextMenuStrip m = NewMenu();
            AddBringItems(m.Items);
            Rectangle r = Buttons()[0];
            PopMenu(m, new Point(r.X, r.Bottom + (int)(4 * F)));
        }
        else if (i == 1) TopMost = !TopMost;
        else if (i == 3)
        {
            ContextMenuStrip m = NewMenu();
            foreach (Screen s in Screen.AllScreens)
            {
                Screen ss = s;
                string t = (s.DeviceName == mon.DeviceName ? "✓   " : "      ") + MonName(s) + (s.Primary ? "   (principal)" : "");
                m.Items.Add(t, null, delegate { SetMonitor(ss); });
            }
            Rectangle r = Buttons()[3];
            PopMenu(m, new Point(r.X, r.Bottom + (int)(4 * F)));
        }
    }

    void SetMonitor(Screen s)
    {
        mon = s;
        frame.Dispose();
        frame = new Bitmap(s.Bounds.Width, s.Bounds.Height);
        hoverWin = IntPtr.Zero;
        Grab();
        Invalidate();
    }

    // ---------- janelas ----------

    static string Str(IntPtr h, bool cls)
    {
        StringBuilder s = new StringBuilder(256);
        if (cls) GetClassName(h, s, s.Capacity); else GetWindowText(h, s, s.Capacity);
        return s.ToString();
    }

    // Área de trabalho e barra de tarefas não podem ser movidas nem "fechadas" (fechar o desktop abre o desligar).
    static bool IsShell(IntPtr h)
    {
        string c = Str(h, true);
        return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd";
    }

    static IntPtr RootAt(Point p)
    {
        POINT pt; pt.X = p.X; pt.Y = p.Y;
        IntPtr h = GetAncestor(WindowFromPoint(pt), 2); // GA_ROOT
        return h == IntPtr.Zero || IsShell(h) ? IntPtr.Zero : h;
    }

    List<IntPtr> Windows()
    {
        List<IntPtr> list = new List<IntPtr>();
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            int cloaked;
            if (h != Handle && IsWindowVisible(h) && GetWindow(h, 4) == IntPtr.Zero && Str(h, false).Length > 0 && !IsShell(h)
                && !(DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0))
                list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    static void MoveTo(IntPtr h, Screen s)
    {
        bool max = IsZoomed(h);
        ShowWindow(h, SW_RESTORE);
        RECT r; GetWindowRect(h, out r);
        Rectangle wa = s.WorkingArea;
        int w = Math.Min(r.R - r.L, wa.Width), hh = Math.Min(r.B - r.T, wa.Height);
        SetWindowPos(h, IntPtr.Zero, wa.X + (wa.Width - w) / 2, wa.Y + (wa.Height - hh) / 2, w, hh, NOZORDER | NOACTIVATE);
        if (max) ShowWindow(h, SW_MAX);
    }

    static string Short(string t) { return t.Length > 60 ? t.Substring(0, 57) + "..." : t; }

    // ---------- menus ----------

    ContextMenuStrip NewMenu()
    {
        ContextMenuStrip m = new ContextMenuStrip();
        m.Renderer = MenuLook;
        m.Font = new Font(TextFace, 9.5f);
        m.ShowImageMargin = false;
        m.Closed += delegate { BeginInvoke((MethodInvoker)m.Dispose); };
        return m;
    }

    // Cantos arredondados e itens mais altos, como os menus do Windows 11.
    void PopMenu(ContextMenuStrip m, Point at)
    {
        Style(m);
        m.Show(this, at);
    }

    static void Style(ToolStripDropDown d)
    {
        int round = 2;
        DwmSetWindowAttribute(d.Handle, 33, ref round, 4); // DWMWA_WINDOW_CORNER_PREFERENCE = ROUND
        foreach (ToolStripItem it in d.Items)
        {
            if (it is ToolStripSeparator) continue;
            it.Padding = new Padding(6, 5, 6, 5);
            ToolStripMenuItem mi = it as ToolStripMenuItem;
            if (mi != null && mi.HasDropDownItems)
            {
                ToolStripDropDownMenu sub = (ToolStripDropDownMenu)mi.DropDown;
                sub.Renderer = MenuLook; sub.ShowImageMargin = false; sub.Font = d.Font;
                Style(sub);
            }
        }
    }

    void AddBringItems(ToolStripItemCollection items)
    {
        int n = 0;
        foreach (IntPtr h in Windows())
        {
            RECT r; GetWindowRect(h, out r);
            if (mon.Bounds.Contains((r.L + r.R) / 2, (r.T + r.B) / 2)) continue;
            IntPtr hh = h;
            items.Add(Short(Str(h, false)), null, delegate { MoveTo(hh, mon); });
            n++;
        }
        if (n == 0) items.Add(new ToolStripLabel("Nenhuma outra janela aberta"));
    }

    void ShowMenu(Point client)
    {
        ContextMenuStrip m = NewMenu();
        IntPtr w = View().Contains(client) ? RootAt(ToMon(client)) : IntPtr.Zero;
        if (w != IntPtr.Zero)
        {
            ToolStripLabel title = new ToolStripLabel(Short(Str(w, false)));
            title.ForeColor = Dim;
            m.Items.Add(title);
            m.Items.Add("Maximizar", null, delegate { ShowWindow(w, SW_MAX); });
            m.Items.Add("Restaurar", null, delegate { ShowWindow(w, SW_RESTORE); });
            m.Items.Add("Minimizar", null, delegate { ShowWindow(w, SW_MIN); });
            m.Items.Add("Enviar ao monitor principal", null, delegate { MoveTo(w, Screen.PrimaryScreen); });
            m.Items.Add("Fechar", null, delegate { PostMessage(w, 0x10, IntPtr.Zero, IntPtr.Zero); }); // WM_CLOSE: o app ainda pode perguntar se quer salvar
            m.Items.Add(new ToolStripSeparator());
        }
        ToolStripMenuItem bring = new ToolStripMenuItem("Trazer janela para este monitor");
        AddBringItems(bring.DropDownItems);
        m.Items.Add(bring);
        PopMenu(m, client);
    }

    // ---------- tema ----------

    static Color ReadAccent()
    {
        object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null);
        if (!(v is int)) return Color.FromArgb(0x4C, 0xC2, 0xFF);
        int abgr = (int)v;
        Color c = Color.FromArgb(abgr & 0xFF, (abgr >> 8) & 0xFF, (abgr >> 16) & 0xFF);
        // Accent muito escuro some no fundo escuro: clareia como o Windows faz no modo escuro.
        return c.GetBrightness() < 0.45f ? ControlPaint.Light(c, 0.6f) : c;
    }

    static string PickFont(string want, string fallback)
    {
        using (Font f = new Font(want, 10)) return f.Name == want ? want : fallback;
    }

    class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { RoundedEdges = false; }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Hover)) using (GraphicsPath p = RoundRect(new Rectangle(4, 1, e.Item.Width - 8, e.Item.Height - 2), 4))
                e.Graphics.FillPath(b, p);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Color.FromArgb(0x78, 0x78, 0x78) : e.Item is ToolStripLabel ? Dim : Color.White;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Color.White; base.OnRenderArrow(e); }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (Pen p = new Pen(Stroke)) e.Graphics.DrawLine(p, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
        }
    }

    class DarkColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Card; } }
        public override Color MenuBorder { get { return Stroke; } }
        public override Color ImageMarginGradientBegin { get { return Card; } }
        public override Color ImageMarginGradientMiddle { get { return Card; } }
        public override Color ImageMarginGradientEnd { get { return Card; } }
    }

    static bool SelfTest()
    {
        Rectangle scr = new Rectangle(-1920, 0, 1920, 1080);
        Rectangle v = Fit(new Rectangle(0, 44, 1000, 1000), scr.Size); // letterbox vertical, abaixo da barra
        return v == new Rectangle(0, 263, 1000, 562)
            && Map(new Point(v.X, v.Y), v, scr) == new Point(-1920, 0)
            && Map(new Point(500, 263 + 281), v, scr) == new Point(-1920 + 960, 540);
    }
}

