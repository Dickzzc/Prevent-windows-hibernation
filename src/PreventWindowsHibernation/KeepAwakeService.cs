namespace PreventWindowsHibernation;

internal sealed class KeepAwakeService : IDisposable
{
    private readonly System.Windows.Forms.Timer timer;
    private AppSettings settings;
    private DateTime lastActionAt = DateTime.MinValue;
    private bool executionStateActive;

    public KeepAwakeService(AppSettings settings)
    {
        this.settings = settings;
        timer = new System.Windows.Forms.Timer
        {
            Interval = 1000
        };
        timer.Tick += OnTick;
    }

    public event EventHandler<KeepAwakeStatusEventArgs>? StatusChanged;

    public TimeSpan CurrentIdleTime { get; private set; }

    public void Start()
    {
        timer.Start();
    }

    public void UpdateSettings(AppSettings newSettings)
    {
        settings = newSettings;
        if (!settings.Enabled)
        {
            ClearAwakeState();
        }
    }

    public void TriggerNow()
    {
        PerformKeepAwakeAction(force: true);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        CurrentIdleTime = NativeMethods.GetIdleTime();
        var threshold = TimeSpan.FromMinutes(settings.IdleMinutes);

        if (!settings.Enabled || !settings.HasCompletedInitialSetup)
        {
            ClearAwakeState();
            RaiseStatus(false);
            return;
        }

        if (CurrentIdleTime >= threshold)
        {
            PerformKeepAwakeAction(force: false);
        }
        else
        {
            ClearAwakeState();
        }

        RaiseStatus(CurrentIdleTime >= threshold);
    }

    private void PerformKeepAwakeAction(bool force)
    {
        var minimumGap = settings.Method == KeepAwakeMethod.WindowsApi
            ? TimeSpan.FromSeconds(30)
            : TimeSpan.FromMinutes(Math.Max(1, settings.IdleMinutes));

        if (!force && DateTime.UtcNow - lastActionAt < minimumGap)
        {
            return;
        }

        settings.Normalize();

        if (settings.Method == KeepAwakeMethod.WindowsApi)
        {
            NativeMethods.KeepDisplayAndSystemAwake();
            executionStateActive = true;
        }
        else if (NativeMethods.VirtualKeys.TryGetValue(settings.SimulatedKey, out var key))
        {
            NativeMethods.SendKey(key);
        }

        lastActionAt = DateTime.UtcNow;
    }

    private void ClearAwakeState()
    {
        if (!executionStateActive)
        {
            return;
        }

        NativeMethods.ClearExecutionState();
        executionStateActive = false;
    }

    private void RaiseStatus(bool isPastThreshold)
    {
        StatusChanged?.Invoke(this, new KeepAwakeStatusEventArgs(CurrentIdleTime, isPastThreshold));
    }

    public void Dispose()
    {
        timer.Dispose();
        ClearAwakeState();
    }
}

internal sealed class KeepAwakeStatusEventArgs(TimeSpan idleTime, bool isPastThreshold) : EventArgs
{
    public TimeSpan IdleTime { get; } = idleTime;
    public bool IsPastThreshold { get; } = isPastThreshold;
}
