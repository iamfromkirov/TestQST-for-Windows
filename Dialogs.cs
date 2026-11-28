namespace QstQuiz;

/// <summary>Базовое окно-диалог фиксированного размера.</summary>
public abstract class DialogBase : Form
{
    protected DialogBase(string title, int width, int height)
    {
        Text = title;
        Font = UI.F();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = UI.AppIcon;
        ClientSize = new Size(width, height);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
    }
}

/// <summary>Меню действий над тестом.</summary>
public sealed class ActionDialog : DialogBase
{
    public string Action;   // review, test, exam, stats, rename, delete

    public ActionDialog(string testTitle) : base("Выберите действие", 380, 0)
    {
        var items = new (string text, string key, Color? color)[]
        {
            ("Просмотр", "review", null),
            ("Тестирование", "test", null),
            ("Экзамен", "exam", null),
            ("Статистика", "stats", null),
            ("Переименовать", "rename", null),
            ("Удалить", "delete", UI.DarkRed),
            ("Закрыть", null, null),
        };

        var tl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = items.Length + 1,
            Padding = new Padding(14, 10, 14, 10)
        };
        tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        tl.Controls.Add(new Label
        {
            Text = testTitle,
            Dock = DockStyle.Fill,
            Font = UI.F(11.5f, FontStyle.Bold),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        Button closeBtn = null;
        for (int i = 0; i < items.Length; i++)
        {
            var it = items[i];
            var b = UI.Btn(it.text, it.color);
            b.Margin = new Padding(0, 4, 0, 4);
            string key = it.key;
            b.Click += (s, e) => { Action = key; DialogResult = DialogResult.OK; Close(); };
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            tl.Controls.Add(b, 0, i + 1);
            if (key == null) closeBtn = b;
        }
        CancelButton = closeBtn;
        ClientSize = new Size(380, 52 + 46 * items.Length + 20);
        Controls.Add(tl);
    }
}

/// <summary>Ввод текста (переименование теста, имя сдающего экзамен).</summary>
public sealed class InputDialog : DialogBase
{
    public string Value => box.Text.Trim();
    readonly TextBox box;

    public InputDialog(string title, string label, string initial, string okText) : base(title, 420, 140)
    {
        var lbl = new Label { Text = label, Left = 14, Top = 14, Width = 390, Height = 24 };
        box = new TextBox { Left = 14, Top = 42, Width = 390, Text = initial ?? "" };
        var ok = UI.Btn(okText);
        ok.Dock = DockStyle.None; ok.Left = 14; ok.Top = 84; ok.Width = 190; ok.Height = 40; ok.Margin = Padding.Empty;
        var cancel = UI.Btn("Отмена", Color.FromArgb(120, 120, 120));
        cancel.Dock = DockStyle.None; cancel.Left = 214; cancel.Top = 84; cancel.Width = 190; cancel.Height = 40; cancel.Margin = Padding.Empty;
        ok.Enabled = box.Text.Trim().Length > 0;
        box.TextChanged += (s, e) => ok.Enabled = box.Text.Trim().Length > 0;
        ok.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
        cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.AddRange(new Control[] { lbl, box, ok, cancel });
        Shown += (s, e) => { box.Focus(); box.SelectAll(); };
    }
}

/// <summary>Выбор одного qst из нескольких в архиве.</summary>
public sealed class ZipChoiceDialog : DialogBase
{
    public string Selected;
    readonly ListBox list;

    public ZipChoiceDialog(IEnumerable<string> names) : base("В архиве несколько тестов", 520, 360)
    {
        var lbl = new Label { Text = "Выберите файл теста для добавления:", Left = 14, Top = 12, Width = 490, Height = 24 };
        list = new ListBox { Left = 14, Top = 40, Width = 490, Height = 250, HorizontalScrollbar = true };
        foreach (var n in names) list.Items.Add(n);
        if (list.Items.Count > 0) list.SelectedIndex = 0;
        var ok = UI.Btn("Добавить");
        ok.Dock = DockStyle.None; ok.Left = 14; ok.Top = 302; ok.Width = 240; ok.Height = 42; ok.Margin = Padding.Empty;
        var cancel = UI.Btn("Отмена", Color.FromArgb(120, 120, 120));
        cancel.Dock = DockStyle.None; cancel.Left = 264; cancel.Top = 302; cancel.Width = 240; cancel.Height = 42; cancel.Margin = Padding.Empty;
        void Accept()
        {
            if (list.SelectedItem == null) return;
            Selected = (string)list.SelectedItem;
            DialogResult = DialogResult.OK;
            Close();
        }
        ok.Click += (s, e) => Accept();
        list.DoubleClick += (s, e) => Accept();
        cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.AddRange(new Control[] { lbl, list, ok, cancel });
    }
}

/// <summary>Сообщение с выбором из нескольких кнопок; Index — номер нажатой (−1 — окно закрыто).</summary>
public sealed class ChoiceDialog : DialogBase
{
    public int Index = -1;

    public ChoiceDialog(string title, string message, params string[] buttons) : base(title, 460, 150)
    {
        var lbl = new Label { Text = message, Left = 16, Top = 16, Width = 428, Height = 60 };
        Controls.Add(lbl);
        int w = (428 - 8 * (buttons.Length - 1)) / buttons.Length;
        for (int i = 0; i < buttons.Length; i++)
        {
            var b = UI.Btn(buttons[i], i == buttons.Length - 1 ? Color.FromArgb(120, 120, 120) : null, 10f);
            b.Dock = DockStyle.None; b.Margin = Padding.Empty;
            b.SetBounds(16 + i * (w + 8), 92, w, 42);
            int idx = i;
            b.Click += (s, e) => { Index = idx; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(b);
        }
    }
}

/// <summary>Справка по синтаксису qst.</summary>
public sealed class HelpDialog : DialogBase
{
    public HelpDialog() : base("Синтаксис файла qst", 560, 520)
    {
        var title = new Label
        {
            Text = "Синтаксис файла qst.",
            Left = 16, Top = 12, Width = 520, Height = 28,
            Font = UI.F(12f, FontStyle.Bold)
        };
        var sample = new TextBox
        {
            Left = 16, Top = 46, Width = 520, Height = 200,
            Multiline = true, ReadOnly = true, Font = new Font("Consolas", 10.5f),
            BackColor = UI.Neutral, BorderStyle = BorderStyle.FixedSingle, TabStop = false,
            Text = "?Вопрос1\r\n@img.jpg\r\n-неправильный ответ1\r\n-неправильный ответ2\r\n+правильный ответ3\r\n" +
                   "?вопрос2\r\n@img/img.png\r\n-неправильный ответ1\r\n+правильный ответ2\r\n+правильный ответ3"
        };
        var text = new Label
        {
            Left = 16, Top = 260, Width = 520, Height = 160,
            Text = "Файл qst упаковывается вместе с картинками в zip архив и переименовывается в qsz. " +
                   "Картинки только jpg или png либо рядом с файлом qst, либо в папке не ниже одного уровня. " +
                   "Из qsz обрабатывается только один файл qst." +
                   "   " +
                   "2026, @t2kirov"
        };
        var close = UI.Btn("Закрыть");
        close.Dock = DockStyle.None; close.Margin = Padding.Empty;
        close.SetBounds(16, 450, 520, 44);
        close.Click += (s, e) => Close();
        CancelButton = close;
        Controls.AddRange(new Control[] { title, sample, text, close });
        Shown += (s, e) => sample.Select(0, 0);
    }
}
