using System.Text;

namespace QstQuiz;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // нужны кодовые страницы windows-1251 и cp866
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
