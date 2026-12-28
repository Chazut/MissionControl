using System;
using System.Collections.Generic;
#if SPT5
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using QuestTemplates = Il2CppSystem.Collections.Generic.List<EFT.Quests.QuestTemplate>;
#else
using QuestTemplates = System.Collections.Generic.List<EFT.Quests.QuestTemplate>;
#endif
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Logging;
using EFT;
using EFT.InventoryLogic;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;

namespace MissionControl.Client;

[BepInPlugin(Plugin.PluginGuid, "MissionControl Client", "2.0.0")]
#if SPT5
[BepInDependency("com.sptushonka.core")]
public sealed class Plugin : BasePlugin
#else
public sealed class Plugin : BaseUnityPlugin
#endif
{
    internal const string PluginGuid = "com.chazut.missioncontrol";
    internal static ManualLogSource ClientLog;

#if SPT5
    public override void Load()
    {
        ClientLog = Log;
#else
    private void Awake()
    {
        ClientLog = Logger;
#endif
        try { UplinkIcon.Load(); }
        catch (Exception ex) { ClientLog.LogWarning($"Could not load the uplink icon: {ex.Message}"); }
#if SPT5
        new RerollPurchasePatch().Enable();
        UplinkIcon.InstallPatches();
        ModulePatch.Summarise("MissionControl Client");
#else
        new Harmony(PluginGuid).PatchAll();
#endif
    }
}

// EFT calls this for every successful trader purchase, even with wishlist notifications off.
#if SPT5
internal sealed class RerollPurchasePatch : ModulePatch
#else
[HarmonyPatch(typeof(TraderDealScreen), nameof(TraderDealScreen.TryShowWishlistPurchaseNotification))]
internal static class RerollPurchasePatch
#endif
{
    private static int latestPurchase;

#if SPT5
    protected override MethodBase GetTargetMethod() =>
        AccessTools.DeclaredMethod(typeof(TraderDealScreen), nameof(TraderDealScreen.TryShowWishlistPurchaseNotification));

    [PatchPostfix]
    private static void Postfix(Item item, TraderDealScreen __instance)
        => OnPurchase(item, __instance._questController);
#else
    private static void Postfix(Item item, QuestController ____questController)
        => OnPurchase(item, ____questController);
#endif

    private static void OnPurchase(Item item, QuestController questController)
    {
        if (item?.TemplateId.ToString() != UplinkIcon.TemplateId)
            return;
#if SPT5
        // A cached IL2CPP wrapper can expose only the field's declared base type.
        var controller = questController?.TryCast<QuestControllerClientBackend>();
#else
        var controller = questController as QuestControllerClientBackend;
#endif
        if (controller == null) return;

        _ = RefreshAsync(controller, ++latestPurchase);
    }

    private static async Task RefreshAsync(QuestControllerClientBackend controller, int purchase)
    {
        try
        {
            var book = controller.Quests;
#if SPT5
            var lifetime = book._unsubscriber.CancellationToken;
            var templates = await controller.Session.RequestQuestsTemplates(withCompleted: true).AsManaged();
            MainThread.Post(() =>
            {
                try
                {
                    if (purchase == latestPurchase && !lifetime.IsCancellationRequested)
                        Apply(controller, book, templates);
                }
                catch (Exception ex) { ReportFailure(ex); }
            });
#else
            var lifetime = book.compositeDisposable.CancellationToken;
            var templates = await controller.iQuestSession.RequestQuestsTemplates(withCompleted: true);
            if (purchase == latestPurchase && !lifetime.IsCancellationRequested)
                Apply(controller, book, templates);
#endif
        }
        catch (Exception ex) { ReportFailure(ex); }
    }

    private static void Apply(QuestControllerClientBackend controller, QuestBook book, QuestTemplates templates)
    {
        if (templates == null)
            throw new InvalidOperationException("The quest list response was null.");

        var offeredIds = new HashSet<string>();
        foreach (var template in templates) offeredIds.Add(template.Id);
#if SPT5
        var newOffers = new HashSet<string>(offeredIds);
#endif
        var global = ConditionalTemplatesStorage.Instance.GlobalQuestTemplates;
        int withdrawn = 0;
        var previous = new List<Quest>(book.Count);
        for (int i = 0; i < book.Count; i++) previous.Add(book[i]);
        foreach (var quest in previous)
        {
#if SPT5
            newOffers.Remove(quest.Id);
#endif
            if (offeredIds.Contains(quest.Id)) continue;
            if (quest.QuestStatus != EQuestStatus.AvailableForStart || quest.Template == null ||
#if SPT5
                quest.Template.TryCast<RepeatableQuestTemplate>() != null ||
#else
                quest.Template is RepeatableQuestTemplate ||
#endif
                !global.Contains(quest.Template))
                continue;

            // Ordinary trader offers live in global templates. RemoveQuestTemplate targets daily quests.
            global.Remove(quest.Template);
            book.Remove(quest);
            quest.Dispose();
            withdrawn++;
        }

        book.AddTemplates(templates);
        // Trader portraits and the open Tasks list listen to OnConditionalStatusChanged.
        // Adding an already-available template does not raise that event.
#if SPT5
        // SPT 5 listeners receive the specific quest. Notify them only for new offers.
        for (int i = 0; i < book.Count; i++)
        {
            var added = book[i];
            if (added.QuestStatus == EQuestStatus.AvailableForStart && newOffers.Contains(added.Id))
                controller.OnConditionalStatusChangedField?.Invoke(added);
        }
#else
        controller.action_0?.Invoke();
#endif
        Plugin.ClientLog.LogInfo($"Reroll refreshed trader tasks ({withdrawn} withdrawn).");
    }

    private static void ReportFailure(Exception ex) =>
        Plugin.ClientLog.LogWarning($"Could not refresh trader tasks after the reroll: {ex.Message}");
}
