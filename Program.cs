using NewtonCardPrinting.Services;

namespace NewtonCardPrinting
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            AuthService.SeedDefaultKeys(); // ← seeds keys on first run only

            Application.Run(new MainForm());
        }
    }
}