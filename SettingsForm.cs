namespace QstQuiz;

/// <summary>Настройки режимов тестирования и экзамена (сохраняются сразу при изменении).</summary>
public sealed class SettingsForm : Form
{
    public SettingsForm()
    {
        Text = "Настройки";
        Font = UI.F();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = UI.AppIcon;
        ClientSize = new Size(560, 600);
        MinimumSize = new Size(460, 560);
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;

        var back = UI.BarButton("Назад", Close);
        var bar = UI.Bar("Настройки", back, out _);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(14), Margin = Padding.Empty
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 230));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 230));
        body.Controls.Add(Section("Тестирование", Mode.Test), 0, 0);
        body.Controls.Add(Section("Экзамен", Mode.Exam), 0, 1);

        Controls.Add(UI.Frame(bar, body, null, 52));
    }

    static Control Section(string title, Mode mode)
    {
        var st = Prefs.Get(mode);
        var gb = new GroupBox { Text = title, Dock = DockStyle.Fill, Font = UI.F(11f, FontStyle.Bold), Padding = new Padding(10) };

        var tl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Font = UI.F(10f)
        };
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        var lblCount = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        var track = new TrackBar
        {
            Dock = DockStyle.Fill, Minimum = 1, Maximum = 10, TickFrequency = 1,
            LargeChange = 1, SmallChange = 1, Value = st.Count / 5
        };
        var lblWrong = new Label { Text = "Допустимо неправильных ответов:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        var wrong = new NumericUpDown { Minimum = 0, Maximum = st.Count, Value = st.Wrong, Width = 80, Anchor = AnchorStyles.Right };
        var shuffle = new CheckBox { Text = "Перемешивать ответы", Checked = st.Shuffle, Dock = DockStyle.Fill };

        bool loading = true;
        void Save()
        {
            if (loading) return;
            int count = track.Value * 5;
            wrong.Maximum = count;
            lblCount.Text = $"Количество вопросов: {count}";
            Prefs.Set(mode, new ModeSettings(count, (int)wrong.Value, shuffle.Checked));
        }
        track.ValueChanged += (s, e) => Save();
        wrong.ValueChanged += (s, e) => Save();
        shuffle.CheckedChanged += (s, e) => Save();
        lblCount.Text = $"Количество вопросов: {st.Count}";
        loading = false;

        tl.Controls.Add(lblCount, 0, 0); tl.SetColumnSpan(lblCount, 2);
        tl.Controls.Add(track, 0, 1); tl.SetColumnSpan(track, 2);
        tl.Controls.Add(lblWrong, 0, 2);
        tl.Controls.Add(wrong, 1, 2);
        tl.Controls.Add(shuffle, 0, 3); tl.SetColumnSpan(shuffle, 2);
        gb.Controls.Add(tl);
        return gb;
    }
}
