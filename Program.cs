using System;
using System.Windows.Forms;

namespace WackytownLauncher;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            Application.Run(new LauncherForm());
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Launcher error: {ex.Message}",
                "Wackytown Launcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
