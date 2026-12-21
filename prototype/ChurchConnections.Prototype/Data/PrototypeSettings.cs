namespace ChurchConnections.Prototype.Data;

// PROTOTYPE: the few app settings the prototype needs to feel real. In memory, per browser session.
public class PrototypeSettings
{
    public static readonly int[] TimelineMonthChoices = [6, 12, 18, 24];

    // How far back every timeline looks. A real Admin setting.
    public int TimelineMonths { get; private set; } = 12;

    // Prototype only: pad every Care list to at least this many rows, to see how a long list behaves. 0 = off.
    public int StressRows { get; private set; }

    public event Action? Changed;

    public void SetTimelineMonths(int months)
    {
        TimelineMonths = months;
        Changed?.Invoke();
    }

    public void SetStressRows(int rows)
    {
        StressRows = Math.Max(0, rows);
        Changed?.Invoke();
    }
}
