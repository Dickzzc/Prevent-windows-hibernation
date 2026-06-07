using System.Diagnostics;

namespace PreventWindowsHibernation;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon notifyIcon;
    private readonly ToolStripMenuItem pauseItem;
    private readonly ToolStripMenuItem startupItem;
    private readonly KeepAwakeService keepAwakeService;
    private AppSettings settings;
    private SettingsForm? settingsForm;

    public TrayApplicationContext()
    {
        settings = SettingsStore.Load();
        settings.StartWithWindows = StartupManager.IsEnabled();

        keepAwakeService = new KeepAwakeService(settings);
        keepAwakeService.StatusChanged += (_, args) => UpdateTrayText(args);

        pauseItem = new ToolStripMenuItem("Pause protection", null, (_, _) => ToggleEnabled());
        startupItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleStartup());

        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings...", null, (_, _) => ShowSettings());
        menu.Items.Add(pauseItem);
        menu.Items.Add("Run keep-awake now", null, (_, _) => keepAwakeService.TriggerNow());
        menu.Items.Add(startupItem);
        menu.Items.Add("Stock Research Lab", null, (_, _) => OpenStockResearchLab());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApplication());

        notifyIcon = new NotifyIcon
        {
            Text = "Prevent Windows Hibernation",
            Icon = SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        notifyIcon.DoubleClick += (_, _) => ShowSettings();

        keepAwakeService.Start();

        UpdateMenuState();

        if (!settings.HasCompletedInitialSetup || !settings.Enabled)
        {
            ShowSettings();
            notifyIcon.ShowBalloonTip(
                3000,
                "Prevent Windows Hibernation",
                "Choose an idle time and save settings to enable protection.",
                ToolTipIcon.Info);
        }
    }

    private void ShowSettings()
    {
        if (settingsForm is { IsDisposed: false })
        {
            settingsForm.Activate();
            return;
        }

        settingsForm = new SettingsForm(settings);
        settingsForm.SettingsSaved += (_, savedSettings) =>
        {
            settings = savedSettings;
            StartupManager.SetEnabled(settings.StartWithWindows);
            SettingsStore.Save(settings);
            keepAwakeService.UpdateSettings(settings);
            UpdateMenuState();
        };
        settingsForm.Show();
        settingsForm.Activate();
    }

    private void ToggleEnabled()
    {
        if (!settings.HasCompletedInitialSetup)
        {
            ShowSettings();
            return;
        }

        settings.Enabled = !settings.Enabled;
        SettingsStore.Save(settings);
        keepAwakeService.UpdateSettings(settings);
        UpdateMenuState();
    }

    private void ToggleStartup()
    {
        settings.StartWithWindows = !settings.StartWithWindows;
        StartupManager.SetEnabled(settings.StartWithWindows);
        SettingsStore.Save(settings);
        UpdateMenuState();
    }

    private void UpdateMenuState()
    {
        pauseItem.Text = settings.Enabled ? "Pause protection" : "Resume protection";
        startupItem.Checked = StartupManager.IsEnabled();
    }

    private void UpdateTrayText(KeepAwakeStatusEventArgs args)
    {
        var status = settings.Enabled ? "Enabled" : "Paused";
        var idle = $"{(int)args.IdleTime.TotalMinutes:D2}:{args.IdleTime.Seconds:D2}";
        notifyIcon.Text = $"Prevent Windows Hibernation - {status}, idle {idle}";
    }

    private static void OpenStockResearchLab()
    {
        var target = FindStockResearchLabTarget();
        if (target is null)
        {
            MessageBox.Show(
                "Stock Research Lab files were not found. Run the GitHub Actions workflow or open the repository documentation.",
                "Stock Research Lab",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        Process.Start(new ProcessStartInfo(target)
        {
            UseShellExecute = true
        });
    }

    private static string? FindStockResearchLabTarget()
    {
        foreach (var root in CandidateRoots())
        {
            var report = Path.Combine(root, "artifacts", "stock_lab", "report.md");
            if (File.Exists(report))
            {
                return report;
            }

            var readme = Path.Combine(root, "stock_lab", "README.md");
            if (File.Exists(readme))
            {
                return readme;
            }
        }

        return null;
    }

    private static IEnumerable<string> CandidateRoots()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; current is not null && i < 8; i++)
        {
            yield return current.FullName;
            current = current.Parent;
        }
    }

    private void ExitApplication()
    {
        keepAwakeService.Dispose();
        notifyIcon.Visible = false;
        notifyIcon.Dispose();
        settingsForm?.Close();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            keepAwakeService.Dispose();
            notifyIcon.Dispose();
            settingsForm?.Dispose();
        }

        base.Dispose(disposing);
    }
}
