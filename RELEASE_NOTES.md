# Adventurers’ Guild 1.7.1

Appoint a guild representative, post gold-backed commissions, and take requests from named residents. Enrolled adventurers sign in person and travel to their assignments. Companion Party adds personal rewards and combat on loaded tiles.

- The guild processes open work separately from the historical ledger. The Journal displays twelve records per page, and completed deliveries release stored cargo data. Existing saves retain the full contract history.
- After loading a world, Companion Party checks previous reward receipts once. The guild retries undelivered rewards every in-game hour.
- The supply picker offers goods available this season. Commissioned searches stay in the selected biome and hunts stay on the posted tile. The guild checks the recipient and reserved adventurer again before taking a deposit.
- Players keep their earned reward if a parcel recipient disappears after delivery or a rescued adventurer later fails the original assignment. The guild arranges assistance when a rescue falls through so the stranded adventurer can resume work.
- A failed Companion Party transfer leaves the undelivered goods at the counter for collection.
- Residents prioritize current assignments in conversation, and the Journal updates its instructions after delivery and escort handoffs.

Requires Silverpine with BepInEx 5 and Silverpine Modding Tools 1.13.0 or later. Extract the release ZIP into the game directory or place the standalone DLL in `BepInEx/plugins/AdventurersGuild/`. [Modding Tools releases](https://github.com/Silverpine-Modding/Silverpine-Saelac-Modding-Tools/releases/latest)
