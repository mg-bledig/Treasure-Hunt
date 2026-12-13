# Outstanding Windows defects

## Intermittent movement slowdown after Ctrl+L loading

**Status: Deferred.**

After loading slot 2 with Ctrl+L during gameplay, holding an arrow key can result in extremely slow movement and a single unidentified soft ding. Switching away from Treasure Hunt with Alt+Tab and returning restores normal movement. Loading through the game menu has worked normally in manual testing.

One diagnostic run recorded 336 Up Arrow key-down/key-up pairs no more than two milliseconds apart before switching away. The messages reached the main game window, but DirectInput frequently reported the held key as released. Window focus and timer execution remained normal, and the input lock stayed clear. After Alt+Tab, the key produced regular repeat messages and movement returned to its normal pace.

The source of the soft ding and the cause of the abnormal key events remain unconfirmed. It is undetermined whether the behaviour predates the Windows corrections or is a regression. The four trace logs and the diagnostic-only patch were archived outside the source tree in the local `TreasureHunt-KeyboardDiagnostics-Archive` folder.
