<img src="branding/mission-control.svg" width="88" alt="MissionControl uplink" />

# MissionControl

Plan your next SPT raid around a handful of quests. MissionControl starts you with **3 quest slots** and randomly fills them from the quests you've unlocked. Your selection carries over between raids and server restarts.

## Quick start

1. Pick the [release ZIP](https://github.com/Chazut/MissionControl/releases) for **SPT 4.1.x** or **SPT 5.0.x**. Stop the game and server, then extract both folders next to `EscapeFromTarkov.exe`. For a shared server, install the server mod on the host and the client plugin on each playing client.
2. Start the server and game. Open a trader's **Tasks** tab to see your quests.
3. To change the defaults, open **MissionControl** in the SPT server web UI (`/missioncontrol`).

When updating, replace both DLLs together. Keep the existing `config/` and `data/` folders under `SPT_Runtime/user/mods/MissionControl/`. The server writes the default configuration on first launch.

## How quest slots work

With 3 slots and 1 quest in progress, you can see up to 2 new offers. Finish a quest and another unlocked one fills its slot. Existing profiles keep every accepted quest, even if the list is already over the limit. A failed quest that you can restart keeps its slot.

- **Prestige** adds one slot per level by default, from 4 at P1 to 9 at P6.
- **Vanilla and modded quests** share the limit. Daily and weekly tasks are extra by default.
- **Story chapters and trader unlocks** follow their usual requirements. This includes the quests that unlock Jaeger and VisitAPI's Tour. BTR Driver quests and Keeper's Word are excluded from random picks.

## Reroll your offers

By default, **Therapist** sells the **Mission Reroll - Uplink** at **loyalty level 1** for **50,000 ₽**. The purchase refreshes the open Tasks tab immediately. If all 3 slots are tied up in quests you'd like to save for later, you keep all 3 and can get up to 3 fresh offers.

## Web settings

In the web UI you can set the number of slots at each prestige, choose whether modded quests or accepted daily and weekly tasks use a slot, and pick traders whose quests always stay visible. You can also change who sells the uplink and its price.

Slot limits and repeatable task counting apply on the next quest refresh. Restart the server for other settings to take effect.

## Build and test

Both builds use the same source tree. SPT 4.1 uses the Mono client and a JSON quest list. SPT 5 uses the IL2CPP client and filters the streamed list in place. Launch SPT 5 once to generate the client references. Use the .NET 10 SDK from the repository root and adjust both paths.

```powershell
foreach ($target in @{'4.1'='D:\Games\SPT-4.1'; '5.0'='D:\Games\SPT5'}.GetEnumerator()) {
    $game = $target.Value
    $options = @('-c', 'Release', "-p:SPTVersion=$($target.Key)", "-p:GameRoot=$game", "-p:SPT_DIR=$game\SPT_Runtime", '-p:DeployMod=false')
    dotnet build csharp/MissionControl.Client @options
    if ($LASTEXITCODE) { throw 'Client build failed' }
    $bin = if ($target.Key -eq '5.0') { 'bin/5.0/Release' } else { 'bin/Release' }
    dotnet run --project tests/MissionControl.Checks @options -- "csharp/MissionControl.Client/$bin/MissionControl.Client.dll"
    if ($LASTEXITCODE) { throw 'Server build or checks failed' }
}
```

The checks build the server and verify slot allocation, rerolls, quest exemptions, version ranges and the client loader. Use the DLLs from each project's matching output folder. The server DLL is in the `net10.0` subfolder.

Thanks to pngv for suggesting prestige-based quest limits.

[Release notes for 2.0.0](RELEASE_NOTES_v2.0.0.md) · [Report an issue](https://github.com/Chazut/MissionControl/issues) · [MIT license](LICENSE)
