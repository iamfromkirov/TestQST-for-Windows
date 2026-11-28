using System.IO.Compression;
using System.Text;

namespace QstQuiz;

public class ImportException : Exception
{
    public ImportException(string message) : base(message) { }
}

/// <summary>Тест, подготовленный во временной папке, но ещё не добавленный в список.</summary>
public sealed class Staged
{
    public string Dir;
    public string Title;
    public int Count;
}

public sealed class ZipItem
{
    public string Name;
    public ZipArchiveEntry Entry;
}

/// <summary>Открытый архив qsz.</summary>
public sealed class PendingZip : IDisposable
{
    public ZipArchive Zip;
    public List<ZipItem> Items;
    public List<string> Qsts;
    public string BaseTitle;
    public void Dispose() { try { Zip?.Dispose(); } catch { } }
}

public sealed class TestStorage
{
    public static readonly string AppDataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QstQuiz");

    readonly string root = Path.Combine(AppDataDir, "tests");

    const long MaxQst = 20L * 1024 * 1024;
    const long MaxZipFile = 200L * 1024 * 1024;
    const long MaxUnpacked = 200L * 1024 * 1024;
    const long MaxImage = 10L * 1024 * 1024;
    static readonly HashSet<string> ImageExt = new() { "jpg", "jpeg", "png" };
    static readonly char[] InvalidNameChars = Path.GetInvalidFileNameChars();

    public TestStorage()
    {
        Directory.CreateDirectory(root);
        // остатки прерванных импортов
        foreach (var d in Directory.GetDirectories(root, ".tmp_*"))
        {
            try { Directory.Delete(d, true); } catch { }
        }
    }

    // ---------- список ----------

    public List<TestInfo> List()
    {
        var res = new List<TestInfo>();
        foreach (var d in Directory.GetDirectories(root))
        {
            if (Path.GetFileName(d).StartsWith(".")) continue;
            var info = ReadInfo(d);
            if (info != null) res.Add(info);
        }
        return res.OrderBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    TestInfo ReadInfo(string dir)
    {
        string meta = Path.Combine(dir, "meta.txt");
        if (!File.Exists(meta) || !File.Exists(Path.Combine(dir, "test.qst"))) return null;
        var lines = File.ReadAllLines(meta, Encoding.UTF8);
        if (lines.Length < 2) return null;
        int.TryParse(lines[1], out int count);
        return new TestInfo { Id = Path.GetFileName(dir), Title = lines[0], Count = count, Dir = dir };
    }

    static void WriteMeta(string dir, string title, int count) =>
        File.WriteAllText(Path.Combine(dir, "meta.txt"), title + "\n" + count + "\n", new UTF8Encoding(false));

    public void Delete(TestInfo t) => Directory.Delete(t.Dir, true);

    public void Rename(TestInfo t, string newTitle) => WriteMeta(t.Dir, newTitle.Trim(), t.Count);

    // ---------- импорт qst ----------

    public Staged StageQst(string path, string baseTitle)
    {
        var fi = new FileInfo(path);
        if (fi.Length > MaxQst) throw new ImportException("Файл слишком большой");
        return FinishStage(NewStageDir(), File.ReadAllBytes(path), baseTitle);
    }

    string NewStageDir()
    {
        string dir = Path.Combine(root, ".tmp_" + DateTime.UtcNow.Ticks);
        Directory.CreateDirectory(dir);
        return dir;
    }

    Staged FinishStage(string dir, byte[] qstBytes, string baseTitle)
    {
        var parsed = QstParser.Parse(qstBytes);
        if (parsed.Questions.Count == 0)
        {
            try { Directory.Delete(dir, true); } catch { }
            throw new ImportException("В файле не найдено ни одного вопроса");
        }
        File.WriteAllBytes(Path.Combine(dir, "test.qst"), qstBytes);
        // Заголовок из файла слишком общий («Тест»), поэтому предпочитаем имя файла
        string title = !string.IsNullOrWhiteSpace(baseTitle) ? baseTitle : (parsed.Title ?? "Тест");
        WriteMeta(dir, title, parsed.Questions.Count);
        return new Staged { Dir = dir, Title = title, Count = parsed.Questions.Count };
    }

    // ---------- импорт qsz ----------

    public PendingZip OpenZip(string path, string baseTitle)
    {
        if (new FileInfo(path).Length > MaxZipFile) throw new ImportException("Файл слишком большой");

        ZipArchive zip;
        try
        {
            // Latin1 сохраняет байты имён без потерь, кодировку определяем сами (FixName)
            zip = ZipFile.Open(path, ZipArchiveMode.Read, Encoding.Latin1);
        }
        catch (Exception)
        {
            throw new ImportException("Не удалось открыть архив");
        }

        var items = new List<ZipItem>();
        foreach (var e in zip.Entries)
        {
            if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) continue; // каталог
            items.Add(new ZipItem { Name = FixName(e.FullName).Replace('\\', '/'), Entry = e });
        }

        var qsts = items.Select(i => i.Name).Where(n =>
            n.EndsWith(".qst", StringComparison.OrdinalIgnoreCase) &&
            !n.StartsWith("__MACOSX/") &&
            !n.Substring(n.LastIndexOf('/') + 1).StartsWith("._")).ToList();

        var pending = new PendingZip { Zip = zip, Items = items, Qsts = qsts, BaseTitle = baseTitle };
        if (qsts.Count == 0)
        {
            pending.Dispose();
            throw new ImportException("В архиве нет файлов .qst");
        }
        return pending;
    }

