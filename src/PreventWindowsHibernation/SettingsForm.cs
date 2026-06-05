namespace PreventWindowsHibernation;

internal sealed class SettingsForm : Form
{
    private readonly NumericUpDown idleMinutesInput;
    private readonly ComboBox methodInput;
    private readonly ComboBox simulatedKeyInput;
    private readonly CheckBox enabledInput;
    private readonly CheckBox startupInput;
    private readonly Label simulatedKeyLabel;

    public SettingsForm(AppSettings settings)
    {
        Text = "Prevent Windows Hibernation Settings";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 260);

        var title = new Label
        {
            Text = "Prevent Windows Hibernation",
            Font = new Font(Font.FontFamily, 12, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 18)
        };

        var idleLabel = new Label
        {
            Text = "Idle trigger time (minutes)",
            AutoSize = true,
            Location = new Point(22, 62)
        };

        idleMinutesInput = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 240,
            Value = Math.Clamp(settings.IdleMinutes, 1, 240),
            Location = new Point(220, 58),
            Width = 160
        };

        var methodLabel = new Label
        {
            Text = "Keep-awake method",
            AutoSize = true,
            Location = new Point(22, 98)
        };

        methodInput = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(220, 94),
            Width = 160
        };
        methodInput.Items.Add(new ComboBoxItem("Windows wake API", KeepAwakeMethod.WindowsApi));
        methodInput.Items.Add(new ComboBoxItem("Simulated key press", KeepAwakeMethod.SimulatedKey));
        methodInput.SelectedIndex = settings.Method == KeepAwakeMethod.SimulatedKey ? 1 : 0;
        methodInput.SelectedIndexChanged += (_, _) => UpdateSimulatedKeyState();

        simulatedKeyLabel = new Label
        {
            Text = "Simulated key",
            AutoSize = true,
            Location = new Point(22, 134)
        };

        simulatedKeyInput = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(220, 130),
            Width = 160
        };
        foreach (var key in NativeMethods.VirtualKeys.Keys)
        {
            simulatedKeyInput.Items.Add(key);
        }
        simulatedKeyInput.SelectedItem = NativeMethods.VirtualKeys.ContainsKey(settings.SimulatedKey)
            ? settings.SimulatedKey
            : "F15";

        enabledInput = new CheckBox
        {
            Text = "Enable protection",
            Checked = settings.Enabled,
            AutoSize = true,
            Location = new Point(22, 170)
        };

        startupInput = new CheckBox
        {
            Text = "Start with Windows for current user",
            Checked = settings.StartWithWindows,
            AutoSize = true,
            Location = new Point(180, 170)
        };

        var saveButton = new Button
        {
            Text = "Save",
            DialogResult = DialogResult.OK,
            Location = new Point(220, 214),
            Width = 86
        };
        saveButton.Click += (_, _) => SaveSettings();

        var cancelButton = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(314, 214),
            Width = 86
        };

        Controls.AddRange(new Control[]
        {
            title,
            idleLabel,
            idleMinutesInput,
            methodLabel,
            methodInput,
            simulatedKeyLabel,
            simulatedKeyInput,
            enabledInput,
            startupInput,
            saveButton,
            cancelButton
        });

        AcceptButton = saveButton;
        CancelButton = cancelButton;
        UpdateSimulatedKeyState();
    }

    public event EventHandler<AppSettings>? SettingsSaved;

    private void UpdateSimulatedKeyState()
    {
        var isSimulatedKey = SelectedMethod == KeepAwakeMethod.SimulatedKey;
        simulatedKeyLabel.Enabled = isSimulatedKey;
        simulatedKeyInput.Enabled = isSimulatedKey;
    }

    private KeepAwakeMethod SelectedMethod =>
        methodInput.SelectedItem is ComboBoxItem item ? item.Method : KeepAwakeMethod.WindowsApi;

    private void SaveSettings()
    {
        var settings = new AppSettings
        {
            IdleMinutes = (int)idleMinutesInput.Value,
            Method = SelectedMethod,
            SimulatedKey = simulatedKeyInput.SelectedItem?.ToString() ?? "F15",
            Enabled = enabledInput.Checked,
            StartWithWindows = startupInput.Checked,
            HasCompletedInitialSetup = true
        };
        settings.Normalize();
        SettingsSaved?.Invoke(this, settings);
        Close();
    }

    private sealed class ComboBoxItem(string text, KeepAwakeMethod method)
    {
        public KeepAwakeMethod Method { get; } = method;

        public override string ToString() => text;
    }
}
