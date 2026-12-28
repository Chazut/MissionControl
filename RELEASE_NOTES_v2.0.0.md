# MissionControl 2.0.0 | Quest slots for SPT 5.0 and 4.1

MissionControl now supports SPT 5.0 alongside 4.1. Both builds share the same quest selection rules, prestige limits and reroll system.

## What's new on SPT 5

- **Trader conversations respect your slots.** If you have one quest in progress and a three-slot limit, talking to another trader can fill the two open slots. It won't give you a second list of unrestricted offers.
- **Story progression stays separate.** MissionControl filters the list the server already prepared and leaves story chapters and hidden tasks alone.
- **Rerolls work from the Tasks screen.** Buy the Mission Reroll - Uplink to refresh your offers. You keep the quests you've already accepted.

On both versions, **Therapist** sells the uplink at **loyalty level 1** for **50,000 ₽** by default. Existing vendor choices are preserved. You can change the vendor, price, three-slot limit and prestige bonuses in the SPT server web UI under **MissionControl**.

## Installing or upgrading

Choose `MissionControl-2.0.0-SPT-4.1.zip` or `MissionControl-2.0.0-SPT-5.0.zip` for your installation. Stop the server and game, then extract both folders next to `EscapeFromTarkov.exe`. Update the client and server DLLs together.

On an existing installation, keep `config/` and `data/` under `SPT_Runtime/user/mods/MissionControl/`. New installations get the default settings automatically.
