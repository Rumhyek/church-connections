using ChurchConnections.Abstractions.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace ChurchConnections.Tests.Settings;

/// <summary>Every Fine tuning Service refuses anyone who is not an Admin (ADR 0010): a Viewer, a custom Role, and a Team's Coordinator.</summary>
public class FineTuningAuthorizationTests : FineTuningTest
{
    [Fact]
    public async Task Every_Fine_tuning_Service_refuses_a_Viewer_a_custom_Role_and_a_Coordinator()
    {
        var church = await NewChurchAsync();

        foreach (var (who, scope) in await NotAdminsAsync(church))
        {
            var calls = new Dictionary<string, Func<Task>>
            {
                ["get"] = () => scope.GetRequiredService<IGetFineTuningService>().GetAsync(),
                ["preview"] = () => scope.GetRequiredService<IPreviewFineTuningChangeService>().PreviewAsync(FineTuningKeys.SmallSet, [4]),
                ["save"] = () => scope.GetRequiredService<ISaveFineTuningService>().SaveAsync(FineTuningKeys.SmallSet, [4]),
            };

            foreach (var (name, call) in calls)
            {
                var refusal = await Record.ExceptionAsync(call);
                Assert.True(refusal is NotPermittedException, $"{who} calling {name} was not refused.");
            }
        }

        Assert.False((await EntryAsync(church, FineTuningKeys.SmallSet)).IsChanged);
    }
}
