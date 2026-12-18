# Outstanding Windows defects

## Intermittent movement slowdown after Ctrl+L loading

**Status: Deferred.**

After loading slot 2 with Ctrl+L during gameplay, holding an arrow key can result in extremely slow movement and a single unidentified soft ding. Switching away from Treasure Hunt with Alt+Tab and returning restores normal movement. Loading through the game menu has worked normally in manual testing.

One diagnostic run recorded 336 Up Arrow key-down/key-up pairs no more than two milliseconds apart before switching away. The messages reached the main game window, but DirectInput frequently reported the held key as released. Window focus and timer execution remained normal, and the input lock stayed clear. After Alt+Tab, the key produced regular repeat messages and movement returned to its normal pace.

The source of the soft ding and the cause of the abnormal key events remain unconfirmed. It is undetermined whether the behaviour predates the Windows corrections or is a regression. The four trace logs and the diagnostic-only patch were archived outside the source tree in the local `TreasureHunt-KeyboardDiagnostics-Archive` folder.

## Collected health packs can reappear prematurely

**Status: Corrected and tested.**

Collecting a supply-room health pack clears its visible map tile but leaves the underlying terrain tile as a health pack. When a guard walks away from that square, the terrain entry is restored and the same health pack can be collected again before the next scheduled restock.

Reproduced using the compiled gameplay routines in public 4.47 and the current Windows development build. This occupancy and collection defect is independent of the TH-04 supply restocking timer.

Collection now clears both map layers using the existing replacement routine. Native regression tests verified that guard movement and death cannot restore a collected pack prematurely, and that the scheduled refill works. The maintainer accepted the correction after successful interactive gameplay and mission completion. Further gameplay and difficulty-level testing may reveal additional defects.

## Supply restocking can overwrite living guard markers

**Status: Confirmed, pending correction.**

The supply-room restock writes health-pack tiles to both the visible and underlying maps, including squares occupied by living guards. This overwrites their visible occupancy markers. The current opponent index can still retain the living guards at their actual coordinates.

Reproduced in both public 4.47 and the current Windows development build. A correction must preserve the underlying health pack and any legitimate living occupant.
