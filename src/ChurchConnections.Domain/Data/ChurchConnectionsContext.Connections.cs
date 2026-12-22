using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Data;

public partial class ChurchConnectionsContext
{
    private static void ConfigureConnections(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Connection>(connection =>
        {
            StoresEnum<Connection, Outcome>(connection, nameof(Connection.Outcome));
            connection.HasOne(c => c.Caregiver).WithMany().HasForeignKey(c => c.CaregiverId).IsRequired();
            connection.HasOne(c => c.Kind).WithMany().HasForeignKey(c => c.KindId).IsRequired();
            connection.HasOne(c => c.Reason).WithMany().HasForeignKey(c => c.ReasonId).IsRequired();
            // A Connection made for a Team. A Connection logged from a Need must carry that Need's Team:
            // DatabaseConstraints adds the composite foreign key on the Need's identifier and Team.
            connection.HasOne(c => c.Team).WithMany().HasForeignKey(c => c.TeamId).IsRequired();
            connection.HasOne(c => c.Need).WithMany().HasForeignKey(c => c.NeedId).IsRequired(false);
            connection.HasOne(c => c.Rule).WithMany().HasForeignKey(c => c.RuleId).IsRequired(false);
            connection.HasMany(c => c.Visitees).WithOne(v => v.Connection).HasForeignKey(v => v.ConnectionId).IsRequired();
            connection.HasOne<Login>().WithMany().HasForeignKey(c => c.LoggedByLoginId).IsRequired();
            connection.HasIndex(c => new { c.CaregiverId, c.Date });
            connection.HasIndex(c => new { c.TeamId, c.Date });
            connection.HasIndex(c => c.NeedId);
            connection.HasIndex(c => c.RuleId);
            connection.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Connections_ArrivalFace", "\"ArrivalFace\" IS NULL OR \"ArrivalFace\" BETWEEN 1 AND 5");
                t.HasCheckConstraint("CK_Connections_DepartureFace", "\"DepartureFace\" IS NULL OR \"DepartureFace\" BETWEEN 1 AND 5");
            });
        });

        modelBuilder.Entity<ConnectionVisitee>(visitee =>
        {
            visitee.HasKey(v => new { v.ConnectionId, v.PersonId });
            visitee.HasOne(v => v.Person).WithMany().HasForeignKey(v => v.PersonId).IsRequired();
            visitee.HasIndex(v => v.PersonId);
        });

        modelBuilder.Entity<Need>(need =>
        {
            need.HasOne(n => n.Person).WithMany().HasForeignKey(n => n.PersonId).IsRequired();
            need.HasOne(n => n.Team).WithMany().HasForeignKey(n => n.TeamId).IsRequired();
            need.HasOne(n => n.Reason).WithMany().HasForeignKey(n => n.ReasonId).IsRequired();
            need.HasOne<Login>().WithMany().HasForeignKey(n => n.RaisedByLoginId).IsRequired();
            need.HasOne<Login>().WithMany().HasForeignKey(n => n.ClosedByLoginId).IsRequired(false);
            // The target of a Connection's composite foreign key, which carries the Need's Team onto the Connection.
            need.HasAlternateKey(n => new { n.Id, n.TeamId });
            need.HasIndex(n => new { n.TeamId, n.PersonId });
            need.ToTable(t => t.HasCheckConstraint(
                "CK_Needs_ClosedOnAndByTogether",
                "(\"ClosedOn\" IS NULL) = (\"ClosedByLoginId\" IS NULL)"));
        });
    }
}
