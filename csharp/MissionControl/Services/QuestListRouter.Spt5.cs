using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Callbacks;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.HttpResponse;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Servers;

namespace MissionControl.Services;

// A string route would replace SPT 5's streamed response with empty output.
// Filter the existing list once. Repeating GetClientQuests can advance story quests.
[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public sealed class QuestListRouter(
    QuestSelectionService selection,
    ProfileStateStorage storage,
    ISptLogger<QuestListRouter> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        ListPatch.Install(this);
        return Task.CompletedTask;
    }

    private async ValueTask<StreamedJsonBody> Filter(ValueTask<StreamedJsonBody> response, MongoId sessionId)
    {
        var body = await response;
        if (body.Payload is not GetBodyResponseData<List<Quest>> { Data: { Count: > 0 } quests })
            return body;

        try
        {
            var key = sessionId.ToString();
            var state = storage.Load(key);
            var picks = selection.Run(sessionId, state, quests);
            var visible = picks.VisibleIds;
            visible.UnionWith(picks.ExemptIds);
            storage.Save(key, state);

            var total = quests.Count;
            quests.RemoveAll(q => q.SptStatus == QuestStatusEnum.AvailableForStart && !visible.Contains(q.Id.ToString()));
            logger.Info($"[MissionControl] Showing {quests.Count}/{total} quests, {state.SelectedQuestIds.Count} selected offers.");
        }
        catch (Exception ex)
        {
            logger.Error("[MissionControl] Could not filter the streamed quest list.", ex);
        }
        return body;
    }

    private sealed class ListPatch : AbstractPatch
    {
        private static QuestListRouter router = null!;

        internal static void Install(QuestListRouter instance)
        {
            router = instance;
            new ListPatch().Enable();
        }

        protected override MethodBase GetTargetMethod() =>
            typeof(QuestCallbacks).GetMethod(nameof(QuestCallbacks.ListQuests))!;

        [PatchPostfix]
        public static void Postfix(MongoId __2, ref ValueTask<StreamedJsonBody> __result) =>
            __result = router.Filter(__result, __2);
    }
}
