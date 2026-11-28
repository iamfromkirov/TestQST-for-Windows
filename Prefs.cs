namespace QstQuiz;

/// <summary>Настройки режимов тестирования и экзамена (файл settings.ini в папке данных программы).</summary>
public static class Prefs
{
    static string FilePath => Path.Combine(TestStorage.AppDataDir, "settings.ini");

    static Dictionary<string, string> Load()
    {
        var d = new Dictionary<string, string>();
        try
        {
            if (File.Exists(FilePath))
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
        }
        catch { }
        return d;
    }

    public static ModeSettings Get(Mode m)
    {
        var d = Load();
        var def = m == Mode.Exam ? new ModeSettings(20, 2, true) : new ModeSettings(10, 2, true);
        int count = def.Count, wrong = def.Wrong;
        bool shuffle = def.Shuffle;
        if (d.TryGetValue(m + "_count", out var c) && int.TryParse(c, out var ci)) count = ci;
        if (d.TryGetValue(m + "_wrong", out var w) && int.TryParse(w, out var wi)) wrong = wi;
        if (d.TryGetValue(m + "_shuffle", out var s) && bool.TryParse(s, out var sb)) shuffle = sb;
        count = Math.Clamp(count / 5 * 5, 5, 50);
        wrong = Math.Clamp(wrong, 0, count);
        return new ModeSettings(count, wrong, shuffle);
    }

    public static void Set(Mode m, ModeSettings s)
    {
        var d = Load();
        d[m + "_count"] = s.Count.ToString();
        d[m + "_wrong"] = s.Wrong.ToString();
        d[m + "_shuffle"] = s.Shuffle.ToString();
        try
        {
            Directory.CreateDirectory(TestStorage.AppDataDir);
            File.WriteAllLines(FilePath, d.Select(kv => kv.Key + "=" + kv.Value));
        }
        catch { }
    }
}