    /// <summary>Имена в zip: UTF-8, иначе cp866 (так пишет Windows).</summary>
    static string FixName(string n)
    {
        if (n.Any(c => c > 255)) return n; // уже корректный UTF-8
        byte[] bytes = Encoding.Latin1.GetBytes(n);
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(866).GetString(bytes);
        }
    }

    /// <summary>
    /// Копирует выбранный qst и картинки jpg/png, лежащие рядом с ним
    /// или в его подпапках первого уровня. Остальное пропускается.
    /// Архив закрывается в любом случае.
    /// </summary>
    public Staged Extract(PendingZip p, string qstName)
    {
        string dir = NewStageDir();
        try
        {
            var qstItem = p.Items.First(i => i.Name == qstName);
            if (qstItem.Entry.Length > MaxQst) throw new ImportException("Файл qst слишком большой");
            byte[] qstBytes;
            using (var s = qstItem.Entry.Open()) qstBytes = ReadAll(s, MaxQst);

            int slash = qstName.LastIndexOf('/');
            string prefix = slash < 0 ? "" : qstName.Substring(0, slash + 1);
            string dirCanon = Path.GetFullPath(dir) + Path.DirectorySeparatorChar;
            long remaining = MaxUnpacked;

            foreach (var item in p.Items)
            {
                if (ReferenceEquals(item, qstItem)) continue;
                if (!item.Name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string rel = item.Name.Substring(prefix.Length);
                var parts = rel.Split('/');
                if (parts.Length > 2) continue; // второй уровень и глубже пропускаем
                if (parts.Any(x => x.Length == 0 || x == "." || x == ".." || x.IndexOfAny(InvalidNameChars) >= 0)) continue;
                string ext = Path.GetExtension(rel).TrimStart('.').ToLowerInvariant();
                if (!ImageExt.Contains(ext)) continue;
                if (item.Entry.Length > MaxImage) continue;

                string outPath = Path.GetFullPath(Path.Combine(dir, rel.Replace('/', Path.DirectorySeparatorChar)));
                if (!outPath.StartsWith(dirCanon, StringComparison.OrdinalIgnoreCase)) continue; // защита от Zip Slip
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                long written;
                using (var inp = item.Entry.Open())
                using (var outp = File.Create(outPath))
                    written = CopyLimited(inp, outp, Math.Min(MaxImage, remaining));
                remaining -= written;
            }
            return FinishStage(dir, qstBytes, p.BaseTitle);
        }
        catch
        {
            try { Directory.Delete(dir, true); } catch { }
            throw;
        }
        finally
        {
            p.Dispose();
        }
    }

    // ---------- добавление в список ----------

    /// <summary>Переносит подготовленный тест в хранилище. replaceId — тест, который нужно заменить.</summary>
    public TestInfo Commit(Staged st, string replaceId, string title)
    {
        if (replaceId != null)
        {
            string old = Path.Combine(root, replaceId);
            if (Directory.Exists(old)) Directory.Delete(old, true);
        }
        string id = "t" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        while (Directory.Exists(Path.Combine(root, id))) id += "x";
        string target = Path.Combine(root, id);
        WriteMeta(st.Dir, title, st.Count);
        try
        {
            Directory.Move(st.Dir, target);
        }
        catch (Exception)
        {
            try { Directory.Delete(st.Dir, true); } catch { }
            throw new ImportException("Не удалось сохранить тест");
        }
        return new TestInfo { Id = id, Title = title, Count = st.Count, Dir = target };
    }

    public void Discard(Staged st)
    {
        try { Directory.Delete(st.Dir, true); } catch { }
    }

    // ---------- картинки ----------

    /// <summary>Ищет файл по ссылке из qst: относительно папки теста, без учёта регистра, с запасным поиском по имени.</summary>
    public string ResolveImage(TestInfo t, string reference)
    {
        var parts = reference.Replace('\\', '/').Trim().Split('/')
            .Where(p => p.Length > 0 && p != "." && p != "..").ToList();
        if (parts.Count == 0) return null;

        string cur = t.Dir;
        foreach (var p in parts)
        {
            if (cur == null) break;
            cur = Directory.EnumerateFileSystemEntries(cur)
                .FirstOrDefault(f => string.Equals(Path.GetFileName(f), p, StringComparison.OrdinalIgnoreCase));
        }
        if (cur != null && File.Exists(cur)) return cur;

        string name = parts[^1];
        return Directory.EnumerateFiles(t.Dir, "*", SearchOption.AllDirectories)
            .FirstOrDefault(f => string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase));
    }

    // ---------- статистика экзаменов ----------

    static string ExamFile(TestInfo t) => Path.Combine(t.Dir, "exams.txt");

    public void AddExam(TestInfo t, ExamRecord r)
    {
        string name = System.Text.RegularExpressions.Regex.Replace(r.Name ?? "", @"[\t\r\n]+", " ").Trim();
        File.AppendAllText(ExamFile(t),
            $"{r.Time}\t{r.Total}\t{r.Right}\t{(r.Passed ? 1 : 0)}\t{name}\n", new UTF8Encoding(false));
    }

    /// <summary>Записи экзаменов, новые сверху.</summary>
    public List<ExamRecord> ReadExams(TestInfo t)
    {
        string f = ExamFile(t);
        var res = new List<ExamRecord>();
        if (!File.Exists(f)) return res;
        foreach (var line in File.ReadAllLines(f, Encoding.UTF8))
        {
            var p = line.Split('\t', 5);
            if (p.Length < 5) continue;
            if (!long.TryParse(p[0], out long time) || !int.TryParse(p[1], out int total) ||
                !int.TryParse(p[2], out int right)) continue;
            res.Add(new ExamRecord { Time = time, Total = total, Right = right, Passed = p[3] == "1", Name = p[4] });
        }
        return res.OrderByDescending(r => r.Time).ToList();
    }

    public void ClearExams(TestInfo t)
    {
        string f = ExamFile(t);
        if (File.Exists(f)) File.Delete(f);
    }

    /// <summary>Имя файла по умолчанию: «имя теста-DDMMYYYY-HHMM.csv».</summary>
    public static string DefaultCsvName(TestInfo t)
    {
        string safe = System.Text.RegularExpressions.Regex.Replace(t.Title, @"[\\/:*?""<>|\r\n\t]", "_").Trim();
        if (safe.Length == 0) safe = "test";
        return $"{safe}-{DateTime.Now:ddMMyyyy-HHmm}.csv";
    }

    /// <summary>CSV с разделителем «;», UTF-8 с BOM (чтобы Excel правильно показал кириллицу).</summary>
    public void ExportCsv(string path, List<ExamRecord> records)
    {
        var sb = new StringBuilder();
        sb.Append("Дата и время;Фамилия Имя;Количество вопросов;Правильных ответов;Результат\r\n");
        foreach (var r in records.OrderBy(x => x.Time))
        {
            sb.Append(CsvCell(r.DateText)).Append(';')
              .Append(CsvCell(r.Name)).Append(';')
              .Append(r.Total).Append(';')
              .Append(r.Right).Append(';')
              .Append(r.ResultText).Append("\r\n");
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    static string CsvCell(string s)
    {
        s ??= "";
        // защита от формул в Excel
        if (s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s;
        if (s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0)
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }

    // ---------- утилиты ----------

    static byte[] ReadAll(Stream input, long limit)
    {
        using var ms = new MemoryStream();
        CopyLimited(input, ms, limit);
        return ms.ToArray();
    }

    static long CopyLimited(Stream input, Stream output, long limit)
    {
        var buf = new byte[64 * 1024];
        long total = 0;
        int n;
        while ((n = input.Read(buf, 0, buf.Length)) > 0)
        {
            total += n;
            if (total > limit) throw new ImportException("Файл слишком большой");
            output.Write(buf, 0, n);
        }
        return total;
    }
}
