using ChurchConnections.Abstractions.Import;
using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using ChurchConnections.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Import;

/// <summary>
/// Works out what a held file would do to the directory: which Persons are new, which changed and how, which are no longer
/// present, and which rows cannot be used. This is the whole of the matching rule: a row matches a Person when its Source
/// system person ID equals the Person's, in the same church and Source system. There is no matching on name, email, address
/// or birth date. It is the one place the plan is made, so the preview and the confirmation can never disagree about the rules.
/// </summary>
/// <remarks>
/// It reads the directory as it is now through the given context and changes the entities it loaded or added as it goes
/// (<see cref="ImportPlan"/>). The preview never saves that context.
/// </remarks>
internal static class ImportPlanner
{
    /// <summary>Plans an Import.</summary>
    /// <param name="context">A fresh context for the current church.</param>
    /// <param name="pending">The held file.</param>
    /// <param name="request">The mapping and status choices as the Admin left them.</param>
    /// <param name="today">Today, for the day a Membership status was set.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The plan.</returns>
    public static async Task<ImportPlan> PlanAsync(
        ChurchConnectionsContext context, PendingImport pending, ImportRequest request, DateOnly today, CancellationToken cancellationToken)
    {
        var sourceSystem = await context.SourceSystems.OrderBy(s => s.Id).FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidImportException("This church has no Source system to import from.");
        var definitions = await context.CustomFieldDefinitions.ToListAsync(cancellationToken);

        var table = pending.Table;
        var choices = request.Columns.GroupBy(c => c.ColumnName, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Last().Target, StringComparer.OrdinalIgnoreCase);

        // ---- The mapping must be one the Import can work with.
        var fieldColumn = new Dictionary<StandardImportField, int>();
        var customColumns = new List<(int Index, string Name, CustomFieldDefinition? Definition)>();
        var targets = new Dictionary<string, ImportTarget>(StringComparer.OrdinalIgnoreCase);
        string? problem = null;
        var usedDefinitions = new HashSet<int>();
        for (var i = 0; i < table.Headers.Count; i++)
        {
            var header = table.Headers[i];
            var target = choices.GetValueOrDefault(header) ?? ImportTarget.DoNotBringIn;
            targets[header] = target;
            switch (target.Kind)
            {
                case ImportTargetKind.StandardField when target.StandardField is { } field:
                    if (!fieldColumn.TryAdd(field, i))
                    {
                        problem ??= $"Two columns go into {ImportWords.For(field)}. Choose one of them.";
                    }

                    break;
                case ImportTargetKind.CustomField:
                    var existing = definitions.FirstOrDefault(d => d.Id == target.CustomFieldId);
                    if (existing is null)
                    {
                        problem ??= $"The Custom field chosen for the column \u201c{header}\u201d no longer exists.";
                    }
                    else if (!usedDefinitions.Add(existing.Id))
                    {
                        problem ??= $"Two columns go into the Custom field \u201c{existing.Name}\u201d. Choose one of them.";
                    }
                    else
                    {
                        customColumns.Add((i, header, existing));
                    }

                    break;
                case ImportTargetKind.NewCustomField:
                    if (definitions.Any(d => string.Equals(d.Name, header, StringComparison.OrdinalIgnoreCase)))
                    {
                        problem ??= $"A Custom field named \u201c{header}\u201d already exists. Choose it for that column instead of making a new one.";
                    }
                    else
                    {
                        customColumns.Add((i, header, null));
                    }

                    break;
            }
        }

        foreach (var required in new[] { StandardImportField.SourcePersonId, StandardImportField.FirstName, StandardImportField.LastName, StandardImportField.MembershipStatus })
        {
            if (!fieldColumn.ContainsKey(required))
            {
                problem ??= required == StandardImportField.SourcePersonId
                    ? "No column goes into the Source system's person ID. Without it nobody can be matched, so choose the column that holds it."
                    : $"No column goes into {ImportWords.For(required)}. Choose the column that holds it.";
            }
        }

        var plan = new ImportPlan { SourceSystem = sourceSystem, Problem = problem };
        foreach (var (name, target) in targets)
        {
            plan.TargetOfColumn[name] = target;
        }

        if (problem is not null)
        {
            return plan;
        }

        // ---- The directory as it is now.
        var persons = await context.Persons.IncludingDeleted().Include(p => p.Household)
            .Where(p => p.SourceSystemId == sourceSystem.Id).ToListAsync(cancellationToken);
        var personBySourceId = persons.ToDictionary(p => p.SourcePersonId, StringComparer.Ordinal);
        var householdByKey = (await context.Households.Where(h => h.SourceHouseholdKey != null).ToListAsync(cancellationToken))
            .ToDictionary(h => h.SourceHouseholdKey!, StringComparer.Ordinal);
        var statuses = await context.MembershipStatuses.ToListAsync(cancellationToken);
        var storedStatusValues = (await context.ImportMembershipStatusValues.Where(v => v.SourceSystemId == sourceSystem.Id).ToListAsync(cancellationToken))
            .ToDictionary(v => v.SourceValue, v => v.MembershipStatusId, StringComparer.OrdinalIgnoreCase);
        var chosenStatusValues = request.StatusChoices.GroupBy(c => c.SourceValue.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last().MembershipStatusId, StringComparer.OrdinalIgnoreCase);
        var existingDefinitionIds = customColumns.Where(c => c.Definition is not null).Select(c => c.Definition!.Id).ToList();
        var customValues = (await context.CustomFieldValues.Where(v => existingDefinitionIds.Contains(v.CustomFieldDefinitionId)).ToListAsync(cancellationToken))
            .ToDictionary(v => (v.PersonId, v.CustomFieldDefinitionId));
        var openFlags = (await context.ImportFlags.Where(f => f.ClearedAt == null && f.Reason == ImportFlagReason.NoLongerInSourceSystem).ToListAsync(cancellationToken))
            .GroupBy(f => f.PersonId).ToDictionary(g => g.Key, g => g.OrderBy(f => f.Id).Last());

        // New Custom fields exist only in this context until the Import is confirmed.
        var customOf = new Dictionary<int, CustomFieldDefinition>();
        foreach (var (index, name, definition) in customColumns)
        {
            var use = definition;
            if (use is null)
            {
                use = new CustomFieldDefinition { Name = name, DataType = CustomFieldDataType.Text, SourceColumnName = name };
                context.CustomFieldDefinitions.Add(use);
                plan.NewCustomFields[name] = use;
            }

            customOf[index] = use;
            plan.CustomFieldOfColumn[name] = use;
        }

        string Cell(IReadOnlyList<string> row, StandardImportField field) => fieldColumn.TryGetValue(field, out var i) ? row[i] : "";
        bool Maps(StandardImportField field) => fieldColumn.ContainsKey(field);
        DateOnly? BirthDateOf(IReadOnlyList<string> row) => TryReadBirthDate(Cell(row, StandardImportField.BirthDate), out var date) ? date : null;

        // ---- Rows that cannot be used.
        var rowsById = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var r = 0; r < table.Rows.Count; r++)
        {
            var id = Cell(table.Rows[r], StandardImportField.SourcePersonId);
            if (id.Length > 0)
            {
                if (!rowsById.TryGetValue(id, out var list))
                {
                    rowsById[id] = list = [];
                }

                list.Add(r);
            }
        }

