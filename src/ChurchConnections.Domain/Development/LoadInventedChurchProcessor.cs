using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.LogConnection;
using ChurchConnections.Abstractions.People;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.CareList;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.Import;
using ChurchConnections.Domain.Insights;
using ChurchConnections.Domain.LogConnection;
using ChurchConnections.Domain.People;
using ChurchConnections.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Development;

/// <summary>Loads the invented church. See <see cref="ILoadInventedChurchProcessor"/> for what it contains and why.</summary>
/// <remarks>
/// The numbered Households give the data its shape. Households 1 to 6 are the Elders, 7 to 12 the We Care Committee and
/// the Pastor, 13 to 60 are the Households one Elder visits, and the last few are Persons who are not active.
/// </remarks>
public sealed class LoadInventedChurchProcessor : ILoadInventedChurchProcessor
{
    private const int Households = 64;
    private static readonly int[] HouseholdSizes = [1, 2, 2, 3, 4, 1, 2, 5];

    private readonly DbContextOptions<ChurchConnectionsContext> options;
    private readonly TimeProvider time;
    private readonly ICreateChurchWithDefaultsProcessor createChurch;

    /// <summary>Creates the processor.</summary>
    /// <param name="options">The context options naming the database.</param>
    /// <param name="time">The clock, for audit entries.</param>
    public LoadInventedChurchProcessor(DbContextOptions<ChurchConnectionsContext> options, TimeProvider time)
    {
        this.options = options;
        this.time = time;
        createChurch = new CreateChurchWithDefaultsProcessor(options, time);
    }

    /// <inheritdoc />
    public async Task<InventedChurches> LoadAsync(DateOnly referenceDate, CancellationToken cancellationToken = default)
    {
        // The Rules took effect well before the reference date, so the invented history is judged against them.
        var churchId = await createChurch.CreateAsync("Larkspur Fellowship (invented)", referenceDate.AddDays(-500), cancellationToken);
        var adminLoginId = await AddLoginsAsync(churchId, referenceDate, cancellationToken);

        await using (var context = ChurchConnectionsContext.ForChurch(options, churchId, adminLoginId, time))
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            await new Builder(context, referenceDate, adminLoginId).BuildAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var secondChurchId = await LoadSecondChurchAsync(referenceDate, cancellationToken);
        return new InventedChurches(churchId, adminLoginId, secondChurchId);
    }

    private async Task<int> AddLoginsAsync(int churchId, DateOnly reference, CancellationToken cancellationToken)
    {
        await using var context = ChurchConnectionsContext.ForChurch(options, churchId, null, time);
        var roles = await context.Roles.ToDictionaryAsync(r => r.Name, r => r.Id, cancellationToken);
        var admin = new Login
        {
            UserName = "admin@example.org", NormalizedUserName = "ADMIN@EXAMPLE.ORG", Email = "admin@example.org",
            NormalizedEmail = "ADMIN@EXAMPLE.ORG", RoleId = roles["Admin"], ConcurrencyStamp = "invented-admin", SecurityStamp = "invented-admin",
            InvitedAt = At(reference, -400), LastSignedInAt = At(reference, -1),
        };
        var viewer = new Login
        {
            UserName = "viewer@example.org", NormalizedUserName = "VIEWER@EXAMPLE.ORG", Email = "viewer@example.org",
            NormalizedEmail = "VIEWER@EXAMPLE.ORG", RoleId = roles["Viewer"], ConcurrencyStamp = "invented-viewer", SecurityStamp = "invented-viewer",
            InvitedAt = At(reference, -300), LastSignedInAt = At(reference, -22),
        };
        context.Logins.AddRange(admin, viewer);
        await context.SaveChangesAsync(cancellationToken);
        return admin.Id;
    }

