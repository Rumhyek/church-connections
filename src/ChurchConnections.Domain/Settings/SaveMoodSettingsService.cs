using ChurchConnections.Abstractions.Settings;
using ChurchConnections.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace ChurchConnections.Domain.Settings;

/// <summary>
/// Saves the Mood section. See <see cref="ISaveMoodSettingsService"/>. There are always five faces, so the Anchors are
/// reworded in place and never added or removed. Saving with no Kind offering Mood is allowed: the page warns instead.
/// </summary>
/// <param name="authorize">Asks whether the current Login may change Settings.</param>
/// <param name="contexts">Makes the context.</param>
public sealed class SaveMoodSettingsService(IAuthorizeActionProcessor authorize, IDbContextFactory<ChurchConnectionsContext> contexts) : ISaveMoodSettingsService
{
    /// <inheritdoc />
    public async Task<SaveSettingsResult> SaveAsync(MoodSettingsDraft draft, CancellationToken cancellationToken = default)
    {
        await authorize.RequireChangeSettingsAsync(cancellationToken);
        await using var context = await contexts.CreateDbContextAsync(cancellationToken);

        var problems = new List<string>();
        var anchors = (draft.Anchors ?? []).Select(a => (a ?? "").Trim()).ToList();
        if (anchors.Count != MoodSettings.FaceCount)
        {
            problems.Add($"There are always {MoodSettings.FaceCount} faces, each with its own Anchor.");
        }
        else if (anchors.Any(a => a.Length == 0))
        {
            problems.Add("Give every face an Anchor in a few words.");
        }

        var kinds = await context.Kinds.ToListAsync(cancellationToken);
        var offering = (draft.KindIdsOfferingMood ?? []).Distinct().ToList();
        if (offering.Any(id => kinds.All(k => k.Id != id)))
        {
            problems.Add("One of the Kinds is no longer on the list.");
        }

        if (problems.Count > 0)
        {
            return new SaveSettingsResult(problems);
        }

        var rows = await context.MoodAnchors.ToListAsync(cancellationToken);
        for (var face = 1; face <= MoodSettings.FaceCount; face++)
        {
            var row = rows.SingleOrDefault(r => r.Face == face);
            if (row is null)
            {
                context.MoodAnchors.Add(new MoodAnchor { Face = face, Phrase = anchors[face - 1] });
            }
            else
            {
                row.Phrase = anchors[face - 1];
            }
        }

        foreach (var kind in kinds)
        {
            kind.OffersMood = offering.Contains(kind.Id);
        }

        await context.SaveChangesAsync(cancellationToken);
        return new SaveSettingsResult([]);
    }
}