        var usable = new List<int>();
        for (var r = 0; r < table.Rows.Count; r++)
        {
            var row = table.Rows[r];
            var number = r + 2;
            var id = Cell(row, StandardImportField.SourcePersonId);
            if (id.Length == 0)
            {
                plan.UnusableRows.Add(new ImportUnusableRow(number, "It has no person ID, so it cannot be matched."));
            }
            else if (rowsById[id].Count > 1)
            {
                var other = rowsById[id].First(x => x != r) + 2;
                plan.UnusableRows.Add(new ImportUnusableRow(number, $"Its person ID is also on row {other}. Each person needs their own."));
            }
            else if (Cell(row, StandardImportField.FirstName).Length == 0 || Cell(row, StandardImportField.LastName).Length == 0)
            {
                plan.UnusableRows.Add(new ImportUnusableRow(number, "It has no first name or no last name."));
            }
            else if (Maps(StandardImportField.BirthDate) && Cell(row, StandardImportField.BirthDate) is { Length: > 0 } birth
                && (!TryReadBirthDate(birth, out var born) || born > today))
            {
                plan.UnusableRows.Add(new ImportUnusableRow(number, "Its birth date is not a date in the past. Use year-month-day, such as 1950-03-27."));
            }
            else if (personBySourceId.TryGetValue(id, out var removed) && removed.IsDeleted)
            {
                // The Person is still held (their history stays), so the row can be neither a new Person nor an update of someone no one can see.
                plan.UnusableRows.Add(new ImportUnusableRow(number, "This person was removed from the directory. An Import does not bring them back."));
            }
            else
            {
                usable.Add(r);
            }
        }

