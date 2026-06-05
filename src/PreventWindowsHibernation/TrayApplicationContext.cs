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
