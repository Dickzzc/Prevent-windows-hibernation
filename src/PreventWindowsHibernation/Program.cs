namespace PreventWindowsHibernation;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, "PreventWindowsHibernation.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Prevent Windows Hibernation is already running.",
                "Prevent Windows Hibernation",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
