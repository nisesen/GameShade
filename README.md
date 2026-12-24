# GameShade

![The portrait screen on the left goes from showing a chat window to solid black when the racing game on the right gains focus.](docs/gameshade.svg)

GameShade covers your portrait monitor with a black window while you play on your main screen. Alt+Tab to another app and your desktop comes back. Switch back to the game and the screen goes black again.

The monitor stays on, so your windows stay where you put them.

## Get started

1. [Download GameShade for Windows x64](https://github.com/nisesen/GameShade/releases/latest/download/GameShade-win-x64.zip).
2. Right-click the ZIP, choose **Extract All**, and give it its own folder, like `Documents\GameShade`.
3. Double-click `GameShade.exe`. Look for the blue monitor with a moon in the system tray. You might need to click the arrow next to the clock.
4. Start a game on your main monitor. Try Alt+Tab to check that the other screen comes back.

GameShade expects a **landscape main display** and **one portrait display**. If you need to change that, open **Settings > System > Display** in Windows. The display numbers don't matter.

## While you're playing

- **Click the black screen** to take a look without leaving the game. The first click only uncovers the screen. It stays visible until you switch windows.
- **Press Ctrl+Alt+Shift+B** to pause or resume GameShade. Double-clicking the tray icon does the same thing.

## If a game gets missed

GameShade checks your Steam libraries and the default EA Games and Origin folders. For other games, right-click the tray icon, choose **Add a game**, and select the game's `.exe` file. Pick the game itself instead of its launcher.

If an ordinary app triggers the black screen, use **Ignore an app**. If you've just added a Steam library, choose **Reload game list**.

## Start with Windows

Press **Win+R**, type `shell:startup`, and press Enter. Use the right mouse button to drag `GameShade.exe` into that folder. When you let go, choose **Create shortcuts here**.

To uninstall, choose **Exit GameShade** from the tray menu, remove the shortcut if you made one, and delete the extracted folder. Your custom game lists are in that folder too.

## Build from source

Run `.\build.cmd` from the project folder on 64-bit Windows. It uses the .NET Framework C# compiler and writes `dist\GameShade.exe`.

## License

[MIT](LICENSE)
