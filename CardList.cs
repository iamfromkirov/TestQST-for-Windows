using System.Drawing.Drawing2D;

namespace QstQuiz;

public sealed class AnswerModel
{
    public string Text;
    public Color Back = UI.Neutral;
    public bool ShowMark;        // рисовать кружок/квадратик выбора
    public bool Multi;           // квадрат (несколько ответов) или круг (один)
    public bool Marked;          // выбран
    public bool Clickable;       // реагирует на щелчок
    public string Caption;       // подпись под текстом, например «Ваш ответ»
}

public sealed class CardModel
{
    public string Header;                 // «Вопрос 3»
    public string Status;                 // «Верно» / «Неверно» справа в заголовке
    public Color StatusColor = Color.Black;
    public string Title;                  // текст вопроса
    public string Note;                   // пояснение серым
    public string ImagePath;              // найденный файл картинки
    public string ImageMissing;           // текст, если картинка не найдена
    public Color Back = UI.CardBack;      // Color.Empty — без фона карточки
    public List<AnswerModel> Answers = new();

    public void ApplyImage(TestStorage storage, TestInfo test, string reference)
    {
        if (string.IsNullOrWhiteSpace(reference)) return;
        var f = storage.ResolveImage(test, reference);
        if (f == null) ImageMissing = "[изображение не найдено: " + reference + "]";
        else ImagePath = f;
    }
}

/// <summary>
/// Прокручиваемый список карточек вопросов с собственной отрисовкой
/// (быстро работает даже с сотнями вопросов).
/// </summary>
public class CardList : Control
{
    sealed class Lay
    {
        public int Height;
        public bool HasHeader;
        public Rectangle Header, Title, Note, Image, Missing;
        public Rectangle[] Ans, AnsText, AnsCap, AnsMark;
    }

    const TextFormatFlags TF = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding |
                               TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.Top;

    readonly VScrollBar sb = new() { Dock = DockStyle.Right };
    List<CardModel> cards = new();
    Lay[] lays = Array.Empty<Lay>();
    int[] tops = Array.Empty<int>();
    int totalH, cardW, layoutWidth = -1;

    Font fText, fBold, fSmall, fSmallBold;
    bool compact;

    public event Action<int, int> AnswerClicked;   // (номер карточки, номер ответа)
    public event Action<string> ImageClicked;      // путь к картинке

    static readonly Dictionary<string, Bitmap> bmpCache = new();
    static readonly Dictionary<string, Size> sizeCache = new();

