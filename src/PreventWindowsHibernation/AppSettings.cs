namespace PreventWindowsHibernation;

internal enum KeepAwakeMethod
{
    WindowsApi = 0,
    SimulatedKey = 1
}

internal sealed class AppSettings
{
    public bool Enabled { get; set; }
    public bool HasCompletedInitialSetup { get; set; }
    public int IdleMinutes { get; set; } = 5;
    public KeepAwakeMethod Method { get; set; } = KeepAwakeMethod.WindowsApi;
    public string SimulatedKey { get; set; } = "F15";
    public bool StartWithWindows { get; set; }

    public void Normalize()
    {
        if (IdleMinutes < 1)
        {
            IdleMinutes = 1;
        }

        if (IdleMinutes > 240)
        {
            IdleMinutes = 240;
        }

        if (string.IsNullOrWhiteSpace(SimulatedKey) || !NativeMethods.VirtualKeys.ContainsKey(SimulatedKey))
        {
            SimulatedKey = "F15";
        }
    }
}
