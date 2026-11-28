using System.Drawing.Drawing2D;
using System.Reflection;

namespace QstQuiz;

public static class UI
{
    public static readonly Color Green = Color.FromArgb(200, 230, 201);
    public static readonly Color Red = Color.FromArgb(255, 205, 210);
    public static readonly Color Neutral = Color.FromArgb(242, 242, 242);
    public static readonly Color DarkGreen = Color.FromArgb(46, 125, 50);
    public static readonly Color DarkRed = Color.FromArgb(198, 40, 40);
    public static readonly Color Accent = Color.FromArgb(67, 160, 71);
    public static readonly Color CardBack = Color.FromArgb(236, 238, 242);
    public static readonly Color Highlight = Color.FromArgb(255, 249, 196);
    public static readonly Color BarBack = Color.FromArgb(245, 245, 245);

    public static Font F(float size = 10f, FontStyle style = FontStyle.Regular) => new Font("Segoe UI", size, style);

    static Icon appIcon;
    public static Icon AppIcon
    {
        get
        {
            if (appIcon == null)
            {
                try
                {
                    using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico");
                    if (s != null) appIcon = new Icon(s);
                }
                catch { }
            }
            return appIcon;
        }
    }

    /// <summary>Плоская кнопка в стиле программы.</summary>
    public static Button Btn(string text, Color? back = null, float fontSize = 10.5f)
    {
        var color = back ?? Accent;
        var b = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Font = F(fontSize, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Margin = new Padding(6)
        };
        b.FlatAppearance.BorderSize = 0;
        b.EnabledChanged += (s, e) =>
        {
            b.BackColor = b.Enabled ? color : Color.FromArgb(215, 215, 215);
            b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
        };
        return b;
    }

    /// <summary>Верхняя шапка: заголовок слева, необязательный элемент справа.</summary>
    public static Control Bar(string title, Control right, out Label label)
    {
        var tl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BarBack,
            Padding = new Padding(12, 0, 12, 0),
            Margin = Padding.Empty
        };
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        label = new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = F(13f, FontStyle.Bold),
            AutoEllipsis = true,
            Margin = Padding.Empty
        };
        tl.Controls.Add(label, 0, 0);
        if (right != null) tl.Controls.Add(right, 1, 0);
        return tl;
    }

    /// <summary>Кнопка в шапке (как «Завершить» / «Назад»).</summary>
    public static Button BarButton(string text, Action onClick)
    {
        var b = Btn(text, null, 10f);
        b.Width = 120;
        b.Margin = new Padding(8, 8, 0, 8);
        b.Click += (s, e) => onClick();
        return b;
    }

    /// <summary>Каркас окна: шапка, содержимое, нижняя панель (необязательно).</summary>
    public static TableLayoutPanel Frame(Control top, Control content, Control bottom, int topH = 52, int bottomH = 64)
    {
        var tl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, topH));
        tl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, bottom == null ? 0 : bottomH));
        top.Dock = DockStyle.Fill; top.Margin = Padding.Empty;
        content.Dock = DockStyle.Fill; content.Margin = Padding.Empty;
        tl.Controls.Add(top, 0, 0);
        tl.Controls.Add(content, 0, 1);
        if (bottom != null)
        {
            bottom.Dock = DockStyle.Fill; bottom.Margin = Padding.Empty;
            tl.Controls.Add(bottom, 0, 2);
        }
        return tl;
    }

    /// <summary>Нижняя панель с равными по ширине кнопками.</summary>
    public static Control ButtonRow(params Button[] buttons)
    {
        var tl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = buttons.Length,
            RowCount = 1,
            Padding = new Padding(10, 6, 10, 6),
            Margin = Padding.Empty
        };
        tl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (int i = 0; i < buttons.Length; i++)
        {
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / buttons.Length));
            tl.Controls.Add(buttons[i], i, 0);
        }
        return tl;
    }

    public static void Info(IWin32Window owner, string text) =>
        MessageBox.Show(owner, text, "Тестирование", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Error(IWin32Window owner, string text) =>
        MessageBox.Show(owner, text, "Тестирование", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Confirm(IWin32Window owner, string text) =>
        MessageBox.Show(owner, text, "Тестирование", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

/// <summary>Круглая кнопка (значок «?»).</summary>
public class CircleButton : Control
{
    readonly Color color = UI.Accent;
    bool hover;

    public CircleButton(string text)
    {
        Text = text;
        Size = new Size(34, 34);
        Anchor = AnchorStyles.None;
        Cursor = Cursors.Hand;
        Font = UI.F(12f, FontStyle.Bold);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var br = new SolidBrush(hover ? Color.FromArgb(56, 142, 60) : color))
            g.FillEllipse(br, 1, 1, Width - 3, Height - 3);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Просмотр картинки на весь экран: колесо — масштаб, перетаскивание — сдвиг, Esc — закрыть.</summary>
public class ImageViewer : Form
{
    readonly Bitmap img;
    float zoom = 1f;
    PointF pan;
    Point last;
    bool drag;

    public ImageViewer(string path)
    {
        using (var fs = File.OpenRead(path))
        using (var src = Image.FromStream(fs))
            img = new Bitmap(src);

        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        KeyPreview = true;
        DoubleBuffered = true;

        var close = UI.Btn("Закрыть", Color.FromArgb(70, 70, 70), 10f);
        close.Dock = DockStyle.None;
        close.Size = new Size(110, 38);
        close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        close.Location = new Point(ClientSize.Width - 126, 12);
        close.Click += (s, e) => Close();
        Controls.Add(close);

        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        MouseWheel += OnWheel;
        MouseDown += (s, e) => { drag = true; last = e.Location; };
        MouseUp += (s, e) => drag = false;
        MouseMove += (s, e) =>
        {
            if (!drag) return;
            pan = new PointF(pan.X + e.X - last.X, pan.Y + e.Y - last.Y);
            last = e.Location;
            Invalidate();
        };
        MouseDoubleClick += (s, e) => { zoom = 1f; pan = PointF.Empty; Invalidate(); };
    }

    void OnWheel(object sender, MouseEventArgs e)
    {
        float old = zoom;
        zoom = Math.Clamp(zoom * (e.Delta > 0 ? 1.15f : 1f / 1.15f), 1f, 12f);
        if (zoom <= 1f) { pan = PointF.Empty; }
        else
        {
            float r = zoom / old;
            float cx = ClientSize.Width / 2f + pan.X, cy = ClientSize.Height / 2f + pan.Y;
            float ncx = e.X - (e.X - cx) * r, ncy = e.Y - (e.Y - cy) * r;
            pan = new PointF(ncx - ClientSize.Width / 2f, ncy - ClientSize.Height / 2f);
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        float fit = Math.Min((float)ClientSize.Width / img.Width, (float)ClientSize.Height / img.Height);
        float s = fit * zoom;
        float w = img.Width * s, h = img.Height * s;
        float x = (ClientSize.Width - w) / 2f + pan.X, y = (ClientSize.Height - h) / 2f + pan.Y;
        g.DrawImage(img, x, y, w, h);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) img.Dispose();
        base.Dispose(disposing);
    }
}
