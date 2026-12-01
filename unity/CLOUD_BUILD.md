# Building the game in the cloud (no PC needed)

The project is built by **Unity Build Automation** (Unity's own cloud build service).
Everything below can be done in a phone browser. The result is an app file you install on your phone.

> Unity changes its website often, so button names may differ slightly. If you get stuck, send a screenshot or the error text.

## What it costs
- A **Unity ID** is free.
- Build Automation has a **free monthly allowance** of build minutes, and extra minutes cost a few cents each (check the current numbers on Unity's pricing page).
- One Android build of this prototype takes roughly **15–30 minutes**, so the free minutes cover a handful of test builds a month.
- **Android** works directly. **iPhone** additionally needs a paid Apple Developer account and signing setup.

## One-time setup

1. **Create a Unity ID** (free) at `id.unity.com`.
2. Open **`cloud.unity.com`** and sign in. Create an **organization** if asked, then **New project** → name it `Bee Game`.
3. In the project, open **DevOps → Build Automation** (sometimes shown as **Build Automation → Get started**).
4. **Connect source control:** choose **GitHub**, allow Unity to access the repository **`WolwerinBoz/Bee-game`**.
5. **Create a build configuration:**
   | Setting | Value |
   |---|---|
   | Platform | **Android** |
   | Branch | `ccr-f5dcf161-wa48fp` (or `main` after merging) |
   | Project subfolder | **`unity`** |
   | Unity version | Latest **Unity 6 (6000.0) LTS** in the list |
   | Build machine | Linux or Windows (either works for Android) |
   | Android signing | Use the default / debug keystore (fine for testing on your own phone) |
6. Open the configuration's **Advanced settings** and set:
   | Setting | Value |
   |---|---|
   | **Pre-export method name** | `BeeGame.Editor.CloudBuild.PreExport` |
   | Development build | **On** (shows errors on screen while testing) |

   The pre-export method builds the test garden scene and sets the Android settings automatically, so nobody needs to open the Unity editor.
7. Press **Build**.

## Install on your Android phone

1. When the build is green, open it in **Build history** and download the **.apk** on your phone (or scan the QR code).
2. Android will ask to allow installing apps from your browser: allow it for this install.
3. Open **Bee Game**. Turn the phone sideways.

**Controls:** left thumb = steer and speed, right thumb drag = climb/descend, bottom-right button = FLY / LAND.

## If a build fails

Open the failed build → **Log** (or **Download full log**) and paste the lines with `error` here. I'll fix the code and push; then press **Build** again.

## Core tests

Simulation rules (flight, energy, temperature, sun, wind) are also tested automatically on GitHub after every push
(`Actions` tab → "Core simulation tests"). They don't need Unity.
