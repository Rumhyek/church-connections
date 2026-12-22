using Microsoft.EntityFrameworkCore.Migrations;

namespace ChurchConnections.Domain.Data;

/// <summary>
/// The constraints the Entity Framework Core model cannot express, as SQL for a migration to run. The initial migration
/// calls <see cref="Up"/>. They do not appear in the model snapshot, so a migration that is scaffolded later does not
/// touch them.
/// </summary>
/// <remarks>
/// Three kinds: a Team's Coordinator must be one of its Caregivers, a Connection logged from a Need must carry that
/// Need's Team, and a record that must have at least one row in a join table (a Connection's Visitee, a Rule's accepted
/// Kind and covered Membership status) is checked when the transaction commits. See <see cref="ChurchConnectionsContext"/>.
/// </remarks>
public static class DatabaseConstraints
{
    /// <summary>Adds the constraints.</summary>
    /// <param name="migration">The migration builder to run the SQL on.</param>
    public static void Up(MigrationBuilder migration)
    {
        // Deferred so a Team and its Caregivers can be saved together: the check runs at commit.
        migration.Sql("""
            ALTER TABLE "Teams" ADD CONSTRAINT "FK_Teams_TeamCaregivers_Coordinator"
                FOREIGN KEY ("Id", "CoordinatorId") REFERENCES "TeamCaregivers" ("TeamId", "PersonId")
                DEFERRABLE INITIALLY DEFERRED;
            """);

        // MATCH SIMPLE: a Connection with no Need is not checked, one with a Need must carry that Need's Team.
        migration.Sql("""
            ALTER TABLE "Needs" ADD CONSTRAINT "UQ_Needs_Id_TeamId" UNIQUE ("Id", "TeamId");
            ALTER TABLE "Connections" ADD CONSTRAINT "FK_Connections_Needs_Need_Team"
                FOREIGN KEY ("NeedId", "TeamId") REFERENCES "Needs" ("Id", "TeamId");
            """);

        migration.Sql("""
            CREATE FUNCTION require_member_rows() RETURNS trigger AS $$
            DECLARE
                member_table text := TG_ARGV[0];
                owner_column text := TG_ARGV[1];
                owner_id integer;
                owner_exists boolean;
                has_members boolean;
            BEGIN
                IF TG_OP = 'DELETE' THEN
                    EXECUTE format('SELECT ($1).%I', owner_column) INTO owner_id USING OLD;
                    EXECUTE format('SELECT EXISTS (SELECT 1 FROM %I WHERE "Id" = $1)', TG_ARGV[2]) INTO owner_exists USING owner_id;
                    IF NOT owner_exists THEN
                        RETURN NULL;
                    END IF;
                ELSE
                    owner_id := NEW."Id";
                END IF;

                EXECUTE format('SELECT EXISTS (SELECT 1 FROM %I WHERE %I = $1)', member_table, owner_column) INTO has_members USING owner_id;
                IF NOT has_members THEN
                    RAISE EXCEPTION 'A row of % must have at least one row in %.', TG_ARGV[2], member_table
                        USING ERRCODE = '23514';
                END IF;
                RETURN NULL;
            END;
            $$ LANGUAGE plpgsql;
            """);

        AtLeastOne(migration, "Connections", "ConnectionVisitees", "ConnectionId");
        AtLeastOne(migration, "Rules", "RuleAcceptedKinds", "RuleId");
        AtLeastOne(migration, "Rules", "RuleCoveredMembershipStatuses", "RuleId");
    }

    /// <summary>Removes the constraints, in the reverse order.</summary>
    /// <param name="migration">The migration builder to run the SQL on.</param>
    public static void Down(MigrationBuilder migration)
    {
        foreach (var (owner, members) in new[]
        {
            ("Connections", "ConnectionVisitees"), ("Rules", "RuleAcceptedKinds"), ("Rules", "RuleCoveredMembershipStatuses"),
        })
        {
            migration.Sql($"DROP TRIGGER IF EXISTS \"AtLeastOne_{members}_OnOwner\" ON \"{owner}\"; DROP TRIGGER IF EXISTS \"AtLeastOne_{members}_OnDelete\" ON \"{members}\";");
        }

        migration.Sql("DROP FUNCTION IF EXISTS require_member_rows();");
        migration.Sql("ALTER TABLE \"Connections\" DROP CONSTRAINT IF EXISTS \"FK_Connections_Needs_Need_Team\"; ALTER TABLE \"Needs\" DROP CONSTRAINT IF EXISTS \"UQ_Needs_Id_TeamId\";");
        migration.Sql("ALTER TABLE \"Teams\" DROP CONSTRAINT IF EXISTS \"FK_Teams_TeamCaregivers_Coordinator\";");
    }

    private static void AtLeastOne(MigrationBuilder migration, string owner, string members, string ownerColumn)
    {
        // Checked when the owner is inserted, and when a member row is deleted from an owner that still exists.
        migration.Sql($"""
            CREATE CONSTRAINT TRIGGER "AtLeastOne_{members}_OnOwner" AFTER INSERT ON "{owner}"
                DEFERRABLE INITIALLY DEFERRED FOR EACH ROW
                EXECUTE FUNCTION require_member_rows('{members}', '{ownerColumn}', '{owner}');
            CREATE CONSTRAINT TRIGGER "AtLeastOne_{members}_OnDelete" AFTER DELETE ON "{members}"
                DEFERRABLE INITIALLY DEFERRED FOR EACH ROW
                EXECUTE FUNCTION require_member_rows('{members}', '{ownerColumn}', '{owner}');
            """);
    }
}