    public CardList()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = Color.White;
        Controls.Add(sb);
        sb.ValueChanged += (s, e) => Invalidate();
        Compact = false;
    }

    public bool Compact
    {
        get => compact;
        set
        {
            compact = value;
            fText = UI.F(compact ? 9.5f : 10.5f);
            fBold = UI.F(compact ? 9.5f : 11f, FontStyle.Bold);
            fSmall = UI.F(compact ? 8.5f : 9f);
            fSmallBold = UI.F(compact ? 8.5f : 9.5f, FontStyle.Bold);
            layoutWidth = -1;
            Invalidate();
        }
    }

    // размеры в пикселях с учётом масштаба экрана
    int S(int v) => (int)Math.Round(v * DeviceDpi / 96.0);
    int M => S(8);
    int Pad => S(compact ? 8 : 14);
    int Gap => S(compact ? 4 : 8);
    int AnsGap => S(compact ? 3 : 6);
    int AnsPad => S(compact ? 5 : 10);
    int MarkSz => S(compact ? 16 : 22);
    int CardGap => S(compact ? 6 : 12);
    int MaxImgH => S(compact ? 200 : 320);

    // ---------- публичный интерфейс ----------

    public void SetCards(IEnumerable<CardModel> list, bool resetScroll)
    {
        cards = list.ToList();
        int keep = sb.Value;
        DoLayout();
        SetScroll(resetScroll ? 0 : keep);
        Invalidate();
    }

    public void ScrollToCard(int i)
    {
        if (i < 0 || i >= tops.Length) return;
        SetScroll(tops[i]);
    }

    public void ScrollWheel(int delta) => SetScroll(sb.Value - delta / 120 * 70);

    // ---------- раскладка ----------

    static string Fix(string s) => (s ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n");

    static int MeasureH(string s, Font f, int w)
    {
        if (string.IsNullOrEmpty(s)) return f.Height;
        int h = TextRenderer.MeasureText(s, f, new Size(Math.Max(w, 10), int.MaxValue), TF).Height;
        return Math.Max(h, f.Height);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (IsHandleCreated && ClientSize.Width > 0) { DoLayout(); }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DoLayout();
    }

    void DoLayout()
    {
        if (ClientSize.Width <= 0) return;
        layoutWidth = ClientSize.Width;
        cardW = Math.Max(120, ClientSize.Width - sb.Width - 2 * M);
        lays = new Lay[cards.Count];
        tops = new int[cards.Count];
        int y = 0;
        for (int i = 0; i < cards.Count; i++)
        {
            tops[i] = y;
            lays[i] = LayoutCard(cards[i], cardW);
            y += lays[i].Height + CardGap;
        }
        totalH = y;
        UpdateScroll();
    }

    void UpdateScroll()
    {
        int view = Math.Max(1, ClientSize.Height);
        int total = totalH + 2 * M;
        if (total <= view)
        {
            sb.Value = 0;
            sb.Enabled = false;
            sb.Maximum = 0;
        }
        else
        {
            sb.Enabled = true;
            sb.Minimum = 0;
            sb.Maximum = total;
            sb.LargeChange = view;
            sb.SmallChange = 40;
            int max = Math.Max(0, sb.Maximum - sb.LargeChange + 1);
            if (sb.Value > max) sb.Value = max;
        }
    }

    void SetScroll(int v)
    {
        if (!sb.Enabled) { Invalidate(); return; }
        int max = Math.Max(0, sb.Maximum - sb.LargeChange + 1);
        sb.Value = Math.Clamp(v, 0, max);
        Invalidate();
    }

    Lay LayoutCard(CardModel c, int w)
    {
        var L = new Lay();
        int pad = Pad, inner = w - 2 * pad, y = pad;

        if (c.Header != null || c.Status != null)
        {
            int h = fSmallBold.Height + 2;
            L.HasHeader = true;
            L.Header = new Rectangle(pad, y, inner, h);
            y += h + Gap;
        }

        int th = MeasureH(Fix(c.Title), fBold, inner);
        L.Title = new Rectangle(pad, y, inner, th);
        y += th + Gap;

        if (!string.IsNullOrEmpty(c.Note))
        {
            int nh = MeasureH(Fix(c.Note), fSmall, inner);
            L.Note = new Rectangle(pad, y, inner, nh);
            y += nh + Gap;
        }

        if (c.ImagePath != null)
        {
            var sz = ImageSize(c.ImagePath);
            if (sz.Width > 0 && sz.Height > 0)
            {
                double sc = Math.Min(1.0, Math.Min((double)inner / sz.Width, (double)MaxImgH / sz.Height));
                int iw = Math.Max(1, (int)(sz.Width * sc)), ih = Math.Max(1, (int)(sz.Height * sc));
                L.Image = new Rectangle(pad, y, iw, ih);
                y += ih + Gap;
            }
        }
        else if (c.ImageMissing != null)
        {
            int mh = fSmall.Height + 2;
            L.Missing = new Rectangle(pad, y, inner, mh);
            y += mh + Gap;
        }

        int n = c.Answers.Count;
        L.Ans = new Rectangle[n];
        L.AnsText = new Rectangle[n];
        L.AnsCap = new Rectangle[n];
        L.AnsMark = new Rectangle[n];
        for (int k = 0; k < n; k++)
        {
            var a = c.Answers[k];
            int ap = AnsPad;
            int markW = a.ShowMark ? MarkSz + S(10) : 0;
            int tw = inner - 2 * ap - markW;
            int tH = MeasureH(Fix(a.Text), fText, tw);
            int capH = a.Caption != null ? fSmall.Height + 2 : 0;
            int h = Math.Max(tH + capH, a.ShowMark ? MarkSz : 0) + 2 * ap;
            L.Ans[k] = new Rectangle(pad, y, inner, h);
            L.AnsText[k] = new Rectangle(pad + ap + markW, y + ap, tw, tH);
            L.AnsCap[k] = new Rectangle(pad + ap + markW, y + ap + tH, tw, capH);
            L.AnsMark[k] = new Rectangle(pad + ap, y + (h - MarkSz) / 2, MarkSz, MarkSz);
            y += h + AnsGap;
        }
        if (n > 0) y -= AnsGap; else y -= Gap;
        L.Height = y + pad;
        return L;
    }

    // ---------- картинки ----------

    static Size ImageSize(string path)
    {
        lock (sizeCache)
        {
            if (sizeCache.TryGetValue(path, out var s)) return s;
            try
            {
                using var fs = File.OpenRead(path);
                using var img = Image.FromStream(fs, false, false);
                s = new Size(img.Width, img.Height);
            }
            catch { s = Size.Empty; }
            sizeCache[path] = s;
            return s;
        }
    }

    static Bitmap GetBitmap(string path)
    {
        lock (bmpCache)
        {
            if (bmpCache.TryGetValue(path, out var b)) return b;
            try
            {
                using var fs = File.OpenRead(path);
                using var img = Image.FromStream(fs);
                double sc = Math.Min(1.0, 1600.0 / Math.Max(img.Width, img.Height));
                var bmp = new Bitmap(Math.Max(1, (int)(img.Width * sc)), Math.Max(1, (int)(img.Height * sc)));
                using (var g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(img, 0, 0, bmp.Width, bmp.Height);
                }
                if (bmpCache.Count > 40) bmpCache.Clear();
                bmpCache[path] = bmp;
                return bmp;
            }
            catch { return null; }
        }
    }

    // ---------- рисование ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        if (layoutWidth != ClientSize.Width) DoLayout();
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int scroll = sb.Enabled ? sb.Value : 0;
        int view = ClientSize.Height;
        for (int i = 0; i < cards.Count; i++)
        {
            int top = M + tops[i] - scroll;
            if (top > view) break;
            if (top + lays[i].Height < 0) continue;
            DrawCard(g, i, M, top);
        }
    }

    static Rectangle Off(Rectangle r, int ox, int oy) => new Rectangle(r.X + ox, r.Y + oy, r.Width, r.Height);

    void DrawCard(Graphics g, int i, int ox, int oy)
    {
        var c = cards[i];
        var L = lays[i];

        if (c.Back != Color.Empty)
        {
            using var br = new SolidBrush(c.Back);
            using var path = UI.RoundRect(new Rectangle(ox, oy, cardW, L.Height), 8);
            g.FillPath(br, path);
        }

        if (L.HasHeader)
        {
            var r = Off(L.Header, ox, oy);
            if (c.Header != null) TextRenderer.DrawText(g, c.Header, fSmall, r, Color.Gray, TF);
            if (c.Status != null) TextRenderer.DrawText(g, c.Status, fSmallBold, r, c.StatusColor, TF | TextFormatFlags.Right);
        }

        TextRenderer.DrawText(g, Fix(c.Title), fBold, Off(L.Title, ox, oy), Color.Black, TF);
        if (!string.IsNullOrEmpty(c.Note))
            TextRenderer.DrawText(g, Fix(c.Note), fSmall, Off(L.Note, ox, oy), Color.Gray, TF);

        if (L.Image.Width > 0 && c.ImagePath != null)
        {
            var bmp = GetBitmap(c.ImagePath);
            var r = Off(L.Image, ox, oy);
            if (bmp != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(bmp, r);
            }
        }
        else if (c.ImageMissing != null && L.Missing.Width > 0)
        {
            TextRenderer.DrawText(g, c.ImageMissing, fSmall, Off(L.Missing, ox, oy), Color.Gray, TF);
        }

        for (int k = 0; k < c.Answers.Count; k++)
        {
            var a = c.Answers[k];
            using (var br = new SolidBrush(a.Back))
            using (var path = UI.RoundRect(Off(L.Ans[k], ox, oy), compact ? 5 : 7))
                g.FillPath(br, path);
            if (a.ShowMark) DrawMark(g, Off(L.AnsMark[k], ox, oy), a.Multi, a.Marked);
            TextRenderer.DrawText(g, Fix(a.Text), fText, Off(L.AnsText[k], ox, oy), Color.Black, TF);
            if (a.Caption != null)
                TextRenderer.DrawText(g, a.Caption, fSmall, Off(L.AnsCap[k], ox, oy), Color.DimGray, TF);
        }
    }

    static void DrawMark(Graphics g, Rectangle r, bool multi, bool marked)
    {
        if (!multi)
        {
            // белый круг, чёрная окантовка, при выборе чёрная точка
            g.FillEllipse(Brushes.White, r);
            using (var pen = new Pen(Color.Black, 2f))
                g.DrawEllipse(pen, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);
            if (marked)
            {
                int d = r.Width / 2;
                g.FillEllipse(Brushes.Black, r.X + (r.Width - d) / 2, r.Y + (r.Height - d) / 2, d, d);
            }
        }
        else
        {
            // квадратный чекбокс
            var col = marked ? UI.DarkGreen : Color.Black;
            using (var path = UI.RoundRect(r, 3))
            {
                using (var br = new SolidBrush(marked ? UI.DarkGreen : Color.White)) g.FillPath(br, path);
                using (var pen = new Pen(col, 2f)) g.DrawPath(pen, path);
            }
            if (marked)
            {
                using var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                g.DrawLines(pen, new[]
                {
                    new PointF(x + w * 0.22f, y + h * 0.53f),
                    new PointF(x + w * 0.42f, y + h * 0.74f),
                    new PointF(x + w * 0.78f, y + h * 0.28f)
                });
            }
        }
    }

    // ---------- мышь ----------

    (int card, int ans, bool img) HitTest(Point p)
    {
        if (cards.Count == 0) return (-1, -1, false);
        int scroll = sb.Enabled ? sb.Value : 0;
        int y = p.Y + scroll - M, x = p.X - M;
        for (int i = 0; i < cards.Count; i++)
        {
            if (y < tops[i]) break;
            if (y >= tops[i] + lays[i].Height) continue;
            var local = new Point(x, y - tops[i]);
            var L = lays[i];
            if (L.Image.Width > 0 && L.Image.Contains(local)) return (i, -1, true);
            for (int k = 0; k < L.Ans.Length; k++)
                if (L.Ans[k].Contains(local)) return (i, k, false);
            return (i, -1, false);
        }
        return (-1, -1, false);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var h = HitTest(e.Location);
        bool hand = h.img || (h.card >= 0 && h.ans >= 0 && cards[h.card].Answers[h.ans].Clickable);
        Cursor = hand ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        var h = HitTest(e.Location);
        if (h.card < 0) return;
        if (h.img) ImageClicked?.Invoke(cards[h.card].ImagePath);
        else if (h.ans >= 0 && cards[h.card].Answers[h.ans].Clickable) AnswerClicked?.Invoke(h.card, h.ans);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        // чтобы колесо мыши работало, если фокус не в поле ввода
        var form = FindForm();
        if (!Focused && !(form?.ActiveControl is TextBoxBase)) Focus();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollWheel(e.Delta);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.PageUp || keyData == Keys.PageDown ||
        base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Down: SetScroll(sb.Value + 60); break;
            case Keys.Up: SetScroll(sb.Value - 60); break;
            case Keys.PageDown: SetScroll(sb.Value + ClientSize.Height - 40); break;
            case Keys.PageUp: SetScroll(sb.Value - ClientSize.Height + 40); break;
        }
    }
}
