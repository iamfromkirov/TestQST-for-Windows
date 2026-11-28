using System.Text;

namespace QstQuiz;

/// <summary>
/// Формат qst:
///  ?  начало вопроса (текст может продолжаться на следующих строках)
///  +  правильный ответ
///  -  неправильный ответ
///  !  комментарий (игнорируется)
///  @  путь к картинке
/// Строки без маркера до первого "?" — заголовок теста (берётся первая).
/// </summary>
public static class QstParser
{
    /// <summary>UTF-8 (строго, с учётом BOM), иначе windows-1251.</summary>
    public static string Decode(byte[] bytes)
    {
        int start = 0;
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) start = 3;
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes, start, bytes.Length - start);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1251).GetString(bytes, start, bytes.Length - start);
        }
    }

    public static ParsedTest Parse(byte[] bytes) => ParseText(Decode(bytes));

    public static ParsedTest ParseText(string text)
    {
        string title = null;
        var questions = new List<Question>();

        StringBuilder qText = null;
        string qImage = null;
        var answers = new List<Answer>();
        bool inAnswers = false;

        void Flush()
        {
            string t = qText?.ToString().Trim() ?? "";
            if (qText != null && t.Length > 0 && answers.Count > 0 && answers.Any(a => a.Correct))
                questions.Add(new Question(t, qImage, new List<Answer>(answers)));
            qText = null;
            qImage = null;
            answers = new List<Answer>();
            inAnswers = false;
        }

        foreach (var raw in text.Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            switch (line[0])
            {
                case '?':
                    Flush();
                    qText = new StringBuilder(line.Substring(1).Trim());
                    break;
                case '!':
                    break;
                case '@':
                    if (qText != null) qImage = line.Substring(1).Trim();
                    break;
                case '+':
                case '-':
                    if (qText != null)
                    {
                        answers.Add(new Answer(line.Substring(1).Trim(), line[0] == '+'));
                        inAnswers = true;
                    }
                    break;
                default:
                    if (qText == null)
                    {
                        title ??= line;
                    }
                    else if (!inAnswers)
                    {
                        if (qText.Length > 0) qText.Append('\n');
                        qText.Append(line);
                    }
                    else
                    {
                        answers[^1].Text += " " + line;
                    }
                    break;
            }
        }
        Flush();
        return new ParsedTest(title, questions);
    }
}
