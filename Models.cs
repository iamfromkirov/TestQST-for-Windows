namespace QstQuiz;

public enum Mode { Review, Test, Exam }

public sealed class Answer
{
    public string Text;
    public bool Correct;
    public Answer(string text, bool correct) { Text = text; Correct = correct; }
}

public sealed class Question
{
    public string Text;
    public string Image;
    public List<Answer> Answers;
    public HashSet<int> CorrectIndices { get; }
    public bool Multi => CorrectIndices.Count > 1;

    public Question(string text, string image, List<Answer> answers)
    {
        Text = text;
        Image = image;
        Answers = answers;
        CorrectIndices = new HashSet<int>();
        for (int i = 0; i < answers.Count; i++)
            if (answers[i].Correct) CorrectIndices.Add(i);
    }
}

public sealed class ParsedTest
{
    public string Title;
    public List<Question> Questions;
    public ParsedTest(string title, List<Question> questions) { Title = title; Questions = questions; }
}

public sealed class TestInfo
{
    public string Id;
    public string Title;
    public int Count;
    public string Dir;
    public string QstFile => Path.Combine(Dir, "test.qst");
}

public sealed class ExamRecord
{
    public long Time;      // Unix-время в миллисекундах (UTC)
    public string Name;
    public int Total;
    public int Right;
    public bool Passed;

    public string DateText =>
        DateTimeOffset.FromUnixTimeMilliseconds(Time).ToLocalTime().ToString("dd.MM.yyyy HH:mm");
    public string ResultText => Passed ? "экзамен сдан" : "экзамен не сдан";
}

public sealed record ModeSettings(int Count, int Wrong, bool Shuffle);

/// <summary>Один вопрос в сессии. Selected — индексы ответов в исходном порядке вопроса.</summary>
public sealed class QuizItem
{
    public Question Q;
    public List<int> Order;
    public HashSet<int> Selected = new();
    public bool Answered;
    public bool IsCorrect => Answered && Selected.SetEquals(Q.CorrectIndices);
}

public sealed class Session
{
    public TestInfo Test;
    public Mode Mode;
    public List<QuizItem> Items;
    public int AllowedWrong;
    public string ExamName = "";
    public int Index;

    public int Right => Items.Count(i => i.IsCorrect);
    public int Wrong => Items.Count - Right;
    public bool Passed => Wrong <= AllowedWrong;

    /// <summary>Вопросы выбираются случайно, повторы допустимы.</summary>
    public static Session Create(TestInfo test, Mode mode, List<Question> qs, ModeSettings st, string examName)
    {
        var items = new List<QuizItem>();
        for (int n = 0; n < st.Count; n++)
        {
            var q = qs[Random.Shared.Next(qs.Count)];
            var order = Enumerable.Range(0, q.Answers.Count).ToList();
            if (st.Shuffle)
            {
                for (int i = order.Count - 1; i > 0; i--)
                {
                    int j = Random.Shared.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
            }
            items.Add(new QuizItem { Q = q, Order = order });
        }
        return new Session { Test = test, Mode = mode, Items = items, AllowedWrong = st.Wrong, ExamName = examName };
    }
}
