namespace Translator.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        Application.Run(new CeviriFormu(new Core.CeviriServisi(http)));
    }
}
