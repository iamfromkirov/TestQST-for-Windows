namespace QstQuiz;

public sealed class MainForm : Form
{
    readonly TestStorage storage = new();
    readonly ListView list;
    readonly Label empty;
    List<TestInfo> tests = new();

    public MainForm()
    {
        Text = "Тестирование";
        Font = UI.F();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = UI.AppIcon;
        ClientSize = new Size(620, 720);
        MinimumSize = new Size(480, 480);
        StartPosition = FormStartPosition.CenterScreen;

        // шапка с круглым значком «?»
        var help = new CircleButton("?");
        help.Click += (s, e) => { using var d = new HelpDialog(); d.ShowDialog(this); };
        var bar = UI.Bar("Тестирование", help, out _);

        // список тестов
        list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.None,
            MultiSelect = false,
            HideSelection = false,
            BorderStyle = BorderStyle.None,
            Font = UI.F(11.5f),
            SmallImageList = new ImageList { ImageSize = new Size(1, 38) }
        };
        list.Columns.Add("Тест", 400);
        list.Columns.Add("Вопросов", 110, HorizontalAlignment.Right);
        list.Resize += (s, e) => FitColumns();
        list.MouseUp += OnListMouseUp;

        empty = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.Gray,
            Padding = new Padding(40),
            Font = UI.F(11f),
            Text = "Добавленных тестов нет. Вы можете добавить файлы тестов .qst или .qsz. " +
                   "В настройках задаются режимы сдачи тестов, количество вопросов, порог сдачи и др."
        };

        var content = new Panel { Dock = DockStyle.Fill };
        content.Controls.Add(list);
        content.Controls.Add(empty);

        // нижний ряд: Настройки и + Добавить тест в одном стиле
        var btnSettings = UI.Btn("Настройки");
        btnSettings.Click += (s, e) => { using var d = new SettingsForm(); d.ShowDialog(this); };
        var btnAdd = UI.Btn("+ Добавить тест");
        btnAdd.Click += async (s, e) => await AddTestAsync();
        var bottom = UI.ButtonRow(btnSettings, btnAdd);

        Controls.Add(UI.Frame(bar, content, bottom, 54, 66));
        RefreshList();
    }

    void FitColumns()
    {
        int w = list.ClientSize.Width;
        list.Columns[1].Width = 110;
        list.Columns[0].Width = Math.Max(100, w - 110);
    }

    void RefreshList()
    {
        tests = storage.List();
        list.BeginUpdate();
        list.Items.Clear();
        foreach (var t in tests)
        {
            var it = new ListViewItem(t.Title) { Tag = t };
            it.SubItems.Add(t.Count.ToString());
            list.Items.Add(it);
        }
        list.EndUpdate();
        empty.Visible = tests.Count == 0;
        list.Visible = tests.Count > 0;
        FitColumns();
    }

    void Busy(bool busy)
    {
        UseWaitCursor = busy;
        foreach (Control c in Controls) c.Enabled = !busy;
    }

    // ---------- меню теста ----------

    void OnListMouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var hit = list.HitTest(e.Location);
        if (hit.Item?.Tag is not TestInfo t) return;
        hit.Item.Selected = true;
        OpenMenu(t);
        list.SelectedItems.Clear();
    }

    void OpenMenu(TestInfo t)
    {
        string action;
        using (var d = new ActionDialog(t.Title))
        {
            d.ShowDialog(this);
            action = d.Action;
        }
        switch (action)
        {
            case "review": RunReview(t); break;
            case "test": RunQuiz(t, Mode.Test, ""); break;
            case "exam":
                using (var d = new InputDialog("Экзамен", "Фамилия Имя сдающего", "", "Начать"))
                {
                    if (d.ShowDialog(this) == DialogResult.OK) RunQuiz(t, Mode.Exam, d.Value);
                }
                break;
            case "stats":
                using (var d = new StatsForm(t, storage)) d.ShowDialog(this);
                break;
            case "rename":
                using (var d = new InputDialog("Переименовать", "Название теста", t.Title, "Сохранить"))
                {
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        storage.Rename(t, d.Value);
                        RefreshList();
                    }
                }
                break;
            case "delete":
                if (UI.Confirm(this, $"Удалить тест «{t.Title}» вместе с картинками и статистикой?"))
                {
                    try { storage.Delete(t); }
                    catch (Exception ex) { UI.Error(this, "Не удалось удалить тест: " + ex.Message); }
                    RefreshList();
                }
                break;
        }
    }

    List<Question> LoadQuestions(TestInfo t)
    {
        try
        {
            var qs = QstParser.Parse(File.ReadAllBytes(t.QstFile)).Questions;
            if (qs.Count == 0) UI.Error(this, "В тесте нет вопросов");
            return qs;
        }
        catch (Exception ex)
        {
            UI.Error(this, "Не удалось открыть тест: " + ex.Message);
            return new List<Question>();
        }
    }

    void RunReview(TestInfo t)
    {
        var qs = LoadQuestions(t);
        if (qs.Count == 0) return;
        using var f = new ReviewForm(t, qs, storage);
        f.ShowDialog(this);
    }

    void RunQuiz(TestInfo t, Mode mode, string examName)
    {
        var qs = LoadQuestions(t);
        if (qs.Count == 0) return;
        var session = Session.Create(t, mode, qs, Prefs.Get(mode), examName);

        using (var qf = new QuizForm(session, storage))
            qf.ShowDialog(this);

        if (mode == Mode.Exam)
        {
            try
            {
                storage.AddExam(t, new ExamRecord
                {
                    Time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Name = examName,
                    Total = session.Items.Count,
                    Right = session.Right,
                    Passed = session.Passed
                });
            }
            catch (Exception)
            {
                UI.Error(this, "Не удалось записать результат экзамена");
            }
        }

        using var rf = new ResultForm(session, storage);
        rf.ShowDialog(this);
    }

    // ---------- добавление тестов ----------

    async Task AddTestAsync()
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Добавить тест",
            Filter = "Файлы тестов (*.qst;*.qsz)|*.qst;*.qsz|Все файлы (*.*)|*.*"
        };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        string path = ofd.FileName;

        Staged staged = null;
        try
        {
            Busy(true);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            string baseTitle = Path.GetFileNameWithoutExtension(path).Trim();

            if (ext == ".qst")
            {
                staged = await Task.Run(() => storage.StageQst(path, baseTitle));
            }
            else if (ext == ".qsz" || ext == ".zip")
            {
                var p = await Task.Run(() => storage.OpenZip(path, baseTitle));
                string chosen = p.Qsts[0];
                if (p.Qsts.Count > 1)
                {
                    Busy(false);
                    using var dlg = new ZipChoiceDialog(p.Qsts);
                    if (dlg.ShowDialog(this) != DialogResult.OK)
                    {
                        p.Dispose();
                        return;
                    }
                    chosen = dlg.Selected;
                    Busy(true);
                }
                staged = await Task.Run(() => storage.Extract(p, chosen));
            }
            else
            {
                throw new ImportException("Выберите файл .qst или .qsz");
            }

            Busy(false);
            CommitStaged(staged);
            staged = null;
        }
        catch (ImportException ex)
        {
            UI.Error(this, ex.Message);
        }
        catch (Exception ex)
        {
            UI.Error(this, "Ошибка при добавлении теста: " + ex.Message);
        }
        finally
        {
            if (staged != null) storage.Discard(staged);
            Busy(false);
            RefreshList();
        }
    }

    void CommitStaged(Staged st)
    {
        var existing = tests.FirstOrDefault(t => string.Equals(t.Title, st.Title, StringComparison.CurrentCultureIgnoreCase));
        if (existing == null)
        {
            storage.Commit(st, null, st.Title);
            return;
        }

        using var d = new ChoiceDialog("Тест уже есть",
            $"Тест «{existing.Title}» уже добавлен. Заменить его или добавить копию?",
            "Заменить", "Добавить копию", "Отмена");
        d.ShowDialog(this);
        switch (d.Index)
        {
            case 0:
                storage.Commit(st, existing.Id, st.Title);
                break;
            case 1:
                storage.Commit(st, null, UniqueTitle(st.Title));
                break;
            default:
                storage.Discard(st);
                break;
        }
    }

    string UniqueTitle(string baseTitle)
    {
        int n = 2;
        while (tests.Any(t => string.Equals(t.Title, $"{baseTitle} ({n})", StringComparison.CurrentCultureIgnoreCase))) n++;
        return $"{baseTitle} ({n})";
    }
}