        // ---- Household values: the first row of a Household that gives one decides it, so rows that disagree do not undo each other.
        var keyedName = new Dictionary<string, string>(StringComparer.Ordinal);
        var keyedAddress = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var r in usable)
        {
            var key = Cell(table.Rows[r], StandardImportField.HouseholdKey);
            if (key.Length == 0)
            {
                continue;
            }

            var name = Cell(table.Rows[r], StandardImportField.HouseholdName);
            var address = Cell(table.Rows[r], StandardImportField.Address);
            if (name.Length > 0)
            {
                keyedName.TryAdd(key, name);
            }

            if (address.Length > 0)
            {
                keyedAddress.TryAdd(key, address);
            }
        }

        // Which Households were met, and whether this Import changes their name or address (so each member present reports it).
        var met = new Dictionary<Household, (bool NameChanged, bool AddressChanged)>();
        Household Resolve(IReadOnlyList<string> row, Person? existing, string lastName)
        {
            var key = Cell(row, StandardImportField.HouseholdKey);
            var targetName = key.Length > 0 ? keyedName.GetValueOrDefault(key, "") : Cell(row, StandardImportField.HouseholdName);
            var targetAddress = key.Length > 0 ? keyedAddress.GetValueOrDefault(key, "") : Cell(row, StandardImportField.Address);

            Household household;
            if (key.Length > 0)
            {
                if (!householdByKey.TryGetValue(key, out household!))
                {
                    household = new Household { Name = targetName.Length > 0 ? targetName : lastName, Address = Blank(targetAddress), SourceHouseholdKey = key };
                    context.Households.Add(household);
                    householdByKey[key] = household;
                    met[household] = (false, false);
                    return household;
                }
            }
            else if (existing is not null)
            {
                household = existing.Household!;
            }
            else
            {
                // No household ID in the file: a new Person gets a Household of their own. Persons are never grouped by surname or address.
                household = new Household { Name = targetName.Length > 0 ? targetName : lastName, Address = Blank(targetAddress) };
                context.Households.Add(household);
                met[household] = (false, false);
                return household;
            }

            if (!met.ContainsKey(household))
            {
                var nameChanged = Maps(StandardImportField.HouseholdName) && targetName.Length > 0 && !string.Equals(household.Name, targetName, StringComparison.Ordinal);
                var addressChanged = Maps(StandardImportField.Address) && !string.Equals(household.Address ?? "", targetAddress, StringComparison.Ordinal);
                if (nameChanged)
                {
                    household.Name = targetName;
                }

                if (addressChanged)
                {
                    household.Address = Blank(targetAddress);
                }

                met[household] = (nameChanged, addressChanged);
            }

            return household;
        }

        // ---- Each usable row is a new Person or a match.
        var unplaced = new List<string>();
        foreach (var r in usable)
        {
            var row = table.Rows[r];
            var sourceId = Cell(row, StandardImportField.SourcePersonId);
            var first = Cell(row, StandardImportField.FirstName);
            var last = Cell(row, StandardImportField.LastName);
            var statusText = Cell(row, StandardImportField.MembershipStatus);

            int? statusId = null;
            if (storedStatusValues.TryGetValue(statusText, out var storedId) && statuses.Any(s => s.Id == storedId))
            {
                statusId = storedId;
            }
            else if (statuses.FirstOrDefault(s => string.Equals(s.Name, statusText, StringComparison.OrdinalIgnoreCase)) is { } named)
            {
                statusId = named.Id;
                plan.StatusValuesToRemember[statusText] = named.Id;
            }
            else if (chosenStatusValues.TryGetValue(statusText, out var chosenId) && statuses.Any(s => s.Id == chosenId))
            {
                statusId = chosenId;
                plan.StatusValuesToRemember[statusText] = chosenId;
            }
            else if (!unplaced.Contains(statusText, StringComparer.OrdinalIgnoreCase))
            {
                unplaced.Add(statusText);
            }

            if (personBySourceId.TryGetValue(sourceId, out var person))
            {
                if (openFlags.TryGetValue(person.Id, out var reappeared))
                {
                    plan.FlagsToClear.Add(reappeared);
                }

                var changed = new List<string>();
                if (Maps(StandardImportField.FirstName) && person.FirstName != first)
                {
                    person.FirstName = first;
                    changed.Add(ImportWords.FirstName);
                }

                if (Maps(StandardImportField.LastName) && person.LastName != last)
                {
                    person.LastName = last;
                    changed.Add(ImportWords.LastName);
                }

                if (Maps(StandardImportField.Phone) && (person.Phone ?? "") != Cell(row, StandardImportField.Phone))
                {
                    person.Phone = Blank(Cell(row, StandardImportField.Phone));
                    changed.Add(ImportWords.Phone);
                }

                if (Maps(StandardImportField.Email) && (person.Email ?? "") != Cell(row, StandardImportField.Email))
                {
                    person.Email = Blank(Cell(row, StandardImportField.Email));
                    changed.Add(ImportWords.Email);
                }

                if (Maps(StandardImportField.BirthDate) && person.BirthDate != BirthDateOf(row))
                {
                    person.BirthDate = BirthDateOf(row);
                    changed.Add(ImportWords.BirthDate);
                }

                var household = Resolve(row, person, last);
                if (!ReferenceEquals(household, person.Household))
                {
                    person.Household = household;
                    changed.Add(ImportWords.Household);
                }

                var (nameChanged, addressChanged) = met[household];
                if (nameChanged)
                {
                    changed.Add(ImportWords.HouseholdName);
                }

                if (addressChanged)
                {
                    changed.Add(ImportWords.Address);
                }

                if (statusId is { } newStatus && person.MembershipStatusId != newStatus)
                {
                    person.MembershipStatusId = newStatus;
                    person.MembershipStatusSetOn = today;
                    changed.Add(ImportWords.MembershipStatus);
                }

                foreach (var (index, _, _) in customColumns)
                {
                    var definition = customOf[index];
                    var value = row[index];
                    customValues.TryGetValue((person.Id, definition.Id), out var held);
                    if (value.Length == 0)
                    {
                        if (held is not null)
                        {
                            context.CustomFieldValues.Remove(held);
                            changed.Add(definition.Name);
                        }
                    }
                    else if (held is null)
                    {
                        context.CustomFieldValues.Add(new CustomFieldValue { Person = person, CustomFieldDefinition = definition, Value = value });
                        changed.Add(definition.Name);
                    }
                    else if (held.Value != value)
                    {
                        held.Value = value;
                        changed.Add(definition.Name);
                    }
                }

                if (changed.Count > 0)
                {
                    plan.ChangedPersons.Add(new PlannedChange(person, changed));
                }
            }
            else
            {
                var household = Resolve(row, null, last);
                var created = new Person
                {
                    FirstName = first, LastName = last, SourceSystemId = sourceSystem.Id, SourcePersonId = sourceId, Household = household,
                    MembershipStatusId = statusId ?? 0, MembershipStatusSetOn = today,
                    Phone = Blank(Cell(row, StandardImportField.Phone)), Email = Blank(Cell(row, StandardImportField.Email)),
                    BirthDate = Maps(StandardImportField.BirthDate) ? BirthDateOf(row) : null,
                };
                context.Persons.Add(created);
                foreach (var (index, _, _) in customColumns.Where(c => row[c.Index].Length > 0))
                {
                    context.CustomFieldValues.Add(new CustomFieldValue { Person = created, CustomFieldDefinition = customOf[index], Value = row[index] });
                }

                plan.NewPersons.Add((created, $"{first} {last}"));
            }
        }

        plan.UnplacedStatusValues.AddRange(unplaced);

        // ---- Everyone the file does not list at all. A row that cannot be used still lists its person, so a bad row never makes someone look missing.
        foreach (var person in persons.Where(p => !p.IsDeleted && !rowsById.ContainsKey(p.SourcePersonId)))
        {
            plan.NoLongerPresent.Add(person);
            if (openFlags.TryGetValue(person.Id, out var flag))
            {
                plan.OpenFlagsByPerson[person.Id] = flag;
            }
        }

        return plan;
    }

    private static string? Blank(string value) => value.Length == 0 ? null : value;

    /// <summary>Reads a birth date: year-month-day, or the month/day/year an American export writes. A blank cell is no date.</summary>
    private static bool TryReadBirthDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text.Trim(), ["yyyy-MM-dd", "M/d/yyyy"], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date);
}
