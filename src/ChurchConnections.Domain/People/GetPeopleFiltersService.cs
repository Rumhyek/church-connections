using ChurchConnections.Abstractions.People;

namespace ChurchConnections.Domain.People;

/// <summary>
/// Gets what the People page's chips need. It reads the same <see cref="PeopleDirectory"/> as <see cref="GetPeopleListService"/>
/// and counts the same Persons, so a chip's number is the number of Persons the chip lists. See <see cref="IGetPeopleFiltersService"/>.
/// </summary>
/// <param name="directory">Loads the directory.</param>
public sealed class GetPeopleFiltersService(ILoadPeopleDirectoryProcessor directory) : IGetPeopleFiltersService
{
    /// <inheritdoc />
    public async Task<PeopleFilters> GetAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        var loaded = await directory.LoadAsync(cancellationToken: cancellationToken);
        var listed = loaded.Persons.Where(p => includeInactive || p.CountsAsActive).ToList();

        return new PeopleFilters(
            listed.Count(p => p.IsUncovered),
            listed.Count(p => p.IsUpForReview),
            loaded.CanSeeImportFlags ? listed.Count(p => p.IsFlaggedByImport) : null,
            loaded.MembershipStatuses
                .Where(s => !s.IsDeleted && (includeInactive || s.CountsAsActive))
                .Select(s => new PeopleFilterChoice(s.Id, s.Name, listed.Count(p => p.MembershipStatusId == s.Id)))
                .ToList(),
            loaded.CircumstanceTypes
                .Select(t => new PeopleFilterChoice(t.Id, t.Name, listed.Count(p => p.Circumstances.Any(c => c.TypeId == t.Id))))
                .ToList(),
            loaded.Teams
                .Select(t => new PeopleFilterChoice(t.Id, t.Name, listed.Count(p => p.CaregiverTeamIds.Contains(t.Id))))
                .ToList());
    }
}
