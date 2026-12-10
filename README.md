# Regression Protocol

3D action RPG with a time-loop structure, built in Unity 6.7 LTS (URP).
Design doc: https://claude.ai/artifact/M59cCNt4hLEft2q9uXjTvs

## Milestone 1: Project setup

### 1. Create the Unity project
1. Unity Hub > Projects > New project
2. Editor version: 6000.7.0f1
3. Template: **Universal 3D** (URP)
4. Project name: `RegressionProtocol`
5. Location: for example `D:\Unity\Projects`
6. Create project and wait for the editor to open

### 2. Add the starter files
1. Close the Unity editor
2. Extract this zip into the project root folder (the one that contains `Assets`, `Packages`, `ProjectSettings`)
3. Allow it to merge into the existing `Assets` folder
4. Reopen the project and wait for scripts to compile

### 3. Run the setup tools
1. Top menu: **Regression Protocol > Setup > 1. Create Folder Layout**
2. Top menu: **Regression Protocol > Setup > 2. Create Test Scene**
3. The scene `Assets/_Project/Scenes/TestScene.unity` opens

### 4. Test it
1. Press Play
2. Bottom right shows: `Loop 1 | Day 1/20 | Morning | xx fps`
3. Press the backquote key (`) to open the console
4. Try: `help`, `status`, `next`, `day 12 night`, `regress`, `timescale 0.5`
5. Up/Down arrows cycle history, Tab autocompletes, Esc closes

### 5. Git and LFS
Run in the project root (PowerShell):

```
git init
git lfs install
git add .gitattributes
git commit -m "Add LFS config"
git add .
git commit -m "Milestone 1: project setup, event bus, debug console, test scene"
git branch -M main
git remote add origin https://github.com/Darkness36/regression-protocol.git
git push -u origin main
```

Create the empty `regression-protocol` repo on GitHub first (private is fine, no README).

In Unity: Edit > Project Settings > Editor, confirm **Asset Serialization = Force Text** and **Version Control Mode = Visible Meta Files** (both are Unity 6 defaults).

## What is included

| File | Purpose |
| --- | --- |
| `Scripts/Core/EventBus.cs` | Global publish/subscribe for decoupled systems |
| `Scripts/Core/GameEvents.cs` | Event structs (DayAdvanced, GateCleared, TrustChanged, and others) |
| `Scripts/Core/GameManager.cs` | Persistent root: loop seed, loop number, day and slot |
| `Scripts/Debug/DebugCommands.cs` | Console command registry any system can add to |
| `Scripts/Debug/DebugConsole.cs` | In-game console and status overlay |
| `Scripts/Editor/ProjectSetup.cs` | Menu tools that build the folder layout and test scene |
| `.gitignore` / `.gitattributes` | Unity ignores and Git LFS rules |

## Adding a debug command from any system

```csharp
DebugCommands.Register("heal", "heal : restore player HP", args =>
{
    player.Heal(9999);
    return "Healed.";
});
```

## Next: Milestone 2
Player combat: movement, third-person camera, lock-on, light and heavy attacks, dodge, parry, 3 skills, 1 enemy type.
