# GWRP addon template

A starting point for an addon for
[Galaxy Wars RP](https://sbox.game/codira/starwarsrp), the s&box roleplay
gamemode. An addon is C# written as script files (`.csx`) in the project's
`Assets/` folder and published on the Steam Workshop. A server loads it, s&box
sends its scripts to every player's game, and the gamemode finds what it adds
by the base classes it derives from. Nothing in the gamemode changes.

**This template needs Galaxy Wars RP v1.7.35 or later (addon SDK 11).**
s&box publishes addons to the Steam Workshop only, leaves their `Code/` folder
out and is removing compiled code from addons, so an addon's code is scripts.
Script addons in general work from v1.7.34 (SDK 10); entity kinds admins
place, rules and blockers written in scripts, settings per item and camera
shakes need v1.7.35 (SDK 11; see the
[guide](GUIDE.md#hooks-for-scripts-sdk-11)), and the example uses some of
them.

An addon can add:

- **Items** with behaviour of their own (`ItemBehaviour`): what using them
  does, what menus say about them, what happens when they're held, gained,
  lost or dropped on death, and settings each item has of its own.
- **Parts on every player** (`IPawnAddon`): a component on each player with
  synced state, badges on their nameplate, a say in their speed, and what
  they're stopped from doing (`IActionBlocker`).
- **Things in the world** (`EntityKind`): placed by admins from the spawn
  menu and the toolgun, moved with the physgun, undone with Z and saved with
  the map; and objects players use with the Use key (`IInteractable`).
- **Chat commands** (`ChatCommand`), listed in the help screen and the
  chat's command list.
- **Admin commands** (`AdminPlayerCommand`) on the admin panel's Players
  tab, with their own permissions in the role editor.
- **Server settings** (`AddonSettings`) on the Server Owner panel's Settings
  tab, saved on the server and sent to every player.
- **HUD panels** (`AddonHudPanel`) and **menu tabs** (`AddonMenuTab`), built
  in code.
- **Host-only code** in files ending `.server.csx`, which players' games
  never get: hearing what happens across the game (`IServerEvents`), rules
  for damage, respawns and shops, and the rest.

The full reference is [GUIDE.md](GUIDE.md), one section per surface.

## What's in the example

The example addon is **Flares**: a hand flare players throw, a flare beacon
admins place, a flare admins light at a player's feet, and a glide pack every
player wears. The code is in
`Assets/gwrp_addon/code/`, one file per surface, each short enough to read
in a minute:

| File | What it shows |
|---|---|
| `FlaresAddon.csx` | The manifest: the addon's id, name, version, SDK version and permissions. Every addon has one, at the top of its code folder. |
| `FlaresFlareBehaviour.csx` | What the flare item does: an `ItemBehaviour` that lights a flare where you aim, with a Burn seconds setting each flare item has of its own (`ItemFields`; 0 uses the server's setting). |
| `../gameresources/items/flare.item` | The flare item: an ordinary item file whose Kind is `Addon` and whose Behaviour is `flares.flare`. |
| `FlaresFlare.csx` | The burning flare: a networked object the host makes, with a synced countdown, that players stamp out with Use (`IInteractable`). |
| `FlaresBeaconKind.csx` | The flare beacon: a kind of thing admins place from the spawn menu and the toolgun, kept with the map (`EntityKind`), refusing with a reason when it can't be placed. |
| `FlaresCommand.csx` | `/flares`: a chat command. |
| `FlaresLightCommand.csx` | "Light a flare": an admin command with an option, behind the permission `addon.flares.light`. |
| `FlaresSettings.csx` | Three settings on the Server Owner panel's Settings tab. |
| `FlaresGlidePack.csx` | A part on every player: hold Jump while falling to glide. A synced `Gliding` property, a Gliding badge on the nameplate, no attacking while gliding (`IActionBlocker`), and slower walking for a second after landing. |
| `ui/FlaresHud.csx` | A HUD panel built in code, counting the flares burning, in the gamemode's look. |
| `ui/FlaresHelpTab.csx` | A tab on the help screen. |
| `FlaresDownedFlare.server.csx` | Host-only code: lights a flare where a player goes down. |

Delete what you don't need and rename the rest. Everything the gamemode looks
for is found by base class, so no list anywhere needs updating.

## Making it yours

1. **Install the s&box editor** (free from sbox.game) and **make your
   repository from this one**: on GitHub, **Use this template**, or download
   it.
2. **Open the project**: in the s&box launcher, add an existing project and
   pick `gwrp_addon.sbproj`. The first open downloads the published gamemode
   (`codira.starwarsrp`, the project's **ParentPackage**), so the editor knows
   `ItemBehaviour`, `GwrpAddon` and the rest without the gamemode's source.
3. **Name the project**: in `gwrp_addon.sbproj` set **Title** (32 characters
   at most), **Org** (your sbox.game organisation) and **Ident** (your slug,
   like `flares`). Leave **ParentPackage** and **StartupScene** as they are.
4. **Rename the folder** `Assets/gwrp_addon/` to your slug. Every addon's
   files share one file system on a server, so two addons with the same
   folder name would clash.
5. **Change the manifest**: in `FlaresAddon.csx`, set `Id` to `org.ident`
   and `Name` to your addon's name.
6. **Change the type prefix**: every class starts with `Flares`
   (`FlaresSettings`, `FlaresGlidePack`). All addons' scripts on a server
   share one namespace, so a class called `Settings` in two addons stops the
   second from loading. Start every class name with your addon's name instead.
7. **Change the ids**: the item id (`flare`), the behaviour id
   (`flares.flare`, and the item file's `Behaviour` with it), the entity kind
   id (`flares.beacon`), the command names, the settings id, the help tab id
   and the permission keys (`addon.<slug>.<thing>`). Two addons with the same
   id can't both be in.

## Testing

Press **Play** in the editor. The project's StartupScene is the gamemode's,
so Play runs the published gamemode with your addon loaded, as a server
with it would. The log prints `[addon] Flares 2.0 (local.gwrp_addon) loaded:
SDK 11` when your scripts are in, and a script that doesn't compile shows its
error with the file and line. The help screen (H) lists the addon, and the
Server Owner panel's Addons tab shows it under Workshop addons.

To try it on a real server, publish it unlisted (below) and add it to the
server as server owners will.

## Publishing

Publish with the editor's Workshop upload: addon projects go to the Steam
Workshop only. What goes up is the files in `Assets/`, scripts included; the
scripts are compiled on each server against the gamemode it runs, so there's
no build step. Keep the first upload unlisted, test it on a server, then make
it public. Each later upload is an update, which servers get at their next
restart.

## For server owners

An addon reaches a server one of two ways:

- **From the Steam Workshop.** Hosting from s&box: subscribe to the addon
  on the Workshop and keep it ticked in s&box's addon list. Dedicated
  server: add its Workshop ID to `config/workshop.json` in the server's
  s&box folder (a list of IDs, like `[1234567890]`), or put it in the
  Workshop collection your `host_workshop_collection` names, and restart.
- **From the server's own scripts folder.** Copy the addon's `code` folder to
  `server/scripts/<addon>/` in the gamemode's data folder (on a dedicated
  server, `data/codira/starwarsrp/server/scripts/<addon>/`). This carries
  code only: no models, sounds or item files, so make its items on the Items
  tab (Use Kind: Addon, then its Behaviour). The Addons tab reloads these
  folders and turns them on and off while the server runs.

## Keeping up with the gamemode

The SDK has a version, `GwrpSdk.Version`, which goes up when a surface
changes in a way an addon could notice; [CHANGELOG.md](CHANGELOG.md) lists
what changed in each. Your manifest's `SdkVersion` is the number you wrote
the addon for. A server on another SDK prints a warning but still loads the
addon, and since the scripts compile on the server, anything that no longer
fits shows as an error with the file and line, in the log and on the Addons
tab. Fix it and publish again.

## Rules worth knowing

- **Prefix every class name** with your addon's name, and **every id** with
  your slug.
- **Scripts have limits**: no namespaces, nothing typed `Type`, no Razor, no
  overriding a member that has an `out` parameter (calling one is fine), no
  static field that changes (keep shared values on a `static readonly`
  holder object), no item file types of their own. GUIDE.md lists them all
  and what to do instead.
- **The host decides.** Hooks say which machine they run on; anything that
  changes the game happens on the host, and state others need to see is
  `[Sync]`ed.
- **Keep per-frame code light.** Scripts run much slower than compiled code,
  and some hooks run every frame for every player. GUIDE.md says how.
- **A hook that throws is logged once** and the player sees "X failed; the
  server log has more"; the game carries on without it.

## Licence

MIT: use it for anything, keep the licence notice. The engine's development
models the example uses are s&box's own; see [CREDITS.md](CREDITS.md).
