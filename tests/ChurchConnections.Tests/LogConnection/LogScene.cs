using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Tests.Data;

namespace ChurchConnections.Tests.LogConnection;

/// <summary>
/// A small invented church for the Log tests. Three Teams, each with a Coordinator: Elders (Olga, Quin), We Care Committee
/// (Pim, Quin) and Pastor (Rue alone). Quin is on two Teams. The Pellworth household has two Persons and Mabel Quarry lives
/// alone. Every Caregiver has a Viewer Login; Sam is a Viewer who is on no Team.
/// </summary>
public sealed class LogScene
{
    /// <summary>The church.</summary>
    public required TestChurch Church { get; init; }

    /// <summary>The Elders Team, a Standing Team coordinated by Olga.</summary>
    public int Elders { get; init; }

    /// <summary>The We Care Committee, a Committee Team coordinated by Pim.</summary>
    public int Committee { get; init; }

    /// <summary>The Pastor Team, which Rue alone is on and coordinates.</summary>
    public int Pastor { get; init; }

    /// <summary>The Elders' Coordinator.</summary>
    public int Olga { get; init; }

    /// <summary>The Committee's Coordinator.</summary>
    public int Pim { get; init; }

    /// <summary>A Caregiver on both the Elders and the Committee, who coordinates neither.</summary>
    public int Quin { get; init; }

    /// <summary>The only Caregiver of the Pastor Team.</summary>
    public int Rue { get; init; }

    /// <summary>A Person on no Team.</summary>
    public int Sam { get; init; }

    /// <summary>A member of the Pellworth household.</summary>
    public int Dorothy { get; init; }

    /// <summary>The other member of the Pellworth household.</summary>
    public int Clement { get; init; }

    /// <summary>The Pellworth household.</summary>
    public int PellworthHousehold { get; init; }

    /// <summary>A Person who lives alone and is home bound.</summary>
    public int Mabel { get; init; }

    /// <summary>Olga's Login (Viewer).</summary>
    public int OlgaLogin { get; init; }

    /// <summary>Pim's Login (Viewer).</summary>
    public int PimLogin { get; init; }

    /// <summary>Quin's Login (Viewer).</summary>
    public int QuinLogin { get; init; }

    /// <summary>Rue's Login (Viewer).</summary>
    public int RueLogin { get; init; }

    /// <summary>Sam's Login (Viewer), who is no Caregiver.</summary>
    public int SamLogin { get; init; }

    /// <summary>The Admin Login.</summary>
    public int AdminLogin => Church.AdminLoginId;
}