    private async Task<int> LoadSecondChurchAsync(DateOnly reference, CancellationToken cancellationToken)
    {
        var churchId = await createChurch.CreateAsync("Second Invented Church", reference.AddDays(-100), cancellationToken);
        await using var context = ChurchConnectionsContext.ForChurch(options, churchId, null, time);
        var adminRoleId = await context.Roles.Where(r => r.BuiltIn == BuiltInRole.Admin).Select(r => r.Id).SingleAsync(cancellationToken);
        var login = new Login
        {
            UserName = "second.admin@example.org", NormalizedUserName = "SECOND.ADMIN@EXAMPLE.ORG", Email = "second.admin@example.org",
            NormalizedEmail = "SECOND.ADMIN@EXAMPLE.ORG", RoleId = adminRoleId, ConcurrencyStamp = "invented-second-admin", SecurityStamp = "invented-second-admin", InvitedAt = At(reference, -90),
        };
        context.Logins.Add(login);
        await context.SaveChangesAsync(cancellationToken);

        var sourceSystemId = await context.SourceSystems.Select(s => s.Id).SingleAsync(cancellationToken);
        var statusId = await context.MembershipStatuses.Where(s => s.Name == "Member").Select(s => s.Id).SingleAsync(cancellationToken);
        var kindId = await context.Kinds.Where(k => k.Name == "Visit").Select(k => k.Id).SingleAsync(cancellationToken);
        var reasonId = await context.Reasons.Where(r => r.Name == "Elder visit").Select(r => r.Id).SingleAsync(cancellationToken);
        var eldersId = await context.Teams.Where(t => t.Name == "Elders").Select(t => t.Id).SingleAsync(cancellationToken);

        Person NewPerson(string first, string last, int number, Household household) => new()
        {
            FirstName = first, LastName = last, SourcePersonId = $"S{number:D5}", SourceSystemId = sourceSystemId,
            MembershipStatusId = statusId, MembershipStatusSetOn = reference.AddDays(-300), Household = household,
        };

        var tulip = new Household { Name = "Tulipwick", Address = "1 Bellweather Gardens" };
        var iris = new Household { Name = "Irismere", Address = "2 Bellweather Gardens" };
        var caregiver = NewPerson("Sunny", "Tulipwick", 1, tulip);
        var visitee = NewPerson("Dale", "Irismere", 2, iris);
        var spouse = NewPerson("Fay", "Irismere", 3, iris);
        context.Persons.AddRange(caregiver, visitee, spouse);
        await context.SaveChangesAsync(cancellationToken);

        var elders = await context.Teams.SingleAsync(t => t.Id == eldersId, cancellationToken);
        elders.Caregivers.Add(new TeamCaregiver { PersonId = caregiver.Id, Position = 1 });
        elders.CoordinatorId = caregiver.Id;
        context.Connections.Add(new Connection
        {
            Date = reference.AddDays(-20), CaregiverId = caregiver.Id, KindId = kindId, ReasonId = reasonId, Outcome = Outcome.Completed,
            TeamId = eldersId, LoggedByLoginId = login.Id, LoggedAt = At(reference, -20),
            Visitees = [new ConnectionVisitee { PersonId = visitee.Id }, new ConnectionVisitee { PersonId = spouse.Id }],
        });
        await context.SaveChangesAsync(cancellationToken);
        return churchId;
    }

