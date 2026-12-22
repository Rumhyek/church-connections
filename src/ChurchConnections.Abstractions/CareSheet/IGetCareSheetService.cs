namespace ChurchConnections.Abstractions.CareSheet;

/// <summary>
/// Gets everything the Care sheet prints for a Team, already filtered for paper and for the reader's Role. Requires the
/// See Care lists permission. A Committee Team prints one sheet; a Standing Team prints a sheet for each Caregiver in
/// Team order and then a summary. Order, states, Lateness and Suggestions are the rules module's, so the entries and
/// their order are those the Care list and My visits show for the same Team at the same moment. Implemented in Domain by
/// <c>GetCareSheetService</c>.
/// </summary>
/// <remarks>
/// The page draws what it is given: it filters nothing for privacy and orders nothing. A field not marked for print is
/// absent from the result whoever asks, and a Sensitive Reason or Circumstance prints as its neutral label for every
/// reader, because the sheet is made to be left on a table.
/// </remarks>
public interface IGetCareSheetService
{
    /// <summary>Gets the sheets for a Team.</summary>
    /// <param name="teamId">The Team, Committee or Standing.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The sheets, and for a Standing Team with more than one Caregiver the summary.</returns>
    /// <exception cref="ArgumentException">There is no such Team in the church.</exception>
    /// <exception cref="Settings.NotPermittedException">The caller may not see Care lists.</exception>
    Task<PrintedCareSheets> GetAsync(int teamId, CancellationToken cancellationToken = default);
}
