namespace QstQuiz;

/// <summary>Режим просмотра: лента вопросов, правильные ответы выделены, сверху поиск.</summary>
public sealed class ReviewForm : Form
{
    readonly List<Question> questions;
    readonly List<CardModel> models = new();
    readonly CardList cards;
    readonly TextBox search;
    readonly Label notFound;
    int found = -1;

    public ReviewForm(TestInfo test, List<Question> qs, TestStorage storage)
    {
        questions = qs;
        Text = test.Title;
        Font = UI.F();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = UI.AppIcon;
        ClientSize = new Size(900, 720);
        MinimumSize = new Size(500, 400);
        StartPosition = FormStartPosition.CenterParent;

        var back = UI.BarButton("Назад", Close);
        var bar = UI.Bar(test.Title, back, out _);

        // строка поиска с крестиком очистки справа
        search = new TextBox { Dock = DockStyle.Fill, Font = UI.F(11f), Margin = new Padding(0, 6, 0, 0) };
        notFound = new Label
        {
            Text = "Не найдено", ForeColor = UI.DarkRed, AutoSize = true, Visible = false,
            Anchor = AnchorStyles.Left, Margin = new Padding(8, 0, 8, 0)
        };
        var clear = new Label
        {
            Text = "✕", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.Gray, Cursor = Cursors.Hand, Font = UI.F(12f), Visible = false,
            Margin = Padding.Empty
        };
        clear.Click += (s, e) => { search.Clear(); search.Focus(); };

        var searchRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
            Padding = new Padding(8, 2, 4, 2), Margin = Padding.Empty
        };
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        searchRow.Controls.Add(search, 0, 0);
        searchRow.Controls.Add(notFound, 1, 0);
        searchRow.Controls.Add(clear, 2, 0);

        cards = new CardList { Dock = DockStyle.Fill, Compact = true, BackColor = Color.White };
        cards.ImageClicked += path => { using var v = new ImageViewer(path); v.ShowDialog(this); };

        // модели карточек (компактный вид)
        for (int i = 0; i < qs.Count; i++)
        {
            var q = qs[i];
            var m = new CardModel { Title = $"{i + 1}. {q.Text}" };
            m.ApplyImage(storage, test, q.Image);
            foreach (var a in q.Answers)
            {
                m.Answers.Add(new AnswerModel
                {
                    Text = a.Text,
                    Back = a.Correct ? UI.Green : UI.Neutral,
                    ShowMark = true,
                    Multi = q.Multi,
                    Marked = a.Correct
                });
            }
            models.Add(m);
        }
        cards.SetCards(models, true);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty, Padding = Padding.Empty
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(searchRow, 0, 0);
        body.Controls.Add(cards, 0, 1);

        Controls.Add(UI.Frame(bar, body, null, 52));

        search.TextChanged += (s, e) =>
        {
            clear.Visible = search.Text.Length > 0;
            DoSearch();
        };
        // колесо мыши, когда фокус в строке поиска
        search.MouseWheel += (s, e) => cards.ScrollWheel(e.Delta);
        Shown += (s, e) => search.Focus();
    }

    void DoSearch()
    {
        if (found >= 0 && found < models.Count) models[found].Back = UI.CardBack;
        found = -1;
        string q = search.Text.Trim();
        if (q.Length > 0)
        {
            // первый вопрос, в тексте которого или в ответах встречается строка
            for (int i = 0; i < questions.Count; i++)
            {
                var qu = questions[i];
                if (qu.Text.Contains(q, StringComparison.CurrentCultureIgnoreCase) ||
                    qu.Answers.Any(a => a.Text.Contains(q, StringComparison.CurrentCultureIgnoreCase)))
                {
                    found = i;
                    break;
                }
            }
        }
        if (found >= 0)
        {
            models[found].Back = UI.Highlight;
            cards.ScrollToCard(found);
        }
        notFound.Visible = q.Length > 0 && found < 0;
        cards.Invalidate();
    }
}
