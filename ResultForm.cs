namespace QstQuiz;

/// <summary>
/// Результаты: для тестирования — статистика и список вопросов с ответами,
/// для экзамена — только число правильных ответов и «СДАЛ / НЕ СДАЛ».
/// </summary>
public sealed class ResultForm : Form
{
    public ResultForm(Session s, TestStorage storage)
    {
        bool isTest = s.Mode == Mode.Test;
        Text = isTest ? "Результаты тестирования" : "Результат экзамена";
        Font = UI.F();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = UI.AppIcon;
        ClientSize = new Size(900, 720);
        MinimumSize = new Size(500, 450);
        StartPosition = FormStartPosition.CenterParent;

        var bar = UI.Bar(Text, null, out _);
        var finish = UI.Btn("Завершить");
        finish.Click += (_, _) => Close();
        var bottom = UI.ButtonRow(finish);

        Control content = isTest ? BuildTest(s, storage) : BuildExam(s);
        Controls.Add(UI.Frame(bar, content, bottom, 52, 66));
        CancelButton = finish;
    }

    static Control BuildExam(Session s)
    {
        var tl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Margin = Padding.Empty };
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tl.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));   // имя
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));   // «Правильных ответов»
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));   // X из N
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));   // СДАЛ
        tl.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        Label L(string text, float size, FontStyle st, Color c) => new Label
        {
            Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            Font = UI.F(size, st), ForeColor = c, Margin = Padding.Empty
        };

        tl.Controls.Add(L(s.ExamName, 16f, FontStyle.Regular, Color.Black), 0, 1);
        tl.Controls.Add(L("Правильных ответов", 11f, FontStyle.Regular, Color.Gray), 0, 3);
        tl.Controls.Add(L($"{s.Right} из {s.Items.Count}", 36f, FontStyle.Regular, Color.Black), 0, 4);
        tl.Controls.Add(L(s.Passed ? "СДАЛ" : "НЕ СДАЛ", 30f, FontStyle.Bold, s.Passed ? UI.DarkGreen : UI.DarkRed), 0, 6);
        return tl;
    }

    static Control BuildTest(Session s, TestStorage storage)
    {
        int total = s.Items.Count, right = s.Right, wrong = s.Wrong;
        int unanswered = s.Items.Count(i => !i.Answered);

        // блок статистики
        var stats = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            Padding = new Padding(16, 10, 16, 6), Margin = Padding.Empty, BackColor = UI.CardBack
        };
        stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) stats.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        Label L(string text, Color c, bool bold = false) => new Label
        {
            Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = c, Font = UI.F(10.5f, bold ? FontStyle.Bold : FontStyle.Regular), Margin = Padding.Empty
        };
        stats.Controls.Add(L($"Правильно: {right} из {total}", UI.DarkGreen, true), 0, 0);
        stats.Controls.Add(L("Неправильно: " + wrong + (unanswered > 0 ? $" (без ответа: {unanswered})" : ""), UI.DarkRed), 0, 1);
        stats.Controls.Add(L($"Процент правильных: {(total == 0 ? 0 : right * 100 / total)}%", Color.Black), 0, 2);
        stats.Controls.Add(L(s.Passed ? "Тест пройден" : "Тест не пройден", s.Passed ? UI.DarkGreen : UI.DarkRed, true), 0, 3);

        // список вопросов с ответами
        var models = new List<CardModel>();
        for (int i = 0; i < s.Items.Count; i++)
        {
            var item = s.Items[i];
            var m = new CardModel
            {
                Header = $"Вопрос {i + 1}",
                Title = item.Q.Text,
                Status = !item.Answered ? "Нет ответа" : item.IsCorrect ? "Верно" : "Неверно",
                StatusColor = item.IsCorrect ? UI.DarkGreen : UI.DarkRed
            };
            m.ApplyImage(storage, s.Test, item.Q.Image);
            foreach (int idx in item.Order)
            {
                var a = item.Q.Answers[idx];
                bool sel = item.Selected.Contains(idx);
                Color back = a.Correct ? UI.Green : sel ? UI.Red : UI.Neutral;
                string prefix = a.Correct ? "✓ " : sel ? "✗ " : "";
                m.Answers.Add(new AnswerModel
                {
                    Text = prefix + a.Text, Back = back, Caption = sel ? "Ваш ответ" : null
                });
            }
            models.Add(m);
        }

        var cards = new CardList { Dock = DockStyle.Fill, BackColor = Color.White };
        cards.SetCards(models, true);
        cards.ImageClicked += path => { using var v = new ImageViewer(path); v.ShowDialog(); };

        var tl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 4 * 26 + 16));
        tl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tl.Controls.Add(stats, 0, 0);
        tl.Controls.Add(cards, 0, 1);
        return tl;
    }
}
