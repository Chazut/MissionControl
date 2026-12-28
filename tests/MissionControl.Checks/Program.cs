using System.Text.Json.Nodes;
using MissionControl.Mod;
using MissionControl.Models;
using MissionControl.Services;
using Mono.Cecil;

int checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidDataException(name);
    checks++;
}

#if SPT5
const string target = "5.0.0", other = "4.1.7", loader = "BepInEx.Unity.IL2CPP.BasePlugin";
#else
const string target = "4.1.7", other = "5.0.0", loader = "BepInEx.BaseUnityPlugin";
#endif
var metadata = new MissionControlMetadata();
var server = typeof(SlotManager).Assembly;
var release = server.GetName().Version!.ToString(3);
Check(metadata.Version.ToString() == release, "Server release metadata");
Check(metadata.SptVersion.IsSatisfied(target) && !metadata.SptVersion.IsSatisfied(other), "Server SPT range");
Check(server.GetReferencedAssemblies().Single(x => x.Name == "SPTarkov.Server.Core").Version!.Major ==
      Version.Parse(target).Major, "Server SPT references");
Check(metadata.HomePage == "/missioncontrol", "Server web editor");
using var client = ModuleDefinition.ReadModule(args.Single());
var plugin = client.GetType("MissionControl.Client.Plugin");
Check(plugin.BaseType.FullName == loader, "BepInEx runtime");
var attribute = plugin.CustomAttributes.Single(a => a.AttributeType.Name == "BepInPlugin");
Check(metadata.ModGuid == "com.chazut.missioncontrol", "Server GUID matches the Forge listing");
Check((string)attribute.ConstructorArguments[0].Value == metadata.ModGuid, "Client GUID matches the server GUID");
Check((string)attribute.ConstructorArguments[2].Value == release &&
      client.Assembly.Name.Version.ToString(3) == release, "Client release metadata");
Check(client.Resources.Any(r => r.Name == "MissionControl.Uplink.png"), "Reroll item icon");

using var reader = new StreamReader(server.GetManifestResourceStream("MissionControl.DefaultConfig.jsonc")!);
var settings = ConfigDocument.Parse(reader.ReadToEnd()).Settings;
Check(settings.SlotsFor(0) == 3 && settings.SlotsFor(1) == 4 && settings.SlotsFor(6) == 9, "Prestige slots");
Check(!settings.debug && !settings.debug_refresh && !settings.count_repeatable_tasks, "Production defaults");
Check(settings.reroll_traders.SequenceEqual(["Therapist"]) && settings.reroll_cost == 50000, "Default uplink");
Check(ConfigDocument.Parse("{}").Settings.reroll_traders.SequenceEqual(["Therapist"]), "Legacy config without vendors");
Check(ConfigDocument.Parse("""{ "reroll_traders": null }""").Settings.reroll_traders.SequenceEqual(["Therapist"]), "Null vendor list");
Check(ConfigDocument.Parse("""{ "reroll_traders": [] }""").Settings.reroll_traders.Count == 0, "Disabled sales stay disabled");
var custom = ConfigDocument.Parse("""{ "reroll_traders": ["Prapor"], "max_slots": 2 }""").Settings;
Check(custom.reroll_traders.Single() == "Prapor" && custom.SlotsFor(6) == 2, "Existing custom config");

var manager = new SlotManager();
var state = new ProfileState();
var offers = Enumerable.Range(0, 6).Select(i => (id: $"offer-{i}", status: 1)).ToList();
var first = manager.GetVisibleQuestIds(offers, state, 3);
Check(first.Count == 3, "Six unlocked offers use three slots");
Check(manager.GetVisibleQuestIds(offers, state, 3).SetEquals(first), "A refresh preserves picks");
var chosen = first.First();
offers.RemoveAll(x => x.id == chosen);
offers.Add((chosen, 2));
Check(manager.GetVisibleQuestIds(offers, state, 3).SetEquals(first), "An accepted quest still occupies a slot");
Check(state.SelectedQuestIds.Count == 2, "Two new offers remain");
offers.Add(("turn-in", 3));
offers.Add(("restart", 6));
Check(manager.GetVisibleQuestIds(offers, state, 3).SetEquals([chosen, "turn-in", "restart"]), "Full active slots");
state.ExemptQuestIds.AddRange([chosen, "turn-in", "restart"]);
Check(manager.GetVisibleQuestIds(offers, state, 3).Count == 6, "Reroll keeps accepted quests");
Check(manager.GetVisibleQuestIds(offers, state, 3, new HashSet<string> { "daily" }, true).Count == 5,
    "An accepted repeatable can use a slot");
Check(QuestFilterRules.IsStoryOrHidden(new JsonObject { ["isStoryQuest"] = true }) &&
      QuestFilterRules.IsStoryOrHidden(new JsonObject { ["notDisplayedQuest"] = true }) &&
      !QuestFilterRules.IsStoryOrHidden(new JsonObject()), "Story and hidden trader quest exemptions");
Console.WriteLine($"{checks} MissionControl checks passed for {release} on the {target} target.");