    private static DateTimeOffset At(DateOnly reference, int days) =>
        new(reference.AddDays(days).ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    // Identity gives a new Login a random stamp. They are fixed here so the dataset is the same on every run.

    /// <summary>Builds the whole invented church inside one context, in the order its foreign keys need.</summary>
    private sealed class Builder(ChurchConnectionsContext context, DateOnly reference, int adminLoginId)
    {
        private Dictionary<string, int> kinds = [];
        private Dictionary<string, int> reasons = [];
        private Dictionary<string, int> statuses = [];
        private Dictionary<string, int> circumstanceTypes = [];
        private Dictionary<string, int> teams = [];
        private Dictionary<string, int> rules = [];
        private readonly List<List<Person>> householdPersons = [];
        private int sourceSystemId;
        private int personNumber;

        public async Task BuildAsync(CancellationToken cancellationToken)
        {
            kinds = await context.Kinds.ToDictionaryAsync(k => k.Name, k => k.Id, cancellationToken);
            reasons = await context.Reasons.ToDictionaryAsync(r => r.Name, r => r.Id, cancellationToken);
            statuses = await context.MembershipStatuses.ToDictionaryAsync(s => s.Name, s => s.Id, cancellationToken);
            circumstanceTypes = await context.CircumstanceTypes.ToDictionaryAsync(t => t.Name, t => t.Id, cancellationToken);
            teams = await context.Teams.ToDictionaryAsync(t => t.Name, t => t.Id, cancellationToken);
            rules = await context.Rules.ToDictionaryAsync(r => r.Name, r => r.Id, cancellationToken);
            sourceSystemId = await context.SourceSystems.Select(s => s.Id).SingleAsync(cancellationToken);

            await AddDirectoryAsync(cancellationToken);
            await AddTeamsAsync(cancellationToken);
            await AddCircumstancesAndPreferencesAsync(cancellationToken);
            await AddConnectionsAsync(cancellationToken);
            await AddNeedsAndAssignmentsAsync(cancellationToken);
            await AddCoverageCountsAsync(cancellationToken);
            await AddImportHistoryAsync(cancellationToken);
        }

        private DateOnly Ago(int days) => reference.AddDays(-days);

        private DateTimeOffset StampAgo(int days) => At(reference, -days);

        /// <summary>The lead adult of a numbered Household.</summary>
        private Person Lead(int household) => householdPersons[household - 1][0];

        private async Task AddDirectoryAsync(CancellationToken cancellationToken)
        {
            for (var number = 1; number <= Households; number++)
            {
                var size = number >= 62 ? 1 : HouseholdSizes[number % HouseholdSizes.Length];
                var household = new Household
                {
                    Name = InventedNames.Surname(number), Address = InventedNames.Address(number), SourceHouseholdKey = $"H{number:D4}",
                };
                var adultStatus = number switch
                {
                    62 => "Inactive",
                    63 => "Moved away",
                    64 => "Deceased",
                    53 or 61 => "Regular attender",
                    _ => number % 13 == 3 && size == 2 ? "Regular attender" : "Member",
                };

                var persons = new List<Person>();
                var adults = Math.Min(size, 2);
                for (var index = 0; index < size; index++)
                {
                    var adult = index < adults;
                    var first = adult ? InventedNames.Adult(number * 2 + index) : InventedNames.Child(number * 3 + index);
                    personNumber++;
                    persons.Add(new Person
                    {
                        FirstName = first,
                        LastName = household.Name,
                        Household = household,
                        SourceSystemId = sourceSystemId,
                        SourcePersonId = $"P{personNumber:D5}",
                        MembershipStatusId = statuses[adult ? adultStatus : "Child"],
                        MembershipStatusSetOn = Ago(400),
                        Phone = adult && personNumber % 3 != 0 ? $"555-01{personNumber % 100:D2}" : null,
                        Email = adult && personNumber % 2 == 0 ? $"{first.ToLowerInvariant()}.{household.Name.ToLowerInvariant()}@example.org" : null,
                    });
                }

                householdPersons.Add(persons);
                context.Households.Add(household);
                context.Persons.AddRange(persons);
            }

            // A Person whose Membership status changed recently: one of the three dates that say when a Rule began covering them.
            Lead(41).MembershipStatusSetOn = Ago(12);

            await context.SaveChangesAsync(cancellationToken);
        }

        private async Task AddTeamsAsync(CancellationToken cancellationToken)
        {
            var elders = Enumerable.Range(1, 6).Select(Lead).ToList();
            var committee = Enumerable.Range(7, 5).Select(Lead).ToList();
            var pastor = Lead(12);

            var eldersTeam = await context.Teams.SingleAsync(t => t.Id == teams["Elders"], cancellationToken);
            var committeeTeam = await context.Teams.SingleAsync(t => t.Id == teams["We Care Committee"], cancellationToken);
            var pastorTeam = await context.Teams.SingleAsync(t => t.Id == teams["Pastor"], cancellationToken);

            eldersTeam.Caregivers.AddRange(elders.Select((person, index) => new TeamCaregiver { PersonId = person.Id, Position = index + 1 }));
            committeeTeam.Caregivers.AddRange(committee.Append(pastor).Select((person, index) => new TeamCaregiver { PersonId = person.Id, Position = index + 1 }));
            pastorTeam.Caregivers.Add(new TeamCaregiver { PersonId = pastor.Id, Position = 1 });

            // Every Team has a Coordinator, and the Pastor coordinates two Teams.
            eldersTeam.CoordinatorId = elders[0].Id;
            committeeTeam.CoordinatorId = pastor.Id;
            pastorTeam.CoordinatorId = pastor.Id;
            await context.SaveChangesAsync(cancellationToken);

            StandingAssignment Standing(Person elder, int household) => new()
            {
                TeamId = eldersTeam.Id, CaregiverId = elder.Id, HouseholdId = householdPersons[household - 1][0].HouseholdId, BeganOn = Ago(300),
            };

            // One Elder holds about fifty Households. A few have no Caregiver yet: 2 to 4, and the Persons who are not active.
            var standing = new List<StandingAssignment>();
            for (var number = 13; number <= 60; number++)
            {
                if (number != 53)
                {
                    standing.Add(Standing(elders[0], number));
                }
            }

            (int Household, int Elder)[] others = [(1, 4), (5, 1), (6, 2), (7, 3), (8, 4), (9, 5), (10, 1), (11, 2), (12, 3)];
            standing.AddRange(others.Select(pair => Standing(elders[pair.Elder], pair.Household)));

            // The exception: one Person of a Household has a different Caregiver from the rest of it.
            standing.Add(new StandingAssignment
            {
                TeamId = eldersTeam.Id, CaregiverId = elders[1].Id, PersonId = householdPersons[19][1].Id, BeganOn = Ago(200),
            });

            // A replaced pairing is kept with IsDeleted set, so a change can be undone.
            standing.Add(new StandingAssignment
            {
                TeamId = eldersTeam.Id, CaregiverId = elders[2].Id, HouseholdId = householdPersons[12][0].HouseholdId, BeganOn = Ago(500), IsDeleted = true,
            });
            context.StandingAssignments.AddRange(standing);
            await context.SaveChangesAsync(cancellationToken);
        }

        private async Task AddCircumstancesAndPreferencesAsync(CancellationToken cancellationToken)
        {
            // Home bound: six Persons, ongoing, from before the reference date.
            var homeBound = HomeBound();
            for (var index = 0; index < homeBound.Count; index++)
            {
                context.Circumstances.Add(Circumstance(homeBound[index], "Home bound", 200 + index * 40, null));
            }

            context.Circumstances.AddRange(
                Circumstance(Lead(16), "In hospital", 10, reference.AddDays(4)),
                Circumstance(Lead(61), "In hospital", 3, reference.AddDays(11)),
                // Past its review date, and still in force: a leader has not reviewed it yet.
                Circumstance(Lead(24), "Recovering from surgery", 40, Ago(5)),
                // Sensitive: shown as a neutral label to those without access.
                Circumstance(Lead(32), "Grieving", 20, reference.AddDays(40)),
                Circumstance(Lead(41), "New member", 12, reference.AddDays(18)),
                // Ended: kept with its dates so a Timeline can still draw its band.
                EndedCircumstance(householdPersons[10][1], "New baby", 200, 120));

            context.Preferences.AddRange(
                new Preference { PersonId = homeBound[0].Id, Kind = PreferenceKind.FamiliarCaregiver },
                new Preference { PersonId = homeBound[1].Id, Kind = PreferenceKind.DifferentPeople },
                new Preference { PersonId = homeBound[2].Id, Kind = PreferenceKind.NamedCaregiver, NamedCaregiverId = Lead(8).Id });

            await context.SaveChangesAsync(cancellationToken);
        }

        private List<Person> HomeBound() => [Lead(13), Lead(21), Lead(29), Lead(37), Lead(45), householdPersons[13][1]];

        private Circumstance Circumstance(Person person, string type, int startedDaysAgo, DateOnly? review) => new()
        {
            PersonId = person.Id, CircumstanceTypeId = circumstanceTypes[type], StartDate = Ago(startedDaysAgo), ReviewDate = review,
        };

        private Circumstance EndedCircumstance(Person person, string type, int startedDaysAgo, int endedDaysAgo) => new()
        {
            PersonId = person.Id, CircumstanceTypeId = circumstanceTypes[type], StartDate = Ago(startedDaysAgo), EndDate = Ago(endedDaysAgo),
            ReviewDate = Ago(startedDaysAgo).AddDays(90),
        };

        private Connection Connection(
            Person caregiver, string team, string kind, string reason, int daysAgo, Outcome outcome, IEnumerable<Person> visitees,
            int? arrival = null, int? departure = null, bool personal = true, int? needId = null) => new()
        {
            Date = Ago(daysAgo),
            CaregiverId = caregiver.Id,
            KindId = kinds[kind],
            ReasonId = reasons[reason],
            Outcome = outcome,
            TeamId = teams[team],
            ArrivalFace = arrival,
            DepartureFace = departure,
            MoodEnteredByCaregiver = personal,
            NeedId = needId,
            LoggedByLoginId = adminLoginId,
            LoggedAt = StampAgo(daysAgo),
            Visitees = visitees.Select(person => new ConnectionVisitee { PersonId = person.Id }).ToList(),
        };

        private async Task AddConnectionsAsync(CancellationToken cancellationToken)
        {
            var elders = Enumerable.Range(1, 6).Select(Lead).ToList();
            var committee = Enumerable.Range(7, 5).Select(Lead).ToList();
            var pastor = Lead(12);

            // The Elders' yearly Rule: the Households one Elder visits are spread from visited yesterday to a year and
            // more ago, and every tenth was never visited.
            for (var number = 13; number <= 60; number++)
            {
                if (number == 53 || number % 10 == 0)
                {
                    continue;
                }

                var daysAgo = number == 14 ? 800 : number * 37 % 480 + 1;
                var persons = householdPersons[number - 1];
                var attempted = number % 17 == 0;
                IEnumerable<Person> visitees = number % 3 == 0 ? persons : [persons[0]];
                context.Connections.Add(Connection(
                    elders[0], "Elders", attempted ? "Call" : "Visit", "Elder visit", daysAgo,
                    attempted ? Outcome.Attempted : Outcome.Completed, visitees,
                    arrival: number % 4 == 0 ? number % 5 + 1 : null, departure: number % 4 == 0 ? Math.Min(5, number % 5 + 2) : null,
                    personal: number % 8 != 0));
            }

            (int Household, int Elder, int DaysAgo)[] otherElders = [(1, 4, 90), (5, 1, 400), (6, 2, 30), (7, 3, 200), (8, 4, 5), (9, 5, 250)];
            foreach (var (household, elder, daysAgo) in otherElders)
            {
                context.Connections.Add(Connection(elders[elder], "Elders", "Visit", "Elder visit", daysAgo, Outcome.Completed, [householdPersons[household - 1][0]]));
            }

            // The We Care Committee's monthly Rule for six home bound Persons, in six different states.
            var homeBound = HomeBound();
            int?[] lastVisit = [10, 26, 44, 80, 15, null];
            for (var index = 0; index < homeBound.Count; index++)
            {
                if (lastVisit[index] is { } daysAgo)
                {
                    context.Connections.Add(Connection(
                        committee[(index + 1) % committee.Count], "We Care Committee", index % 3 == 2 ? "Call" : "Visit", "We Care", daysAgo,
                        Outcome.Completed, [homeBound[index]], arrival: index + 1, departure: Math.Min(5, index + 3), personal: index != 3));
                }
            }

            // An attempt to call, which does not count towards the Rule.
            context.Connections.Add(Connection(committee[3], "We Care Committee", "Call", "We Care", 3, Outcome.Attempted, [homeBound[4]]));

            // Care for someone grieving: a card, and a message that was declined.
            var grieving = Lead(32);
            context.Connections.Add(Connection(committee[2], "We Care Committee", "Card", "Bereavement", 12, Outcome.Completed, [grieving]));
            context.Connections.Add(Connection(committee[0], "We Care Committee", "Message", "Bereavement", 6, Outcome.Declined, [grieving]));

            // The Pastor visits someone in hospital. The Pastor is also on the We Care Committee, and here chooses that
            // Team for a call, since no Rule or Need says which Team it is for.
            context.Connections.Add(Connection(pastor, "Pastor", "Visit", "Hospital", 3, Outcome.Completed, [Lead(16)], arrival: 2, departure: 4));
            context.Connections.Add(Connection(pastor, "We Care Committee", "Call", "Communion", 8, Outcome.Completed, [Lead(25)], arrival: 3, departure: 3, personal: false));

            await context.SaveChangesAsync(cancellationToken);
        }

        private async Task AddNeedsAndAssignmentsAsync(CancellationToken cancellationToken)
        {
            var committee = Enumerable.Range(7, 5).Select(Lead).ToList();

            Need NewNeed(Person person, string team, string reason, int raisedDaysAgo, string text) => new()
            {
                PersonId = person.Id, TeamId = teams[team], ReasonId = reasons[reason], Text = text, RaisedOn = Ago(raisedDaysAgo), RaisedByLoginId = adminLoginId,
            };

            var open = NewNeed(Lead(17), "We Care Committee", "Need", 6, "Needs a ride to a clinic appointment.");
            var closedByConnection = NewNeed(Lead(18), "We Care Committee", "Need", 20, "Would like a meal delivered.");
            var attempted = NewNeed(Lead(19), "We Care Committee", "Need", 9, "Asked for a visit this week.");
            var closedByHand = NewNeed(Lead(22), "We Care Committee", "Need", 30, "Asked for a card. Sent by the Coordinator.");
            closedByHand.ClosedOn = Ago(25);
            closedByHand.ClosedByLoginId = adminLoginId;
            var sensitive = NewNeed(Lead(23), "We Care Committee", "Bereavement", 4, "A recent loss in the family.");
            var eldersNeed = NewNeed(Lead(25), "Elders", "Need", 2, "Asked to see an Elder about a decision.");
            context.Needs.AddRange(open, closedByConnection, attempted, closedByHand, sensitive, eldersNeed);
            await context.SaveChangesAsync(cancellationToken);

            // A Connection logged from a Need carries that Need's Team.
            context.Connections.Add(Connection(committee[0], "We Care Committee", "Visit", "Need", 15, Outcome.Completed, [Lead(18)], needId: closedByConnection.Id));
            context.Connections.Add(Connection(committee[3], "We Care Committee", "Call", "Need", 7, Outcome.Attempted, [Lead(19)], needId: attempted.Id));

            // Who is going: two of the home bound Persons are assigned, and the rest are not.
            var homeBound = HomeBound();
            var weCareRuleId = rules["Monthly home bound visit"];
            context.Assignments.AddRange(
                new Assignment { CaregiverId = committee[1].Id, RuleId = weCareRuleId, PersonId = homeBound[1].Id, MadeOn = Ago(2), MadeByLoginId = adminLoginId },
                new Assignment { CaregiverId = committee[2].Id, RuleId = weCareRuleId, PersonId = homeBound[2].Id, MadeOn = Ago(2), MadeByLoginId = adminLoginId },
                new Assignment { CaregiverId = committee[4].Id, NeedId = open.Id, MadeOn = Ago(1), MadeByLoginId = adminLoginId },
                // Unassigned afterwards: kept with IsDeleted set.
                new Assignment { CaregiverId = committee[0].Id, RuleId = weCareRuleId, PersonId = homeBound[3].Id, MadeOn = Ago(30), MadeByLoginId = adminLoginId, IsDeleted = true });
            await context.SaveChangesAsync(cancellationToken);
        }

        private async Task AddCoverageCountsAsync(CancellationToken cancellationToken)
        {
            var thisMonth = new DateOnly(reference.Year, reference.Month, 1);
            var ruleIds = rules.Values.Order().ToList();

            // Eight months of counts. The fifth month back was missed, and is a gap.
            for (var back = 8; back >= 1; back--)
            {
                if (back == 5)
                {
                    continue;
                }

                var month = thisMonth.AddMonths(-back);
                for (var index = 0; index < ruleIds.Count; index++)
                {
                    var covered = 6 + index * 9 + back % 3;
                    context.RuleCoverageCounts.Add(new RuleCoverageCount
                    {
                        RuleId = ruleIds[index], Month = month, CoveredCount = covered, CurrentCount = Math.Max(0, covered - 1 - (9 - back) % 4 - index),
                    });
                }

                context.UncoveredCounts.Add(new UncoveredCount { Month = month, Count = 2 + back % 3 });
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private async Task AddImportHistoryAsync(CancellationToken cancellationToken)
        {
            (int DaysAgo, int New, int Changed, int Gone)[] history = [(79, 2, 7, 1), (171, 0, 4, 0), (262, 5, 11, 2), (355, 160, 0, 0)];
            var runs = history.Select(row => new ImportRun
            {
                SourceSystemId = sourceSystemId, RanAt = StampAgo(row.DaysAgo), RanByLoginId = adminLoginId,
                NewCount = row.New, ChangedCount = row.Changed, NoLongerPresentCount = row.Gone,
            }).ToList();
            context.ImportRuns.AddRange(runs);
            await context.SaveChangesAsync(cancellationToken);

            context.ImportFlags.AddRange(
                new ImportFlag { PersonId = Lead(63).Id, ImportRunId = runs[0].Id, Reason = ImportFlagReason.NoLongerInSourceSystem, Description = "Not in the latest export." },
                new ImportFlag { PersonId = Lead(20).Id, ImportRunId = runs[0].Id, Reason = ImportFlagReason.ChangedInSourceSystem, Description = "Address changed in the Source system." },
                new ImportFlag { PersonId = Lead(2).Id, ImportRunId = runs[1].Id, Reason = ImportFlagReason.ChangedInSourceSystem, Description = "Phone changed in the Source system.", ClearedAt = StampAgo(160) });

            var envelope = new CustomFieldDefinition { Name = "Envelope number", DataType = CustomFieldDataType.Text, SourceColumnName = "Envelope" };
            context.CustomFieldDefinitions.Add(envelope);
            await context.SaveChangesAsync(cancellationToken);

            var adminRoleId = await context.Roles.Where(r => r.BuiltIn == BuiltInRole.Admin).Select(r => r.Id).SingleAsync(cancellationToken);
            var privacy = new FieldPrivacy { CustomFieldDefinitionId = envelope.Id, MayPrint = false, TeamCoordinatorSees = false };
            privacy.Roles.Add(new FieldPrivacyRole { RoleId = adminRoleId });
            context.FieldPrivacies.Add(privacy);

            var childStatusId = statuses["Child"];
            foreach (var person in householdPersons.SelectMany(persons => persons).Where(person => person.MembershipStatusId != childStatusId))
            {
                context.CustomFieldValues.Add(new CustomFieldValue { PersonId = person.Id, CustomFieldDefinitionId = envelope.Id, Value = $"E{1000 + person.Id}" });
            }

            (string Column, StandardImportField Field)[] mappings =
            [
                ("Person ID", StandardImportField.SourcePersonId), ("First Name", StandardImportField.FirstName), ("Last Name", StandardImportField.LastName),
                ("Phone", StandardImportField.Phone), ("Email", StandardImportField.Email), ("Household", StandardImportField.HouseholdName),
                ("Address", StandardImportField.Address), ("Status", StandardImportField.MembershipStatus),
            ];
            context.ImportColumnMappings.AddRange(mappings.Select(m => new ImportColumnMapping { SourceSystemId = sourceSystemId, ColumnName = m.Column, StandardField = m.Field }));
            context.ImportColumnMappings.Add(new ImportColumnMapping { SourceSystemId = sourceSystemId, ColumnName = "Envelope", CustomFieldDefinitionId = envelope.Id });
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
