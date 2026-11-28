namespace QstQuiz;

/// <summary>Список сдававших экзамен по тесту; очистка и экспорт в CSV через диалог сохранения.</summary>
public sealed class StatsForm : Form
{
    readonly TestInfo test;
    readonly TestStorage storage;
    readonly ListView list;
    readonly Label empty;
    List<ExamRecord> records = new();

    public StatsForm(TestInfo test, TestStorage storage)
    {
        this.test = test;
        this.storage = storage;

        Text = "Статистика: " + test.Title;
        Font = UI.F();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = UI.AppIcon;
        ClientSize = new Size(900, 640);
        MinimumSize = new Size(640, 420);
        StartPosition = FormStartPosition.CenterParent;

        var back = UI.BarButton("Назад", Close);
        var bar = UI.Bar("Статистика: " + test.Title, back, out _);

        list = new ListView
        {
            Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = true,
            BorderStyle = BorderStyle.None, MultiSelect = false, Font = UI.F(10.5f),
            HeaderStyle = ColumnHeaderStyle.Nonclickable
        };
        list.Columns.Add("Дата и время", 150);
        list.Columns.Add("Фамилия Имя", 280);
        list.Columns.Add("Вопросов", 90, HorizontalAlignment.Right);
        list.Columns.Add("Правильных", 100, HorizontalAlignment.Right);
        list.Columns.Add("Результат", 160);

        empty = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray,
            Font = UI.F(11f), Text = "Экзамен по этому тесту ещё никто не сдавал."
        };
        var content = new Panel { Dock = DockStyle.Fill };
        content.Controls.Add(list);
        content.Controls.Add(empty);

        var btnClear = UI.Btn("Очистить");
        btnClear.Click += (s, e) => ClearAll();
        var btnExport = UI.Btn("Экспорт");
        btnExport.Click += (s, e) => Export();

        Controls.Add(UI.Frame(bar, content, UI.ButtonRow(btnClear, btnExport), 52, 66));
        Load += (s, e) => Reload();
        list.Resize += (s, e) => FitColumns();
    }

    void FitColumns()
    {
        if (list.Columns.Count < 5) return;
        int fixedW = list.Columns[0].Width + list.Columns[2].Width + list.Columns[3].Width + list.Columns[4].Width;
        list.Columns[1].Width = Math.Max(150, list.ClientSize.Width - fixedW);
    }

    void Reload()
    {
        try { records = storage.ReadExams(test); }
        catch (Exception ex) { UI.Error(this, "Не удалось прочитать статистику: " + ex.Message); records = new(); }

        list.BeginUpdate();
        list.Items.Clear();
        foreach (var r in records)
        {
            var it = new ListViewItem(r.DateText) { UseItemStyleForSubItems = false };
            it.SubItems.Add(r.Name);
            it.SubItems.Add(r.Total.ToString());
            it.SubItems.Add(r.Right.ToString());
            var res = it.SubItems.Add(r.ResultText);
            res.ForeColor = r.Passed ? UI.DarkGreen : UI.DarkRed;
            res.Font = UI.F(10.5f, FontStyle.Bold);
            list.Items.Add(it);
        }
        list.EndUpdate();
        empty.Visible = records.Count == 0;
        list.Visible = records.Count > 0;
        FitColumns();
    }

    void ClearAll()
    {
        if (records.Count == 0) return;
        if (!UI.Confirm(this, "Очистить список?\nВся статистика сдачи экзамена по этому тесту будет удалена.")) return;
        try { storage.ClearExams(test); }
        catch (Exception ex) { UI.Error(this, "Не удалось очистить статистику: " + ex.Message); }
        Reload();
    }

    void Export()
    {
        if (records.Count == 0) return;
        using var sfd = new SaveFileDialog
        {
            Title = "Экспорт статистики",
            Filter = "CSV-файл (*.csv)|*.csv",
            DefaultExt = "csv",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = TestStorage.DefaultCsvName(test)
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            storage.ExportCsv(sfd.FileName, records);
            UI.Info(this, "Статистика сохранена:\n" + sfd.FileName);
        }
        catch (Exception ex)
        {
            UI.Error(this, "Не удалось сохранить файл: " + ex.Message);
        }
    }
}
