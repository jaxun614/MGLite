# MGLite

A [MonoGame](https://monogame.net) starter project for 2D games that run on **desktop, Android and iOS** from one shared codebase. It comes with LAN multiplayer, 2D lighting, scenes with transitions, saves and a debug UI already wired up, so you can start building your game instead of your plumbing.

MGLite is the game project. The reusable engine code lives in a separate repository, [ZeEngine](https://github.com/jaxun614/ZeEngine1), which is included here as a git submodule.

## What you get

- **Cross-platform heads** for Desktop (DesktopGL), Android and iOS, all sharing one `MGLite.Core` project
- **Scenes** with animated, shader-based transitions
- **LAN multiplayer**: one host, many clients, typed messages, and automatic server discovery on the local network
- **2D deferred lighting**: normal buffer, point lights and shadow hulls
- **Hot-reloadable shaders** (debug builds, desktop)
- Sprites, animation, texture atlases, tilemaps (Tiled) and nine-slice panels
- **Virtual resolution**: write the game for one fixed size and have it scaled to any window or phone, with optional pixel-perfect scaling
- **2D camera** with follow, bounds, zoom, shake and screen-to-world conversion
- **Scene stack** for pause menus, dialogs and other overlays
- **Input actions**: ask for `"Jump"`, not `Keys.Space`. Rebindable keys, gamepad support and **on-screen touch controls** come for free
- **Options screen** (Graphics, Audio, Controls, Gameplay) that actually applies and saves its settings
- A small **menu toolkit** (buttons, toggles, sliders, choices, key bindings) that works with keyboard, gamepad, mouse and touch
- An audio controller
- JSON save and load for players and worlds
- **ImGui** debug UI (desktop only; skipped on Android and iOS)
- A working **network demo scene** you can use as a reference

## Repository layout

```
MGLite.Core/         Shared game code, scenes, content and network messages
MGLite.Desktop/      Windows / macOS / Linux head
MGLite.Android/      Android head
MGLite.iOS/          iOS head
ZeEngine/            Engine (git submodule)
pipeline-references/ MonoGame.Extended content pipeline DLLs
MGLite.slnx          Solution file
.template.config/    `dotnet new` template definition
LICENSE              MIT
```

## Prerequisites

All platforms:

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Git

Optional, only for the platforms you target:

- **Android:** the Android workload (`dotnet workload install android`), the Android SDK, and an emulator or device
- **iOS:** a Mac with Xcode and the iOS workload (`dotnet workload install ios`)

## Getting the code

### Start a new game from the template (recommended)

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Git.

**1. Clone MGLite with the engine.** Run this in the folder where you keep your projects:

```bash
git clone --recurse-submodules https://github.com/jaxun614/MGLite.git
```

**2. Install the template.** Stay in that same folder, the one that *contains* `MGLite`. Don't `cd` into it.

```bash
dotnet new install ./MGLite
```

**3. Create your game.** Replace `MyGame` and `acme` with your game and company names:

```bash
dotnet new mglite -n MyGame --company acme
```

**4. Run it.**

```bash
cd MyGame
dotnet run --project MyGame.Desktop
```

Your game has its own names, app identifiers, network game ID and copy of the engine, so there is no submodule to manage. Open `MyGame.slnx` to start working.

You only need steps 1 and 2 once. For your next game, start at step 3.

#### If something goes wrong

| Message | Fix |
| --- | --- |
| `./MGLite is not supported` | The path wasn't found. Run step 2 from the folder that contains `MGLite`. |
| `No templates were found` | Check that `MGLite/.template.config/template.json` exists. |
| `is already installed` | Reinstall with `dotnet new install ./MGLite --force`. |

> Don't use GitHub's **Download ZIP** or **Use this template** buttons. They leave out submodules, so `ZeEngine/` would be empty.

### Work on MGLite itself

The engine is a submodule, so clone with `--recurse-submodules`:

```bash
git clone --recurse-submodules https://github.com/jaxun614/MGLite.git
cd MGLite
```

If you already cloned without it (the `ZeEngine/` folder will be empty), run:

```bash
git submodule update --init --recursive
```

## Running

### Desktop

```bash
dotnet run --project MGLite.Desktop
```

### Android

Start an emulator (replace the AVD name with yours), confirm it is visible, then build and run:

```bash
emulator -avd Pixel_API36 -no-snapshot-save
adb devices
dotnet build MGLite.Android -t:Run -f net10.0-android
```

### iOS (simulator)

```bash
xcrun simctl list devices available    # find a device UDID
xcrun simctl boot <UDID>
open -a Simulator

dotnet build MGLite.iOS -t:Run -f net10.0-ios -p:RuntimeIdentifier=iossimulator-arm64
```

To target a specific simulator, add `-p:_DeviceName=:v2:udid=<UDID>`.

### Editing content

Game assets are built by the MonoGame content pipeline from `MGLite.Core/Content/Content.mgcb`. To open the visual content editor:

```bash
dotnet tool restore
dotnet mgcb-editor MGLite.Core/Content/Content.mgcb
```

## Try the network demo

Launch the game and press **N** on the title screen to open the network test scene. Run a second copy of the game (on the same machine or on another device on the same network).

| Key | Action |
| --- | --- |
| `H` | Host a game |
| `J` | Join a host by address |
| `1`–`9` | Pick a game from the on-screen list |
| `WASD` / arrows | Move your avatar |
| `C` | Send a chat message |
| `Space` | Ping |
| `K` | Kick the newest player (host only) |
| `Esc` | Leave the scene |

The scene source is in `MGLite.Core/Scenes/NetworkTestScene.cs`.

## Building blocks

All of these have a working example: open **Camera demo** from the title screen (`C`), and **Options** (`O`).

### Virtual resolution

Write your game for one size and let the engine scale it. It is set up in the `MGLiteGame` constructor:

```csharp
Screen.SetDesignResolution(480, 270, ScreenScaleMode.IntegerFit);   // pixel art
Screen.SetDesignResolution(1080, 720, ScreenScaleMode.Fit);         // the template's default
```

Modes: `Fit` (keep the shape, black bars), `IntegerFit` (whole-number scales only, so pixel art stays sharp), `Stretch`, and `None` (draw straight to the window; delete the line). While a scene draws, `GraphicsDevice.Viewport` and `Core.Screen.Bounds` are the design size. Use `Core.Screen.Bounds` rather than `Viewport.Bounds` in `Update`.

Mouse and touch positions arrive in window pixels. Convert them with `Core.Input.Pointer.VirtualPosition` (or `Core.Input.Mouse.VirtualPosition`). Players can turn on pixel-perfect scaling in the options.

### Camera

```csharp
_camera = new Camera2D { WorldBounds = new Rectangle(0, 0, 2400, 1400) };

_camera.Follow(player.Position, dt);          // Update
_camera.Update(dt);                           // advances the shake
_camera.AddTrauma(0.5f);                      // shake (honours the player's shake options)

sb.Begin(transformMatrix: _camera.GetViewMatrix());   // Draw: everything is now in world coordinates
Vector2 world = _camera.ScreenToWorld(Core.Input.Pointer.VirtualPosition);
```

It also has `Zoom`, `Rotation`, `ZoomAt(point, zoom)`, `PixelSnap`, `VisibleArea` (for culling) and `SnapTo`.

### Scene stack

`Core.ChangeScene(scene)` still replaces everything with a fade. To put something *on top* of the current scene:

```csharp
Core.PushScene(new PauseScene());   // the scene below stops updating and, if the new one is transparent, is still drawn
Core.PopScene();                    // closes the top scene
```

Override `IsTransparent` (draw the scene below), `PausesScenesBelow` (default true) and `UsesTouchControls` on your scene. Pushes and pops requested during `Update` take effect at the end of that update.

### Input actions

Define what the player can do once, with default keys and buttons, in `MGLite.Core/GameActions.cs`:

```csharp
map.Define("Jump", "Jump", InputBinding.Key(Keys.Space), InputBinding.Pad(Buttons.A));
```

Then ask for the action anywhere:

```csharp
var actions = Core.Input.Actions;
if (actions.WasPressed("Jump")) ...
Vector2 move = actions.GetVector("MoveLeft", "MoveRight", "MoveUp", "MoveDown");   // keyboard or analog stick
```

Every action you define appears in **Options > Controls** and can be rebound; changes are saved. Menus use their own fixed actions (`UiActions`), so a player can never rebind themselves out of the menus.

### Touch controls

`GameActions.ConfigureTouchControls` lays out an on-screen stick and buttons that feed the same actions, so gameplay code needs no touch-specific logic. They show on touch devices in scenes whose `UsesTouchControls` is true, and the player can resize or hide them in the options. To try them on a desktop, set `input.Touch.EmulateWithMouse = true` in `MGLiteGame.ConfigureInput` (the mouse acts as a finger).

For menus and clicking, use `Core.Input.Pointer` (mouse or finger, ignoring fingers that are on the touch controls).

### Options

The settings live in `ZeEngine/GameOptions.cs` and are saved to `options.json` next to your player and world saves (folder named after your game's title; override with `SaveManager.GameName`). On startup and on every change they are applied for you:

| Group | What it does |
| --- | --- |
| Graphics | window mode, resolution, VSync, frame limit, pixel-perfect scaling, FPS counter |
| Audio | master, music and sound-effect volume, mute when unfocused |
| Controls | mouse sensitivity, invert Y, vibration, stick deadzone, touch controls, key bindings |
| Gameplay | game speed (`Core.TimeScale`), screen shake, plus difficulty, auto pickup, etc. for you to read from `Core.Options` |

To add a setting: add a property to `GameOptions`, then a row in `MGLite.Core/Scenes/OptionsScene.cs`.

## Making it your own

1. **Rename the game.** If you used `dotnet new mglite -n MyGame` this is already done. Otherwise change the title in `MGLiteGame` (`base("MGLite", 1080, 720, false)`), and update the app names and identifiers in the Android and iOS projects.
2. **Set your game ID.** In `MGLite.Core/Net/GameMessages.cs`, change `GameId` (`dotnet new` sets it for you). Hosts and clients with different IDs refuse to connect, which keeps different games from talking to each other.
3. **Add your own messages.** A message is a small class that writes and reads its fields in the same order. Give it an id of **16 or higher** (0–15 are reserved by the engine) in `GameMessages.Register`:

   ```csharp
   public sealed class PositionMessage : INetMessage
   {
       public int PlayerId;
       public float X, Y;

       public void Write(NetWriter w) { w.Write(PlayerId); w.Write(X); w.Write(Y); }
       public void Read(NetReader r)  { PlayerId = r.ReadInt32(); X = r.ReadSingle(); Y = r.ReadSingle(); }
   }

   net.Register<PositionMessage>(16);
   Core.Network.On<PositionMessage>((from, msg) => { /* update game state */ });
   ```

4. **Replace the scenes.** `TitleScene` is the entry point set in `MGLiteGame.LoadContent` via `ChangeScene(...)`. Derive your own scenes from `ZeEngine.Scenes.Scene`.
5. **Define your actions.** Edit `GameActions.cs` for your game's controls and touch layout.

Network handlers run on the game thread, so they can touch game state directly. For the full networking API (peer ids, relaying, kicking, timeouts, discovery), see the [ZeEngine README](https://github.com/jaxun614/ZeEngine1).

## Tests

The engine's tests cover networking (real sockets on localhost), entities and grids, and the virtual screen, camera, input actions, touch controls, options and menu items:

```bash
dotnet test ZeEngine/ZeEngine.Tests
```

## Troubleshooting

- **Build errors about missing `ZeEngine` files:** the submodule is not checked out. Run `git submodule update --init --recursive`.
- **Stale iOS builds:** clear old output and restore again:

  ```bash
  rm -rf MGLite.iOS/bin MGLite.iOS/obj MGLite.Core/bin MGLite.Core/obj
  rm -rf ZeEngine/bin ZeEngine/obj
  dotnet restore MGLite.iOS -p:RuntimeIdentifier=iossimulator-arm64
  dotnet build MGLite.iOS -f net10.0-ios -p:RuntimeIdentifier=iossimulator-arm64
  ```

- **No debug UI on a phone:** this is expected. ImGui only ships native libraries for desktop, so `Core.ImGuiRenderer` is `null` on Android and iOS. Check `Core.IsImGuiSupported` before using it.

## Limitations

- Networking is TCP and aimed at LAN play. There is no encryption or authentication, and clients talk only to the host (the host can relay between them).
- Messages are capped at 16 KB.

## License

[MIT](LICENSE). Use it for anything, including commercial games. Games you make from the template are yours; keep the license notice if you redistribute the template or engine source itself.
