namespace QstQuiz;

/// <summary>Режимы «Тестирование» и «Экзамен».</summary>
public sealed class QuizForm : Form
{
    readonly Session s;
    readonly TestStorage storage;
    readonly CardList card;
    readonly Label lblTitle;
    readonly ProgressBar progress;
    readonly Button btnMain;
    readonly Label lblAccepted;
    readonly bool isTest;
    bool finished;
    int shownIndex = -1;

    public QuizForm(Session session, TestStorage storage)
    {
        s = session;
        this.storage = storage;
        isTest = s.Mode == Mode.Test;

        Text = (isTest ? "Тестирование: " : "Экзамен: ") + s.Test.Title;
        Font = UI.F();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = UI.AppIcon;
        ClientSize = new Size(900, 720);
        MinimumSize = new Size(500, 450);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;

        var finish = UI.BarButton("Завершить", () => { if (ConfirmFinish()) Finish(); });
        var bar = UI.Bar("", finish, out lblTitle);

        progress = new ProgressBar { Dock = DockStyle.Top, Height = 6, Style = ProgressBarStyle.Continuous, Maximum = s.Items.Count };

        card = new CardList { Dock = DockStyle.Fill, BackColor = Color.White };
        card.AnswerClicked += (c, a) => OnAnswerClicked(a);
        card.ImageClicked += path => { using var v = new ImageViewer(path); v.ShowDialog(this); };

        var content = new Panel { Dock = DockStyle.Fill };
        content.Controls.Add(card);
        content.Controls.Add(progress);

        lblAccepted = new Label
        {
            Text = "Ответ принят", ForeColor = UI.DarkGreen, Font = UI.F(11f, FontStyle.Bold),
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Visible = false
        };
        btnMain = UI.Btn("Ответить");
        btnMain.Click += (_, _) => OnMainClick();

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            Padding = new Padding(10, 6, 10, 6), Margin = Padding.Empty
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bottom.Controls.Add(lblAccepted, 0, 0);
        bottom.Controls.Add(btnMain, 1, 0);

        Controls.Add(UI.Frame(bar, content, bottom, 52, 66));
        RefreshUi();

        FormClosing += (_, e) =>
        {
            if (finished) return;
            if (e.CloseReason == CloseReason.UserClosing && !ConfirmFinish()) e.Cancel = true;
            else finished = true;
        };
        KeyDown += OnKey;
    }

    bool ConfirmFinish() =>
        UI.Confirm(this, "Завершить досрочно?\nНеотвеченные вопросы будут считаться неправильными.");

    void Finish()
    {
        finished = true;
        Close();
    }

    QuizItem Current => s.Items[s.Index];

    void RefreshUi()
    {
        var item = Current;
        lblTitle.Text = $"Вопрос {s.Index + 1} из {s.Items.Count}";
        progress.Value = Math.Min(progress.Maximum, s.Index + (item.Answered ? 1 : 0));

        card.SetCards(new[] { BuildModel(item) }, shownIndex != s.Index);
        shownIndex = s.Index;

        if (!item.Answered)
        {
            btnMain.Text = "Ответить";
            btnMain.Enabled = item.Selected.Count > 0;
            lblAccepted.Visible = false;
        }
        else
        {
            btnMain.Text = s.Index == s.Items.Count - 1 ? "Результаты" : "Далее";
            btnMain.Enabled = true;
            lblAccepted.Visible = !isTest;
        }
    }

    CardModel BuildModel(QuizItem item)
    {
        var q = item.Q;
        var m = new CardModel
        {
            Title = q.Text,
            Back = Color.Empty,
            Note = q.Multi ? "Выберите все правильные варианты" : null
        };
        m.ApplyImage(storage, s.Test, q.Image);
        foreach (int idx in item.Order)
        {
            var a = q.Answers[idx];
            bool sel = item.Selected.Contains(idx);
            Color back = UI.Neutral;
            if (isTest && item.Answered)
            {
                if (a.Correct) back = UI.Green;
                else if (sel) back = UI.Red;
            }
            m.Answers.Add(new AnswerModel
            {
                Text = a.Text, Back = back, ShowMark = true, Multi = q.Multi,
                Marked = sel, Clickable = !item.Answered
            });
        }
        return m;
    }

    void OnAnswerClicked(int shownAnswer)
    {
        var item = Current;
        if (item.Answered) return;
        int idx = item.Order[shownAnswer];
        if (item.Q.Multi)
        {
            if (!item.Selected.Remove(idx)) item.Selected.Add(idx);
        }
        else
        {
            item.Selected.Clear();
            item.Selected.Add(idx);
        }
        RefreshUi();
    }

    void OnMainClick()
    {
        var item = Current;
        if (!item.Answered)
        {
            if (item.Selected.Count == 0) return;
            item.Answered = true;
            RefreshUi();
        }
        else if (s.Index < s.Items.Count - 1)
        {
            s.Index++;
            RefreshUi();
        }
        else
        {
            Finish();
        }
        card.Focus();
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            if (btnMain.Enabled) btnMain.PerformClick();
            e.Handled = e.SuppressKeyPress = true;
            return;
        }
        // цифры 1–9 выбирают ответ по порядку
        int n = -1;
        if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9) n = e.KeyCode - Keys.D1;
        else if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad9) n = e.KeyCode - Keys.NumPad1;
        if (n >= 0 && n < Current.Order.Count && !Current.Answered)
        {
            OnAnswerClicked(n);
            e.Handled = e.SuppressKeyPress = true;
        }
    }
}
