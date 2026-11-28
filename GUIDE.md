# Making addons for Galaxy Wars RP

An addon is C# written as script files (`.csx`). It's published on the Steam
Workshop, or copied into a server's own scripts folder. The server loads it,
s&box sends its scripts to every player's game, and the gamemode finds what it
adds by the base classes it derives from: an item behaviour, a part on every
player, a chat command, an admin command, a settings section, a HUD panel, a
menu tab, a rule. Nothing in the gamemode changes, and you never need its
source. Script addons need Galaxy Wars RP v1.7.34 or later (SDK 10); the
[hooks for scripts](#hooks-for-scripts-sdk-11), per-item settings and camera
shakes need v1.7.35 or later (SDK 11), and so does the template's example,
which uses them.

This repository is the template: a working addon with one example of each
surface, and a [README](README.md) that walks through making it yours. This
guide is the reference: first how script addons work, then each surface, then
the hooks into the rest of the game, and last the sounds and effects you can
use without shipping your own.

**How script addons work:** [Setup](#setup) ·
[What scripts can't do](#what-scripts-cant-do) ·
[One namespace for every addon](#one-namespace-for-every-addon) ·
[The manifest](#the-manifest) · [How it loads](#how-it-loads) ·
[Getting it onto a server](#getting-it-onto-a-server) ·
[Testing](#testing) · [Per-frame cost](#per-frame-cost) ·
[Publishing](#publishing)

**Surfaces:** [Items](#items-with-behaviour) ·
[Parts on every player](#parts-on-every-player) ·
[Hearing what happens](#hearing-what-happens) · [Badges](#badges-on-players) ·
[Gear](#gear-the-player-wears) · [Moving players](#moving-players) ·
[Poses and animation](#poses-and-animation) ·
[Saving data](#saving-data-about-players) · [Credits](#credits) ·
[Ammo](#ammo) · [Flags](#flags-on-jobs-and-regiments) ·
[Chat commands](#chat-commands) · [Chat filters](#chat-filters) ·
[Admin commands](#admin-commands-and-permissions) ·
[Server settings](#server-settings) ·
[HUD panels and menu tabs](#hud-panels-and-menu-tabs) ·
[Side cards](#side-cards-asking-a-player-something) ·
[Things in the world](#things-in-the-world) ·
[The map's own things](#the-maps-own-things) ·
[NPCs and vehicles](#npcs-and-vehicles) · [Rules](#rules-changing-what-the-gamemode-decides) ·
[Powers and weapon behaviours](#your-own-powers-on-hit-effects-and-weapon-behaviours) ·
[NPC routines](#npc-routines) · [Chat channels and radio](#chat-channels-and-radio-networks) ·
[Voice](#voice) · [Camera and HUD](#the-camera-and-the-gamemodes-hud) ·
[Players list and admin panel](#the-players-list-and-the-admin-panel) ·
[Sounds and effects](#sounds-and-effects-you-can-use) ·
[Hooks for scripts](#hooks-for-scripts-sdk-11) · [Rules for addons](#rules-for-addons)

## Setup

An addon project is a `.sbproj` of type `addon` whose **ParentPackage** is
`codira.starwarsrp`. Opening it in the s&box editor downloads the published
gamemode, so every public type in it (`ItemBehaviour`, `Pawn`, `GwrpAddon`…)
is there to derive from and call. Its **StartupScene** is the gamemode's
(`scenes/game.scene`), which is what lets Play run the gamemode with your
addon in it. The template's `.sbproj` has both set.

Scripts go anywhere under `Assets/<your slug>/code/` (subfolders are fine),
with the manifest at the top of that folder. Items and other files go beside
it in `Assets/<your slug>/`, as for any package. Addons don't publish a
`Code/` folder, so keep no code there.

- The gamemode's types are in the `SWRP` namespace, and its panels in
  `SWRP.UI`. Write them out (`SWRP.Pawn`), as the template and this guide do
  so you can see which types are the gamemode's, or put `using SWRP;` at the
  top of a file.
- The engine's types (`Component`, `GameObject`, `Vector3`, `Log`) need
  nothing; panels need `using Sandbox.UI;`. `System`,
  `System.Collections.Generic` and `System.Linq` are there already.

Scripts are compiled where they run, on the server and on every player's
game, against the gamemode the server runs. There's nothing to build, and if
the gamemode changes a surface you use, the server's log says so with the file
and line.

## What scripts can't do

s&box compiles scripts with its own compiler, which takes most of C# but not
all of it. Known limits:

- **No namespaces.** A `namespace` declaration is an error; `using`
  directives work.
- **One namespace for everyone**, so prefix your class names: see the next
  section.
- **Nothing typed `Type`**: no `typeof( … )`, no `System.Type` values, no
  reflection, no `Activator`. `System.IO` file access isn't allowed either;
  use `FileSystem.Data`.
- **No Razor.** Build panels in code: `var label = new Label(); label.Text =
  "Hello"; AddChild( label );`. `Panel.Add` and `Add.Label` aren't there.
  Style with `Style.*` in code, or with the gamemode's classes (see
  [HUD panels](#hud-panels-and-menu-tabs)).
- **No static field that changes, and no static auto-property.**
  `static int count;` and `public static int Count { get; set; }` are both
  refused: a field has to be an instance field, `const`, `readonly` or
  `static readonly`. Static methods are fine (the template's
  `FlaresSettings.Values()` is one). To share something that changes, keep it
  on an object of your own held in a `static readonly` field: the field can't
  be pointed elsewhere, but the object's own fields can change (see the
  example after this list).
- **A static inherited from a generic base is called on the base**:
  `SWRP.SwrpResource<SWRP.ItemResource>.Find( "flare" )`, not
  `SWRP.ItemResource.Find( "flare" )`. The same goes for `NpcResource`,
  `VehicleResource`, `WeaponResource` and the other content types.
- **`out`: call it, don't declare it.** Calling a gamemode or engine method
  with an `out` argument works (`out var error`, `out _`, or a local you
  declared), static or not, as long as what you call it on has a known type,
  the call **passes every optional argument** (leave one out and it's
  refused: `SWRP.Economy.Take( pawn, 250, "fine", out var error, this )`, not
  without the `this`), uses no named arguments, and isn't inside a lambda.
  The other arguments of such a call need a type the compiler can see: not a
  bare `null` and nothing typed `object`. Put the value in a typed local
  first (`System.Text.Json.Nodes.JsonObject data = null;`, then pass `data`);
  `this` and your own typed locals are fine.
- **A lambda passed to one of your own methods goes in a typed local
  first**: `Action<SWRP.Pawn> onDone = p => Log.Info( p.DisplayName );
  FlaresDo( onDone );`, not `FlaresDo( p => … )`. Lambdas passed straight to
  the gamemode's or the engine's methods (`SideCards.ShowTo`, LINQ) are fine.
- **Names that compile but throw when they run**: `Application`,
  `StringComparer`, `Convert`, `TimeSpan`, `Environment` and `Array.Empty`
  ("Name 'Application' is unavailable in this script module"). For "is this
  machine a dedicated server" use `Networking.IsHost &&
  Networking.IsDedicatedServer`: `Networking.IsDedicatedServer` alone is also
  true on every player's machine connected to a dedicated server, so code
  that skips effects with it draws nothing for those players. For a set or
  dictionary that ignores case, use a plain one and add and look up keys
  with `ToLowerInvariant()`; keep times as seconds in a `float`.
- **With `[Sync]` or `[Rpc]` in a file, properties start plain.** In a file
  that uses `[Sync]` or `[Rpc]` anywhere, a property's starting value must be
  a number, text, `true`/`false`, `null`, `default` or `new …`: an enum value
  (`= FlaresMode.Bright`), a constant or a sum is refused with "Script class
  metadata requires literal arguments". A property that is itself `[Sync]`
  may start from anything. Set the others in a constructor, or leave an enum
  at its first value. A server that keeps your addon in its own
  `server/scripts` folder loads the folder's files as one script, so there
  this counts for the whole addon: keep to it in every file.
- **Setting a synced `TimeSince` or `TimeUntil` from a static method**: in a
  static method, `flare.SinceLit = 0f;` on a `[Sync( SyncFlags.FromHost )]`
  `TimeSince` property throws "Cannot assign Single to TimeSince" when it
  runs. Go through a typed local (`TimeSince now = 0f; flare.SinceLit = now;`),
  or set it from an instance method, where the plain form works.
- **`in` arguments go without the keyword**: `health.TakeDamage( 10f, source )`,
  not `in source`.
- **What you override or implement is plain.** A member of yours that
  overrides a gamemode class's or implements a gamemode interface's must be an
  ordinary method or property: no `out`, `ref` or `in` parameters, no generic
  methods (`Foo<T>()`), no indexers. `out` and `ref` can't be declared on
  constructors or async methods either. Every SDK hook has a form that fits
  (SDK 11): see [Hooks for scripts](#hooks-for-scripts-sdk-11). Leaving an
  SDK member with an `out` parameter alone is fine: a script can derive from
  a class or implement an interface that has one, without writing it. In your
  own methods, return results instead (as `ItemUse.Error` does).
- **No `switch` on the gamemode's or the engine's enums**: `case
  SWRP.PawnAction.Attack:` is refused. Use `if` and `==` (a switch on your
  own enum, on numbers or on text is fine).
- **No file types of your own**: a `GameResource` or `[AssetType]` class in a
  script isn't found for the files you ship. Items are ordinary `.item` files
  driven by an [`ItemBehaviour`](#items-with-behaviour).
- **Keep each class in one file**: don't split one with `partial`.
- **Nullable value types** (`Vector3?`): reading `.HasValue` and `.Value`
  works. For your own fields, keep a bool beside a plain value; `float.NaN`
  as "none" is fine.
- **Speed**: scripts run much slower than compiled code. See
  [Per-frame cost](#per-frame-cost).

Shared values that change, the script way: a holder class with ordinary
instance fields, and one `static readonly` instance of it.

```csharp
public sealed class FlaresTally
{
	public int Lit;                 // instance fields: these can change
	public float LastLitAt;
}

public static class FlaresStats
{
	static readonly FlaresTally Cache = new FlaresTally();   // allowed: static readonly

	public static void CountOne()
	{
		Cache.Lit++;
		Cache.LastLitAt = Time.Now;
	}

	public static int Lit() => Cache.Lit;
}
```

Like any static, it lasts as long as the scripts do: a reload of the addon's
scripts starts it again, and each machine has its own.

Components, `[Property]`, `[Sync]`, `[Rpc.Broadcast]` and `[Rpc.Host]`,
`OnUpdate` and `OnFixedUpdate`, async `GameTask`, LINQ, lambdas, `List<T>`
and `Dictionary<K,V>` all work in scripts.

## One namespace for every addon

Scripts can't have namespaces, so every class in every script on a server,
from every addon, shares one global namespace. Two addons that each declare a
class `Settings` can't both load: the second fails with "'Settings' is
declared in both". So **start every class name with your addon's name**: the
template's are `FlaresAddon`, `FlaresSettings`, `FlaresGlidePack` and so on.
Keep clear of the names of engine and gamemode types too (`Pawn`, `Label`,
`Health`).

Ids need the same care, separately: prefix item ids, behaviour ids, command
names, settings ids, tab ids and permission keys with your slug (see
[Rules for addons](#rules-for-addons)).

## The manifest

One class deriving from `SWRP.GwrpAddon`, at the top of your code folder:

```csharp
public sealed class FlaresAddon : SWRP.GwrpAddon
{
	public override string Id => "yourorg.flares";       // your project's org.ident
	public override string Name => "Flares";
	public override string Version => "1.0";
	public override int SdkVersion => 11;                // the SDK you wrote it for

	public override IEnumerable<SWRP.PermissionDef> Permissions => new[]
	{
		new SWRP.PermissionDef { Key = "addon.flares.light", Description = "Light a flare on any player" },
	};

	public override void OnLoaded() { }                   // once per machine, when the scripts are in
}
```

`Id` names the addon, and its saved player data is kept under it, so keep it
the same between versions. `SdkVersion` is the number of the SDK you wrote
the addon for: a server on another one prints a warning but still loads it,
since the surfaces grow without breaking unless the [changelog](CHANGELOG.md)
says otherwise. Write the number, not `SWRP.GwrpSdk.Version`: scripts compile
against the server's gamemode, so that would always match.

The Server Owner panel's Addons tab lists the addon with its version, its
SDK and where it came from (Workshop addon or server script), and the help
screen lists it too. On any machine `SWRP.AddonRegistry.Find( id )` gives its
`AddonInfo`: `Name`, `Version`, `SdkVersion`, `Source`, `Folder`, and
`IsEnabled` (false for a server script folder the owner turned off).

### Folder ownership

Everything in the manifest's folder, and in the folders under it, belongs to
that addon: its behaviours, parts, commands, settings, panels and rules are
listed under its name, and when a server owner turns its server script folder
off, all of it stops at once. So:

- keep one manifest per addon, at the top of its code folder;
- keep every script of the addon in that folder or below it;
- name the folder after your slug (`Assets/flares/code/`): the files of every
  addon on a server share one file system, so two addons using the same
  folder name would clash.

A script with no manifest above it still runs, with a warning in the log, but
isn't listed and can't be turned off.

## How it loads

- **A Workshop addon:** s&box loads the scripts of the server's Workshop
  addons before the game starts and sends them to every player, players who
  join later included. The addon's files (items, models, sounds) come from the
  same Workshop item.
- **A server script folder:** the host loads every folder in its
  `server/scripts/` at start-up, before packages, and s&box sends those
  scripts to every player the same way. The server owner can reload a folder,
  or turn it off and on, while the server runs. A folder's files load as one
  script, so changing one starts the whole addon over. Each folder's load
  holds the server up for a few seconds, longer the more scripts are running
  (a dozen addons can add a minute or two to start-up), and the parts of a
  script that stopped are taken off players everywhere. Workshop addons load
  together before the game starts, so for big addons the Workshop is better.
- **Files ending `.server.csx`** run on the host only: s&box doesn't send them
  to players. Use them for code only the host needs, such as events and rules
  the host decides. A Workshop upload is still a download anyone can open, so
  keep real secrets (a webhook address, say) in a server's own scripts folder.

Then the gamemode:

1. Greets new manifests: logs `[addon] Flares 1.0 (yourorg.flares) loaded:
   SDK 11`, warns about an SDK mismatch, and runs `OnLoaded` on each machine.
2. Puts a part of each `IPawnAddon` type on players as they spawn (players
   already in the game get theirs when they next respawn).
3. Lists your item behaviours, commands, settings, panels, tabs and rules
   wherever its own are listed, from then on, on each read.

There is no registration step: every list is built from what's loaded each
time it's read. Names that clash are dropped, with one warning in the log: a
chat command named like one of the gamemode's, an id another addon already
uses, a permission key that doesn't start with `addon.`. The gamemode's own
always win; between addons, the first by class name wins.

Every hook you write is called through a guard: an exception is logged once
per hook, with its stack, and the game carries on without it. Where a player
was waiting on it (a chat or admin command), they see "FlaresCommand failed;
the server log has more." Each hook runs on the machine its description says,
and many run every frame, so keep them cheap.

## Getting it onto a server

**As a Workshop addon** (code and files):

- **Hosting from s&box:** subscribe to the addon on the Steam Workshop and
  keep it ticked in s&box's addon list.
- **A dedicated server:** add the addon's Workshop ID to
  `config/workshop.json` in the server's s&box folder (a list of IDs, like
  `[1234567890]`), or to the Workshop collection that
  `host_workshop_collection` names, and restart.

**From the server's own scripts folder** (code only): copy the addon's `code`
folder to `server/scripts/<addon>/` in the gamemode's data folder
(`data/codira/starwarsrp/server/scripts/<addon>/` on a dedicated server).
Models, sounds and item files don't come this way, so make the addon's items
on the Items tab (Use Kind: Addon, then its Behaviour). The Addons tab's
**Server scripts** list has Reload all, and for each folder Reload, Turn off
and Turn on, with each file's problems and their lines; which folders are off
is kept in `server/scripts.json`. It's a quick way to try a change on one
server without publishing. Files that use each other's classes both ways
load there as one script (shown in the log as `<folder>.combined.csx`);
their problems are still listed by file and line (Galaxy Wars RP v1.7.35).

## Testing

Open the project in the s&box editor and press **Play**. It runs the
published gamemode with your addon loaded, as a server with it would: the log
prints the `[addon] … loaded` line, the help screen lists the addon, and the
Server Owner panel's Addons tab shows it under Workshop addons. A script that
doesn't compile shows its error in the editor's console with the file and
line, and `[addon]` lines in the log say what was dropped or failed.

Some things only show with other players in the game: synced state, what
other players see of someone, code that runs on the host. Before you make the
addon public, publish it unlisted and run it on a real server with a friend.

### Per-frame cost

Scripts run much slower than compiled code: around 150 times slower on
maths, and a few microseconds for every call the gamemode makes into one.
Some hooks are called every frame, on every machine, for every player
(badges, animators, movement modifiers, voice rules, HUD panels), so their
cost grows with the server. Keep them light:

- **Leave early.** Make the first line the cheapest check that says there's
  nothing to do: `if ( IsProxy ) return;`, `if ( !Networking.IsHost )
  return;`, `if ( !Gliding ) return …`.
- **Keep what you look up.** Store a component or a pawn in an instance field
  the first time, and look again only when it's no longer valid. (Something
  shared by every instance goes on a `static readonly` holder: see
  [What scripts can't do](#what-scripts-cant-do).)
- **Work things out less often.** Counting, searching the scene and anything
  with a loop can run a few times a second (with a `TimeSince`) or only when
  something changed, with the answer kept in a field.
- **Don't scan everything every frame**: every component in the scene, every
  player, every NPC.
- **Make nothing new when there's nothing to say**: return
  `Enumerable.Empty<T>()` rather than a new list, and change a label's text
  only when it differs.
- **Write `[Sync]` properties only when the value changes.**
- **Say when a HUD rule has nothing to hide** (`HidesAnything`, see
  [the HUD](#the-hud)): one call a frame instead of sixteen. The gamemode asks
  `HidesBody`, `HoldsHands` and `Hides` once a frame per body however often it
  reads them, so those cost one call each a frame.
- **Heavy maths belongs in the gamemode.** If your addon needs something
  expensive every frame, ask for an SDK helper.

The template's `FlaresGlidePack` and `FlaresHud` follow these.

## Publishing

Publish from the editor with its Workshop upload: addon projects go to the
Steam Workshop only. What goes up is the files in `Assets/`, scripts
included. Keep the first upload unlisted: set up its page, test it on a
server, then make it public. Each later upload is an update, which servers
get at their next restart. Server owners need its Workshop ID.

## Items with behaviour

Scripts can't add item file types of their own, so an addon's items are
ordinary `.item` files, and what they do comes from a class deriving from
`SWRP.ItemBehaviour`. A behaviour drives an item in one of two ways:

- **The item names it**: the item's **Kind** is `Addon` and its
  **Behaviour** is the behaviour's `Id`. The template's flare works this way.
- **It takes a whole kind** (`TakesKind`): every item of that built-in kind
  that names no behaviour of its own. The Handcuffs addon drives every
  `Restraint` item this way (the gamemode leaves restraints to addons).
  Taking a kind the gamemode handles itself (`Healing`, say) replaces what it
  does for every such item, so only do that on purpose.

```json
{
  "Id": "flare",
  "DisplayName": "Flare",
  "Description": "A hand flare. Use it to light one where you aim.",
  "ModelPath": "models/dev/sphere.vmdl",
  "ModelScale": 0.2,
  "Weight": 0.3,
  "MaxStack": 5,
  "Kind": "Addon",
  "Behaviour": "flares.flare",
  "UseCooldownSeconds": 1,
  "UseRange": 400,
  "ConsumeOnUse": true
}
```

```csharp
public sealed class FlaresFlareBehaviour : SWRP.ItemBehaviour
{
	public override string Id => "flares.flare";
	public override string Label => "Flare";
	// To drive every item of a built-in kind instead:
	// public override SWRP.ItemKind TakesKind => SWRP.ItemKind.Restraint;

	public override string KindLabel( SWRP.ItemResource item ) => "Flare";
	public override string WhatItDoes( SWRP.ItemResource item ) => $"Drops a burning flare where you aim, up to {item.UseRange:0} units away.";

	public override bool Use( SWRP.ItemUse use )   // host
	{
		var trace = use.Trace( use.Item.UseRange );
		if ( !trace.Hit ) { use.Error = "Aim at the ground nearby."; return false; }
		FlaresFlare.LightAt( trace.HitPosition, 60f );
		use.Notify( "Flare lit." );
		return true;
	}
}
```

Item files live in `Assets/<slug>/gameresources/items/`. They're plain JSON,
and the editor's asset browser makes and edits them too. An item has every
field an item has: model and scale, weight, stack, **Everyone carries one**,
cooldown, use range, use time, whether a use consumes one. A number of your
own goes in the item's own [settings](#settings-per-item) (each of the
template's flare items has its own Burn seconds), in your addon's
[server settings](#server-settings) when it's one for the whole server, or in
an item field that fits (the flare's throw range is its **Use Range**).
The item goes everywhere an item goes: kits, vendors, inventories, the spawn
menu, `SWRP.SwrpResource<SWRP.ItemResource>.Find( "flare" )`.

Server owners can make more items for your behaviour on the Items tab (Use
Kind: Addon, then pick it under Behaviour, where it's listed by its `Label`
and your addon's name), and edit yours field by field.

The gamemode makes a fresh behaviour for each frame's calls, so keep nothing
in its fields: state goes on a component (a part on the player, or an object
you spawn).

| Member | Runs on | What it is |
|---|---|---|
| `Id`, `Label` | every machine | Its id (your slug and a word) and what the Server Owner panel calls it |
| `TakesKind` | every machine | A built-in kind it drives; `Addon`, the default, for only the items that name it |
| `HasUseAction( item )`, `CanUseFromMenu( item )` | every machine | Whether it's used at all (left click in hand, or the inventory's Use button), and whether Use works from the inventory, where there's nothing to aim at |
| `KindLabel( item )`, `WhatItDoes( item )`, `UseSummary( item )` | every machine | The line under its name in the inventory, the sentence in its details, the few words in the spawn menu |
| `UseLabel( item )` | the player's machine | The inventory's Use button (SDK 11); the gamemode's own wording ("Use", "Use on yourself") unless you say otherwise |
| `ItemFields` | every machine | Settings each item has of its own, shown on the Items tab (SDK 11): see [Settings per item](#settings-per-item) |
| `DropsOnDeath( item )` | host | Whether it falls for others when its owner dies, or comes back with the kit |
| `WhyNot( item, user )` | host | Why this player can't use it now (null when they can), asked before the cooldown and before anything is taken |
| `Use( use )` | host | The use. True starts the cooldown and, if `ConsumesOnUse( use )` says so (the item's Consume On Use unless you override it), takes one; false tells the player `use.Error` (empty says nothing) |
| `OnEquipped`, `OnHolstered`, `OnHeldUpdate( item, holder )` | every machine | Taken in hand; put away (or dropped, or died with it in hand); every frame in hand |
| `OnAdded`, `OnRemoved( item, owner, count )`, `OnOwnerDied( item, owner, dropped )` | host | Inventory changes, and death with it |

`SWRP.ItemUse` is one use: `User`, `Item` (with the server owner's edits on
it), `Origin` and `Direction` (where the user aimed from, and which way),
`Alt` (right click or the inventory's button, as against left click),
`Target` (for an item that takes time to use, the player it's for),
`AimedPawn( range )` (whoever the user aims at within `range`, the item's Use
Range when left out; null, with the reason in `Error`, when nobody's there),
`ResolveTarget( out var error )` (the player the item acts on, by its
**Target** field and `Alt`), `Trace( range )`, `Notify( message )` and
`Error`.

### Settings per item

A behaviour can give each item it drives settings of its own (SDK 11): a
torch's beam reach and colour, a flare's burn time. List them in `ItemFields`,
and the Server Owner panel's Items tab shows them on every item the behaviour
drives, under the item's **Use** settings as **Behaviour settings**, with your
labels, lines and ranges, each at your default until the owner changes it.
Each item keeps its own values, which travel with it to every machine, so read
them wherever you need them, every frame if you like:

```csharp
public sealed class TorchBehaviour : SWRP.ItemBehaviour
{
	public override string Id => "torch.light";
	public override string Label => "Torch";

	public override SWRP.ItemBehaviourField[] ItemFields => new[]
	{
		SWRP.ItemBehaviourField.Number( "reach", "Beam reach", 1800f, 200f, 5000f, "How far the beam lights, in units.", 50f ),
		SWRP.ItemBehaviourField.Colour( "colour", "Beam colour", new Color( 1f, 0.95f, 0.85f ) ),
		SWRP.ItemBehaviourField.Bool( "strobe", "Strobe", false, "Flashes instead of a steady beam." ),
		SWRP.ItemBehaviourField.Choice( "mount", "Mount", "Hand", new[] { "Hand", "Chest", "Helmet" } ),
		SWRP.ItemBehaviourField.Text( "label", "Label", "Torch" ),
	};

	public override void OnHeldUpdate( SWRP.ItemResource item, SWRP.Pawn holder )   // every machine
	{
		var reach = item.BehaviourNumber( "reach", 1800f );          // the same default as above
		var colour = item.BehaviourColour( "colour", new Color( 1f, 0.95f, 0.85f ) );
		var strobe = item.BehaviourBool( "strobe", false );
		var mount = item.BehaviourText( "mount", "Hand" );
		// ... light the beam
	}

	public override bool Use( SWRP.ItemUse use ) => true;
}
```

`Number( id, label, default, min, max, description, step )` has a slider over
its range (`step` 1 for whole numbers); `Text`, `Colour`, `Bool` and
`Choice( id, label, default, choices, description )` are a line of text, a
colour, on or off and one of a few words. Ids are the keys on the item: keep
them the same between versions. Pass each reader the default you declared: an
item has no value of its own until the owner sets one, and the reader gives
back its default meanwhile (and for a value it can't read). `ItemFields` is
read when the Items tab draws, so make a new array each time.

A default can stand for "use the server's setting": the template's flare
declares Burn seconds with a default of 0, and reads it like this
(`FlaresFlareBehaviour.csx`):

```csharp
public static float BurnSeconds( SWRP.ItemResource item )
{
	var own = item.BehaviourNumber( "burn", 0f );   // the default declared in ItemFields
	return own > 0f ? own : FlaresSettings.Values().DefaultBurnSeconds;
}
```

Your own item files can carry values too, as text:

```json
  "Kind": "Addon",
  "Behaviour": "torch.light",
  "BehaviourValues": [ { "Id": "reach", "Value": "2400" }, { "Id": "colour", "Value": "#ffd9a0ff" } ]
```

Item files are saved through the published gamemode's item type when you
publish, so values in yours survive only from Galaxy Wars RP v1.7.35 on;
items a server owner makes on the Items tab keep them straight away.

## Parts on every player

A component marked `SWRP.IPawnAddon` is created on every player's object
before the object is spawned over the network, beside the gamemode's own
parts, so its `[Sync]` state reaches everyone, late joiners included. Derive
from `Component` directly: the engine's `[Sync]` code can't be made through a
base class from another package.

```csharp
public sealed class FlaresGlidePack : Component, SWRP.IPawnAddon, SWRP.IMovementModifier
{
	[Sync] public bool Gliding { get; set; }

	SWRP.Pawn _pawn;

	protected override void OnFixedUpdate()
	{
		if ( IsProxy ) return;                         // only on the player's own machine
		if ( !_pawn.IsValid() ) _pawn = SWRP.PawnAddonExtensions.GetPawn( this );
		if ( !_pawn.IsValid() || !_pawn.Controller.IsValid() ) return;
		var wants = _pawn.Controller.IsAirborne && Input.Down( "Jump" );
		if ( Gliding != wants ) Gliding = wants;
	}

	public float SpeedMultiplier => Gliding ? 0.5f : 1f;
}
```

`SWRP.PawnAddonExtensions.GetPawn( this )` gives a part its player, and
`SWRP.PawnAddonExtensions.IsLocalPawn( this )` (or the engine's `IsProxy`,
the other way round) says whether this is the player's own machine, which
moves their body. `IMovementModifier` multiplies the walk and run speed;
every enabled one combines, and it's asked on whichever machine asks, so read
synced state. `pawn.Can( SWRP.PawnAction.Attack )` asks whether a player may
do something right now: `Move`, `Look`, `Attack`, `UseItems`, `UseTools`,
`Seat`, `Pay`, `Radio`, `SwitchCharacter` or `BeTargeted`;
`pawn.Can( SWRP.PawnAction.Attack, out var why )` gives the reason too. A part
that needs a move mode of its own declares it with `[RequireComponent]`.
Players already in the game when an addon is turned on get its part when they
next respawn.

A part with `SWRP.IActionBlocker` stops its player doing things: its
`BlockReason( action )` (SDK 11) returns null to let them, or what they're told
to stop them (empty text stops them without a word). It's asked on whichever
machine asks, often, so read synced state:

```csharp
public sealed class CratesCarrier : Component, SWRP.IPawnAddon, SWRP.IActionBlocker
{
	[Sync( SyncFlags.FromHost )] public bool Carrying { get; set; }

	public string BlockReason( SWRP.PawnAction action )
	{
		if ( !Carrying ) return null;
		if ( action == SWRP.PawnAction.Attack || action == SWRP.PawnAction.Seat ) return "Put the crate down first.";
		return null;
	}
}
```

The template's `FlaresGlidePack` stops attacking while gliding the same way.

A part with `SWRP.IPawnInteractable` lets other players do something to its
player with the Use key ("Search", "Revive"): `UsePrompt( looker )` is what the
prompt says to the player looking (null for nothing, asked every frame on
their machine), `UseReach` how close they must be, and `Interact( user )`
(SDK 11, host) does it, returning null when it happened or why it didn't
(empty says nothing). The host checks the reach and the prompt again first.

## Hearing what happens

A player part can implement `SWRP.IPawnEvents` to hear what happens to the
player it's on, and any other class can implement `SWRP.IServerEvents` to
hear what happens across the game. Every method is optional: write only the
ones you need. They all run on the host, so a `.server.csx` file is a good
home for an `IServerEvents` class (the template's `FlaresDownedFlare` is one).

```csharp
// Bounties.server.csx: host only
public sealed class BountyEvents : SWRP.IServerEvents
{
	public void OnPawnDied( SWRP.Pawn pawn, SWRP.DamageSource lastHit )
	{
		if ( !lastHit.HasAttacker ) return;
		var killer = SWRP.Players.Find( lastHit.AttackerSteamId );
		if ( killer.IsValid() ) SWRP.Economy.Give( killer, 50, $"bounty on {pawn.DisplayName}", this );
	}

	public int AdjustPay( SWRP.Pawn pawn, int amount ) => pawn.HasFlag( "addon.bounty.hunter" ) ? amount * 2 : amount;
}
```

| `IPawnEvents` (on a part) | `IServerEvents` (anywhere) | When |
|---|---|---|
| `OnSpawned()` | `OnPawnSpawned( pawn )` | The player is in the world: joined, picked a character, or back after a map change |
| `OnRespawned()` | `OnPawnRespawned( pawn )` | Back at a spawn point with full health: after going down, or a job change |
| `OnRevived()` | `OnPawnRevived( pawn )` | Brought back up where they lay |
| `OnDamaged( hit, amount )` | | Hurt; `amount` is what got through their armour |
| `OnDied( lastHit )` | `OnPawnDied( pawn, lastHit )` | Went down |
| `OnJobChanged( old, new )` | `OnJobChanged( pawn, old, new )` | A new job (either side null for none) |
| `OnRegimentChanged( old, new )` | `OnRegimentChanged( pawn, old, new )` | Joined, left or moved regiment (ids) |
| `OnRankChanged( old, new )` | `OnRankChanged( pawn, old, new )` | Promoted, demoted or moved (rank ids) |
| `OnCreditsChanged( old, new )` | `OnCreditsChanged( pawn, old, new )` | Their credits changed, by any means |
| `OnCharacterChanged()` | `OnCharacterChanged( pawn )` | Switched to another of their characters |
| | `OnCharacterNamed( steamId, lifeId, oldName, newName, reason )` | A character got a name: made, or renamed by its player, an admin or an addon (`NameReason`); the player may be offline |
| `OnSeatEntered( vehicle, seat )` | `OnSeatEntered( pawn, vehicle, seat )` | Got in a vehicle |
| `OnSeatLeft( vehicle )` | `OnSeatLeft( pawn, vehicle )` | Got out, or was put out |
| | `OnPlayerJoined( connection )` | Connected, before picking a character |
| | `OnPlayerLeft( connection, pawn )` | Leaving (`pawn` is null if they never picked a character); runs before they're saved |
| | `AdjustPay( pawn, amount )` | Payday: return what this player gets (their salary, or what the addon before yours returned) |
| | `OnPaid( pawn, amount )` | Payday: what they got |
| | `OnNpcSpawned( npc )`, `OnNpcDied( npc, lastHit )` | NPCs |
| | `OnVehicleSpawned( vehicle )`, `OnVehicleDestroyed( vehicle, lastHit )` | Vehicles |

Job, regiment, rank and credit changes are noticed within a tick, whatever
caused them. `DamageSource` is who hit, with what and where: `HasAttacker`,
`AttackerId` (their object), `AttackerSteamId` (0 for an NPC), `WeaponId`; a
fall, burning or an admin's slay has no attacker. A fresh `IServerEvents`
object is made for each event, so keep nothing on it.

## Badges on players

```csharp
public sealed class BountyWanted : Component, SWRP.IPawnAddon, SWRP.IPawnBadges
{
	[Sync( SyncFlags.FromHost )] public bool Wanted { get; set; }

	public IEnumerable<SWRP.PawnBadge> Badges( SWRP.Pawn viewer )
	{
		if ( !Wanted ) return Enumerable.Empty<SWRP.PawnBadge>();
		return new[] { new SWRP.PawnBadge( "Wanted", Color.Red ) };
	}
}
```

Badges are small tags under the player's name on their nameplate, beside
Frozen, Muted and the rest in the admin panel's player list, and on their row
in the Tab players list (`BadgePlace.Nameplate`, `AdminPanel`, `PlayerList`,
or `Everywhere`, the default). Every machine that draws the player asks every
frame, so read synced state and keep it cheap. `viewer` is the local player,
so a badge can show only to some (a regiment's own medics, say). At most four
show; a colour too dark for the plates is lifted.

## Gear the player wears

Something worn and worked with a key (a flashlight on the chest, goggles, a
jetpack) is gear: mark a player part `SWRP.IPawnGear` and the gamemode's Gear
key (N unless the player changed it on s&box's Key binds page) works it.

```csharp
public sealed class NightVisionGoggles : Component, SWRP.IPawnAddon, SWRP.IPawnGear
{
	[Sync( SyncFlags.FromHost )] public bool On { get; set; }

	public string GearId => "nightvision.goggles";
	public string GearName => "Night vision";
	public bool IsEquipped
	{
		get
		{
			var pawn = SWRP.PawnAddonExtensions.GetPawn( this );
			return pawn.IsValid() && pawn.Inventory.CountOf( "nightvision_goggles" ) > 0;
		}
	}
	public string GearStatus => On ? "On" : "Off";
	public bool GearActive => On;
	public string GearAction => On ? "switch them off" : "switch them on";
	public string GearIcon => "visibility";

	public void UseGear() => On = !On;   // host
}
```

While a piece is equipped, the HUD shows it top left, under the radio: the
key, its name and `GearStatus`, lit while `GearActive`, and a line saying what
the key does ("Press N to switch them on"). A press of the key asks the host,
which calls `UseGear` if the piece is still equipped and the player may use
things (not restrained, frozen or dead), so change synced state there. With
more than one piece equipped, the HUD lists them all, a tap works the chosen
one, and holding the key opens a wheel to choose (`GearIcon` is its Material
Icons name there). `IsEquipped` and the HUD's members are asked often on every
machine: read synced state and keep them cheap. `SWRP.PawnGears.Equipped(
pawn )` lists a player's equipped gear, any addon's.

## Moving players

The host can move a player for you; their own game steers the body, as it
does for a drag, so it works on dedicated servers:

```csharp
pawn.Movement.WalkTo( cell.WorldPosition, done: arrived => Log.Info( $"arrived: {arrived}" ) );
pawn.Movement.Follow( officer, distance: 60f );
pawn.Movement.Hold( 5f );
pawn.Movement.ClearOrder();
pawn.Push( Vector3.Up * 400f );
pawn.Teleport( position, rotation );
```

While an order holds (`pawn.Movement.HasOrder`), the player's own keys don't
move them and `pawn.Can( SWRP.PawnAction.Move )` is false. `done` hears true
when a walk arrives or a timed follow or hold runs out, and false when the
walk gets stuck or times out, the order is cleared or replaced, or the player
goes down, gets in a seat or is teleported. `speed` (units a second; 0 for
their walking pace) and `seconds` (0 for until cleared) are optional on each.

## Poses and animation

```csharp
pawn.Appearance.SetPose( SWRP.PawnPose.FloorKneesUp, locked: true, hideHeldItem: true );
pawn.Appearance.ClearPose();
pawn.Appearance.SetHeldItemHidden( true );
pawn.Appearance.SetAnimParameter( "b_swim", true );
pawn.Appearance.ClearAnimParameters();
```

`PawnPose` is `Sit`, `SitLeaningForward`, `SitRelaxed`, `Floor`, `FloorTwo`,
`FloorKneesUp`, `FloorLeaningBack` (the animation's sitting poses, as vehicle
seats use them) or `Kneel`. A posed player doesn't walk but can look about;
an unlocked pose ends when they move or jump. `hideHeldItem` puts away what's
in hand meanwhile: not shown, not held, can't attack. `SetAnimParameter` sets
any value of the body's animation graph (up to 32 per player), applied after
the gamemode's own every frame on every machine, until you clear it. All of
these are host calls and synced.

To hold a player still for a while (a stun), call
`pawn.Effects.ApplyRestraint( seconds, notice )` on the host: they can't move,
fight or use items, but can look about, and are told `notice` (empty for
nothing). A longer hold already on them (cuffs, an admin) is yours to leave
be: check `Effects.IsRestrained` and `Effects.RestrainedUntil` first.

### Your own animation

For anything else, animate the body yourself: a player part implementing
`SWRP.IPawnAnimator` is called on every machine, every frame, after the
gamemode's animation, with the body's renderer, its bones and hand IK.
Nothing in the gamemode needs to change for a new pose.

```csharp
public sealed class SurrenderHandsUp : Component, SWRP.IPawnAddon, SWRP.IPawnAnimator
{
	[Sync( SyncFlags.FromHost )] public bool HandsUp { get; set; }

	public bool HoldsHands => HandsUp;

	public void Animate( SWRP.PawnAnimation animation )
	{
		if ( !HandsUp ) return;
		var head = animation.Bone( "head" );
		if ( !head.HasValue ) return;
		var up = Rotation.LookAt( Vector3.Up, Vector3.Backward );
		animation.SetHandTargets(
			new Transform( head.Value.Position + new Vector3( 2f, 10f, 12f ), up ),
			new Transform( head.Value.Position + new Vector3( 2f, -10f, 12f ), up ) );
	}
}
```

While a part says it `HoldsHands`, what's in hand is put away (not shown, not
held, the arms hang as if empty) and the weapon's hold and the typing pose let
go, so `SetHandTargets( left, right )` places the wrists, in the body's space
(X forward, Y left, Z up), and the graph's arm IK bends the elbows to reach
them. `Bone( name )` and `BonePosition( name )` read the body's bones as last
animated (`pelvis`, `spine_2`, `head`, `arm_upper_L`, `hand_R` and the rest),
so a pose can fit itself to any playermodel; `Set( parameter, value )` sets
graph values for the frame, and `Renderer` and `Helper` are the engine's own
objects for anything more. Ease in and out yourself (`SWRP.PawnAnimation.Blend`
helps), and drive it all from synced state, so every machine draws the same.
This runs every frame for every player on every machine, so leave at once
when there's nothing to do. `HoldsHands` doesn't stop attacks. The Handcuffs
addon holds cuffed players' hands behind their back this way.

To draw a body of your own in a player's place (a ragdoll while they're
knocked down), add `SWRP.IBodyStandIn` to the part: say so with `HidesBody`
and name the body with `BodyStandIn`. It works the same on an NPC part (see
[NPCs and vehicles](#npcs-and-vehicles)).

```csharp
public sealed class BrawlKnockdown : Component, SWRP.IPawnAddon, SWRP.IBodyStandIn
{
	[Sync( SyncFlags.FromHost )] public GameObject Ragdoll { get; set; }   // from SWRP.Ragdolls.Spawn, on the host

	public bool HidesBody => Ragdoll.IsValid();
	public SkinnedModelRenderer BodyStandIn => Ragdoll.IsValid() ? Ragdoll.Components.Get<SkinnedModelRenderer>() : null;
}
```

While a part `HidesBody`, the body and what's in hand aren't drawn on any
machine, a player's hands are held, nobody bumps into them (their capsule
passes through players and NPCs, as a downed player's does), and nobody sees
a nameplate over them. Their capsule stays where it is, so move it to your
body when you're done (`pawn.Teleport` or `npc.Teleport`, on the host) before
you stop hiding it. If they die while it's hidden, their death ragdoll starts
from `BodyStandIn`, where it lies and in its pose; take yours away then
(`IPawnEvents.OnDied` on a player, `npc.IsDead` on an NPC).
`SWRP.Ragdolls.Spawn( gameObject, name )` makes a networked ragdoll in the
body's pose (host only).

## Saving data about players

```csharp
public sealed class BountyRecord
{
	public int Collected { get; set; }
}

// Host:
var record = SWRP.AddonPlayerData.Update<BountyRecord>( pawn.SteamId, r => r.Collected++ );
var mine = SWRP.AddonPlayerData.GetForCharacter<BountyRecord>( pawn );
```

Your own class with public properties, saved as JSON on the server in
`server/addons/<your addon's id>/players/<steam id>.json` (never on players'
machines). `Get`, `Set`, `Update` and `Clear` keep one per player, shared by
all their characters, and work for players who are offline; `GetForCharacter`
and the rest keep one per character, for the one they're playing. `Get` hands
back a copy: change it with `Update` or `Set`. Writes reach the disk within a
minute and when the player leaves; each player's file holds up to 256 KB.
Host only: copy what players need to see onto a `[Sync]` property of your
part.

## Credits

```csharp
var credits = SWRP.Economy.Credits( pawn );                     // any machine
SWRP.Economy.Give( pawn, 100, "found a cache", this );          // host
if ( !SWRP.Economy.Take( pawn, 250, "bought a licence", out var error, this ) )
	SWRP.NotificationService.Notify( pawn.SteamId, error );
SWRP.Economy.Transfer( payer, pawn, 50, "paid a fine", out var why, this );
SWRP.Economy.Set( pawn, 0, "reset by event", this );
```

Each change writes an `[economy]` line to the server log with your addon's
name (pass `this`) and the reason. `Take` and `Transfer` only go ahead if
the payer has the full amount, and say why not in their `out` argument.

## Ammo

```csharp
foreach ( var gun in pawn.Hotbar.CarriedWeapons() )        // host
{
	if ( gun.Ammo + gun.Reserve >= gun.FullLoad ) continue;
	pawn.Hotbar.SetCarriedAmmo( gun.Slot, gun.Ammo, gun.Reserve + gun.Weapon.MagazineSize );
}
```

`CarriedWeapons()` lists every gun in the player's inventory, the one in hand
and the ones put away, each with its `Slot`, `Weapon`, the rounds in its
magazine (`Ammo`) and in reserve (`Reserve`), and `InHand`. A gun never drawn
has a full magazine and the reserve it comes with, which is its `FullLoad`.
`SetCarriedAmmo( slot, ammo, reserve )` changes a gun's ammo wherever it is;
one put away is drawn with it next time. Only guns with a magazine are
listed: a throwable's ammo is its stack in the inventory
(`Inventory.CountOf`, `TryAdd`). Both are host calls.

## Flags on jobs and regiments

Declare switches in your manifest; the server owner ticks them on jobs and
regiments in the Server Owner panel (an **Addons** section appears once an
addon declares one), and you check them anywhere:

```csharp
public override IEnumerable<SWRP.AddonFlag> Flags => new[]
{
	new SWRP.AddonFlag( "addon.bounty.hunter", "Bounty hunter", "Collects bounties and is paid double." ),
	new SWRP.AddonFlag( "addon.bounty.exempt", "No bounty", "", SWRP.AddonFlagFor.Regiments ),
};

// Anywhere:
if ( pawn.HasFlag( "addon.bounty.hunter" ) ) { }
```

A player has a flag when their job or their regiment has it ticked. Keys
start with `addon.` and your slug; ticks for an addon that isn't on the
server are kept.

## Chat commands

```csharp
public sealed class FlaresHowFarCommand : SWRP.ChatCommand
{
	public override SWRP.ChatCommandInfo Info =>
		new SWRP.ChatCommandInfo( "Flares", new[] { "howfar" }, "<player>", "Say how far a player is from you." );

	public override void Run( SWRP.Pawn sender, string args )   // host
	{
		// The first argument as an online player (quoted for a name with spaces);
		// TryTakeTarget tells the sender what's wrong when there's nobody by that name.
		if ( !SWRP.ChatCommands.TryTakeTarget( sender, args, "howfar", out var target, out _ ) ) return;
		SWRP.ChatCommands.NotifyInfo( sender, $"{target.DisplayName} is {target.WorldPosition.Distance( sender.WorldPosition ):0} units away." );
	}
}
```

`ChatCommandInfo` is the group it's listed under, its names (the first is the
main one), what goes after it, what it does, and who may use it:
`CommandUsers.Everyone` (the default), `Officers`, `NpcCommanders`, or
`Permission` with a key as the last argument. The gamemode checks that before
`Run`, lists the command in the help screen's Commands tab and the chat's list
as you type, and drops a name one of its own commands has. `Talks` says the
command puts the sender's words in chat, so a mute blocks it. `args` is
everything after the name, trimmed. `SWRP.ChatCommands` has the helpers:
`TryTakeArg( raw, out var arg, out var rest )` (the first argument, quoted
for a name with spaces, and the rest), `TryTakeTarget( sender, args,
commandName, out var target, out var rest )`, `FindPawnByName` (by name or
Steam ID), `NotifyInfo`, `NotifyError` and `NotifySuccess`.
`SWRP.ChatService.HostSendSystemTo( steamId, tag, text )` puts a line in one
player's chat.

## Chat filters

```csharp
// Censor.server.csx: host only
public sealed class CensorFilter : SWRP.IChatFilter
{
	public void Filter( SWRP.ChatContext message )
	{
		if ( message.Channel == SWRP.ChatChannel.OOC && message.Text.Contains( "http" ) )
			message.Block( "Links aren't allowed in OOC." );
		message.Text = message.Text.Replace( "darn", "****" );
	}
}
```

Every message a player sends (speech, `/me`, `/ooc`, radio, whispers and the
rest; not system messages) passes through each filter on the host, after the
gamemode's own mute, in order of the filters' class names. Change `Text`, add
to or take from `Recipients` (Steam ids; null means everyone), or
`Block( reason )`, which tells the sender the reason if there is one and skips
the filters after yours. `Sender`, `Channel`, `IsAction`, `Frequency` (the
radio channel) and `TargetSteamId` (a whisper's) say what it is.

## Admin commands and permissions

```csharp
public sealed class FlaresLightCommand : SWRP.AdminPlayerCommand
{
	public override SWRP.AdminCommand Info => new SWRP.AdminCommand
	{
		Id = "flares.light", Name = "Light a flare", Glyph = "🔥",
		Permission = "addon.flares.light", Description = "Light a flare at the player's feet.",
		Params = new[] { new SWRP.CommandParam { Key = "seconds", Label = "Burn seconds", Type = "number" } },
	};

	public override bool Run( SWRP.AdminCommandRun run )   // host
	{
		if ( run.Target.IsDead ) return run.Fail( "They're down." );
		FlaresFlare.LightAt( run.Target.WorldPosition, run.FloatArg( "seconds", 60f ) );
		run.TellTarget( $"{run.Actor.DisplayName} lit a flare at your feet." );
		run.AuditDetails = run.Arg( "seconds" );
		return true;
	}
}
```

The command is a button on the admin panel's Players tab (under a chip named
after your addon unless `Category` says otherwise), with its options filled in
first: `Type` is `text`, `number`, `duration`, `job`, `rank` or `training`.
The gamemode checks the permission and that the admin outranks the target,
runs it, and writes the audit log; `ButtonFace( target )` can change what the
button says for a toggle. `run` has `Actor`, `Target`, `Arg`, `IntArg`,
`FloatArg`, `Fail( why )`, `Tell`, `TellTarget` and `Announce`.

Permissions your addon checks start with `addon.` (`addon.flares.light`), are
declared in the manifest, and appear in the role editor under your addon's
name while it's on the server (a key a command names without declaring it is
listed too). The gamemode's own keys can be checked but not declared again.
Check one yourself with `SWRP.PermissionService.HasPermission( pawn, key )`.

## Server settings

```csharp
public sealed class FlaresSettings : SWRP.AddonSettings
{
	public override string Id => "flares";          // the file's name
	public override string Title => "Flares";
	public override string Description => "How flares burn and show.";

	[Property, Title( "Burn seconds" ), Range( 5f, 300f )] public float DefaultBurnSeconds { get; set; } = 60f;
	[Property, Title( "Show the flare count" )] public bool ShowCount { get; set; } = true;

	public override void OnChanged() { }            // every machine

	/// <summary>The values in use: the server's, else the defaults.</summary>
	public static FlaresSettings Values()
	{
		var saved = SWRP.AddonSettingsStore.Get<FlaresSettings>();
		return saved != null ? saved : new FlaresSettings();
	}
}
```

Each class is a section on the Server Owner panel's Settings tab, edited like
any content (**Apply** and **Discard**, for owners with `server.manage`). The
host keeps the values in `server/addons/<id>.json` in its data folder, clamps
numbers to their `[Range]`, and sends them to every player, joiners included.
Read them anywhere with `SWRP.AddonSettingsStore.Get<FlaresSettings>()`
(`Values()` above wraps it, with the defaults to fall back on), and call it
each time rather than keeping the result: a new instance comes when the
values change. The fields can be anything the
Server Owner panel edits: text, numbers, on/off, enums, colours and lists of
text. A `///` summary on a field is its description on the panel and
`[Title]` its label.

## HUD panels and menu tabs

A HUD panel is a class deriving from `SWRP.UI.AddonHudPanel`, built in code:

```csharp
using Sandbox.UI;

public sealed class FlaresHud : SWRP.UI.AddonHudPanel
{
	Label _count;
	int _burning = -1;
	TimeSince _sinceCounted;

	public FlaresHud()
	{
		AddClass( "anchor-top-right" );
		AddClass( "hud-plate" );
		var title = new Label();
		title.Text = "Flares";
		title.AddClass( "hud-title" );
		AddChild( title );
		_count = new Label();
		_count.AddClass( "hud-value" );
		AddChild( _count );
	}

	public override bool IsVisible( SWRP.Pawn local ) => _burning > 0;   // every frame

	public override void Tick()                                          // every frame
	{
		if ( _sinceCounted < 0.5f ) return;
		_sinceCounted = 0f;
		var burning = Game.ActiveScene.GetAllComponents<FlaresFlare>().Count();
		if ( burning == _burning ) return;
		_burning = burning;
		_count.Text = $"{burning} burning";
	}
}
```

It goes on the addon layer of the HUD, which hides with the rest of the HUD
(`/hud`), scales with it and steps aside while a menu is up. `IsVisible(
local )` is read every frame and `Tick()` runs every frame, so keep both
light; `Order` sorts panels. The layer's stylesheet gives you the gamemode's
look through classes you add with `AddClass`: `anchor-top-left`,
`anchor-top-centre`, `anchor-top-right`, `anchor-centre-left`,
`anchor-centre`, `anchor-centre-right`, `anchor-bottom-left`,
`anchor-bottom-centre`, `anchor-bottom-right` (where it sits, clear of the
gamemode's own corners); `hud-plate` (a dark card); `hud-title`, `hud-label`,
`hud-value`, `hud-muted` (text); `hud-row`, `hud-stack`, `hud-kv` (layout);
`hud-bar` with a child classed `fill` whose `Style.Width` you set;
`hud-pill`, `hud-keycap`; the colours `good`, `warn`, `bad`, `accent`; and
`clickable` on the panel for one that takes the mouse. For anything else set
`Style.*` in code (`label.Style.FontColor = Color.Orange;`,
`panel.Style.Display = DisplayMode.None;`).

A menu tab is a class deriving from `SWRP.UI.AddonMenuTab`: `Id`
(`flares.help`), `Title`, `Order`, `IsVisible( local )` and `Create()`, which
returns a fresh panel for the tab's body each time it opens. It goes in the
help screen (H) after Settings; with `Host => SWRP.UI.AddonMenuHost.Player`,
in the player menu's sidebar after Players, with `Icon` (a Material icon
name, `"science"`) beside its title; with `AddonMenuHost.Admin`, in the admin
panel (see [the admin panel](#the-players-list-and-the-admin-panel)). The help
screen's classes `section-title` and `hint` work in a help tab.
`SWRP.UI.AddonMenuTabs.Open( id )` opens the menu at your tab, from a key of
yours or a HUD button.

```csharp
using Sandbox.UI;

public sealed class FlaresHelpTab : SWRP.UI.AddonMenuTab
{
	public override string Id => "flares.help";
	public override string Title => "Flares";

	public override Panel Create()
	{
		var panel = new Panel();
		panel.Style.FlexDirection = FlexDirection.Column;
		var line = new Label();
		line.Text = "Use a flare from your hotbar to light one where you aim.";
		line.AddClass( "hint" );
		panel.AddChild( line );
		return panel;
	}
}
```

### Side cards: asking a player something

A side card is a small card on the right of the player's screen: a title, a
line or two, a timer, and up to two actions the player answers with the
gamemode's **Confirm** and **Decline** keys (F3 and F4 unless they changed
them; in the editor, whose game view takes the F-keys, U and M work too),
without opening a menu. Cards with actions queue: only the newest holds the
keys, on top of the stack with the keys shown on it, and one press answers
that card alone; the next one takes the keys once it's answered or runs out.

```csharp
// Host: ask one player. The answer comes back here; no network calls of your own.
SWRP.SideCards.ShowTo( pawn, new SWRP.SideCard
{
	Key = "trade.offer", Title = "Trade offer", Icon = "swap_horiz",
	Text = $"{seller.DisplayName} offers a rifle\nfor 250 credits",
	Seconds = 20f, ConfirmLabel = "Accept", DeclineLabel = "Decline",
}, ( who, accepted ) => { if ( accepted ) Log.Info( $"{who.DisplayName} took the rifle" ); } );

// The player's own game: a card your own code keeps up to date from synced state.
SWRP.SideCards.Show( new SWRP.SideCard
{
	Key = "flares.status", Title = "Flare lit", Text = "Burning for 60 s", Seconds = 60f,
} );
SWRP.SideCards.Close( "flares.status" );
```

`Key` is unique on the player's screen (prefix it with your slug): showing a
card with the same key replaces it. `Seconds` runs a timer bar down and takes
the card away when it's up (0 keeps it until it's closed). `Accent` colours
its edge, `Icon` is a Material Icons name, and `Order` sorts the cards without
actions under the queue (lowest first). On the player's own game a card can
do more: `OnConfirm` and `OnDecline` run there when the keys are pressed, and
a card with a `Body` (a function making a panel) opens up in place on
Confirm, freeing the mouse, so the player can fill it in; Escape folds it
back, and your panel's own buttons finish the job (`SideCards.Close` when it's
done). `SideCards.Expand( key )` opens one from your own code. `ShowTo` sends
the card's text, timer and labels; `CloseFor( pawn, key )` takes it away
again, and a card the player answers or lets run out is gone.

## Things in the world

The host can put objects of your own in the world: build a `GameObject`, add
components (yours too), and spawn it over the network. The template's
`FlaresFlare.LightAt` does this:

```csharp
public static GameObject LightAt( Vector3 position, float seconds )   // host
{
	var go = new GameObject( true, "Flare" );
	go.WorldPosition = position;
	go.Components.Create<ModelRenderer>().Model = Model.Load( "models/dev/sphere.vmdl" );
	go.Components.Create<FlaresFlare>().SecondsLeft = (int)seconds;
	go.NetworkSpawn();                       // every player sees it from now on
	return go;
}
```

Keep its state in `[Sync( SyncFlags.FromHost )]` properties, change it on the
host, and destroy the object on the host to take it away everywhere. Such
objects aren't in the spawn menu, the toolgun or undo, and aren't kept with
the map.

### Entities admins place

A class deriving from `SWRP.EntityKind` (SDK 11 for scripts) is a kind of
thing admins place: it's in the spawn menu's Entities list and the toolgun's
Entities mode, and the gamemode spawns it over the network, puts it on the
admin's undo, lets the physgun move it, checks the admin's `Permission`
(`admin.entity` unless you declare your own) and keeps it with `/savemap`.
Build the object in `Create`, on the host, without spawning it yourself. The
template's `FlaresBeaconKind.csx`, shortened:

```csharp
public sealed class FlaresBeaconKind : SWRP.EntityKind
{
	public override string Id => "flares.beacon";
	public override string Label => "Flare beacon";
	public override string Description => "A post that keeps a flare burning until it's removed.";
	public override string PreviewModel => "models/dev/box.vmdl";

	public override GameObject Create( SWRP.EntitySpawn spawn )   // host
	{
		if ( spawn.User.IsValid() && spawn.User.IsDead ) { spawn.Error = "Not while you're down."; return null; }
		var go = new GameObject( true, "Flare beacon" );
		go.WorldPosition = spawn.Position;
		go.WorldRotation = spawn.Rotation;
		var collider = go.Components.Create<BoxCollider>();
		collider.Scale = new Vector3( 12f, 12f, 64f );
		collider.Center = new Vector3( 0f, 0f, 32f );
		var post = new GameObject( go, true, "Post" );          // children go with it
		post.LocalPosition = new Vector3( 0f, 0f, 30f );
		post.LocalScale = new Vector3( 0.24f, 0.24f, 1.2f );
		post.Components.Create<ModelRenderer>().Model = Model.Load( "models/dev/box.vmdl" );
		return go;                               // the gamemode spawns it over the network
	}
}
```

Return null to refuse, with `spawn.Error` set to what the admin is told
(empty: "couldn't be placed there"). `EntitySpawn` has the admin (`User`, null
when the map's save lays it back in), `Position`, `Rotation`, `FromMap` and
`Options`. The rest is optional: `Place( user, trace )` (where it goes for an
aim; on the hit point facing the admin by default), `Save( entity )` and
`Load( entity, data )` (JSON kept with the map beyond its position),
`Describe( entity )` (the physgun's and toolgun's line), `OnRemoved( entity )`,
`Persists`, `Movable`, and options set in the spawn menu before placing one
(`HasOptions`, `DefaultOptions`, `CreateOptions`, `Summary`, `ReadOptions`,
`ApplyOptions`, `Actions`, `RunAction`). The host places any kind from code
too. The last argument, saved data, has to be passed in a call with `out`,
and not as a bare `null`:

```csharp
System.Text.Json.Nodes.JsonObject noData = null;
var turret = SWRP.EntityService.Spawn( SWRP.EntityKinds.Find( "otheraddon.turret" ), new SWRP.EntitySpawn { Position = position }, out var error, noData );
```

### Usable objects

A component implementing `SWRP.IInteractable` makes any object usable with
the Use key: `InteractRange`, `Prompt( looker )` (what the prompt says to this
player; null for nothing to do, read on every player's game, so from synced
state) and `Use( user )`, which the gamemode runs on the host with the range
checked again.

```csharp
public sealed class FlaresFlare : Component, SWRP.IInteractable
{
	[Sync( SyncFlags.FromHost )] public int SecondsLeft { get; set; }

	public float InteractRange => 96f;
	public string Prompt( SWRP.Pawn looker ) => $"Stamp out the flare ({SecondsLeft} s left)";
	public void Use( SWRP.Pawn user ) => GameObject.Destroy();   // host
}
```

## The map's own things

```csharp
var door = SWRP.MapObjects.Find<SWRP.Door>( "armoury_door" ).FirstOrDefault();
door.SetLocked( true );                       // nobody opens it, whatever their regiment
door.Open();                                  // opens it anyway, every part of it
SWRP.MapObjects.Fire( "hangar_lights", "TurnOff" );
SWRP.MapObjects.Send( SWRP.MapObjects.Teleporter( "bridge" ), pawn );
SWRP.MapObjects.SetText( screen, "Briefing at 1900", "Hangar 2" );
```

`MapObjects.All<T>()` lists every component of a type in the map (doors,
`MapButton`, `Teleporter`, `TextScreen`), `Find<T>( name )` the map entities
called that by the map's own wiring, and `Nearest<T>( position )` the
closest. `Fire` sends an input as the map would. A door's `IsLocked` is
synced, makes its prompt say Locked, and keeps out players and NPCs alike
until you unlock it; the map's own wiring and `Open()` still move it.
`SetText` keeps the screen's look, line by line. All host calls; nothing is
saved past the map.

## NPCs and vehicles

```csharp
var npc = SWRP.NpcService.Spawn( SWRP.SwrpResource<SWRP.NpcResource>.Find( "outlaw_raider" ), position, yaw );
npc.Brain.GiveOrder( SWRP.NpcOrderKind.GoTo, point, null );
var speeder = SWRP.VehicleService.Spawn( SWRP.SwrpResource<SWRP.VehicleResource>.Find( "barc_speeder" ), position, rotation );
```

NPC orders are `Hold`, `Follow` (whoever you pass as the last argument),
`Patrol`, `Wander` and `GoTo`; `IServerEvents` hears NPCs and vehicles spawn
and die, and players get in and out.

A component marked `SWRP.INpcAddon` is put on every NPC as it spawns, before
the network spawn, as `IPawnAddon` parts are on players, so its `[Sync]`
state reaches everyone. `SWRP.NpcAddonExtensions.GetNpc( this )` gives a part
its NPC. The host runs NPCs: change them there (`npc.Teleport`,
`npc.Motor.Crouch( true )`). A restrained NPC
(`npc.Effects.ApplyRestraint( seconds )`) stands where it is and doesn't move,
aim or fire until it's let go.

A new way of moving a vehicle is a class deriving from `SWRP.VehicleDrive`
(give it a `[Title]`). Once your addon is on the server, the Server Owner
panel's vehicle types get a **Drive** choice listing it; a vehicle type set to
it spawns with your drive instead of the gamemode's hover or flight. The
drive runs on the host: `ReadDriver()` gives the driver's keys and aim,
`UpdateIgnition`, `SetThrottle`, `Expect` and `CheckCrash` are the helpers the
gamemode's own drives use, and `Vehicle` and `Body` are the vehicle and its
rigidbody. Your drive derives from a gamemode component, so it can't have
`[Sync]` properties of its own: put synced state on a separate component. If
your addon is taken off, those vehicles go back to the gamemode's drive.

`VehicleDrive.KeyDown( rider, action )` reads any rider's key on the host. The
vehicle's `VehicleGuns` gives each gun's `OperatorOf` (its driver or gunner),
`AimOf` (how far it has turned and tipped), `MuzzlesNow` and `ShotDirection`.

## Rules: changing what the gamemode decides

Rule interfaces let an addon change a decision the gamemode makes: who can be
hurt and how much, when and where players respawn, who may take a job,
promotions, names, shops. Each works two ways: as a **part on players**
(`IPawnAddon`), asked about the player it's on, or as a **class of its own**
anywhere in your addon, asked about everyone. Every method is optional, every
call is guarded, and a class of its own is made fresh once per frame, so keep
nothing on it between calls. Most rules are asked on the host only, so a
`.server.csx` file suits them.

```csharp
// SafeZones.server.csx: host only
public sealed class SafeZonesRules : SWRP.IDamageRules
{
	public void ModifyDamage( SWRP.DamageContext hit )
	{
		var victim = hit.VictimPawn;
		if ( victim.IsValid() && victim.HasFlag( "addon.armour.heavy" ) && hit.IsExplosive )
			hit.Amount *= 0.5f;
	}
}
```

| Interface | Asked | What it decides |
|---|---|---|
| `IDamageRules` | host | `CanDamage( attacker, victim )`: whether a hit can land at all (also what bolts home on and NPCs go for). `ModifyDamage( DamageContext )`: change `Amount` or `Cancel()` each hit, attacks and falls or burning alike (`IsAttack`), before armour |
| `IRespawnRules` | host | `AdjustRespawnDelay( pawn, seconds )`; `ChooseSpawn( pawn, chosen, afterDeath )` (a cell, a medbay); `RespawnBlocked( pawn )` (hold a downed player until a medic comes: the text shows instead of the countdown) |
| `IJobRules` | host and the job menu | `JobBlocked( pawn, job )`: a locked job card shows the reason |
| `IRankRules` | host | `RankBlocked( actor, target, rank )`; `TrainingBlocked( trainer, target, training, regimentId )` |
| `INameRules` | host and the character screen | `AssignName( NameRequest )` (host): the name actually saved; `NameHint`, `PreviewName( typed, currentName )`: what the character screen says; `NormalizeName`; `NameProblem( name )` and `NameAlwaysAllowed( name )`: whether a name may be used, as it's typed and on the host |
| `IShopRules` | host and the shop screen | `BuyBlocked( buyer, vendor, entry )` (greys the entry with the reason), `AdjustPrice`, `CanAfford`, `PriceLabel` ("1 token"), `Refund`, `OnBought`, and your own currency with `HandlesPayment` and `Charge( buyer, vendor, entry, price )` (host: take it) |

The members ending in `Blocked`, `NameProblem` and `Charge` (SDK 11) answer
with text: **null** lets it happen as far as your rule goes, any other text
stops it and is what the player is told, and **empty** text stops it with the
gamemode's own words ("You can't take this job right now."). Compiled addons
may still implement the older forms with an `out` parameter (`CanTakeJob`,
`AllowRespawn`, `CanSetRank`, `CanStartTraining`, `IsValidName`, `CanBuy`,
`TakePayment`); scripts can't, and don't need to.

Rules asked on players' games as well as the host (names, shops) should read
synced state, or answer yes on a player's game and decide on the host.

### Character names

An addon can take over how characters are named: a number in front of every
name, a rank's prefix, a format of its own. `AssignName` runs on the host
only, at the moment a name is saved, and knows whose name it is: change
`request.Name` to save something else, or `request.Refuse( why )`.

```csharp
public sealed class CallsignNames : SWRP.INameRules
{
	public void AssignName( SWRP.NameRequest request )
	{
		// Keep the callsign a character already has; a new one gets a number.
		var callsign = request.OldName.Split( ' ' )[0];
		if ( !callsign.StartsWith( "K-" ) ) callsign = $"K-{Game.Random.Int( 100, 999 )}";
		request.Name = $"{callsign} {request.Typed}";
	}

	public string NameHint => "Type a nickname: your callsign is given to you.";
	public string PreviewName( string typed, string currentName ) => $"K-### {typed}";
}
```

`NameRequest` has the `SteamId` and `LifeId` of the character, its `OldName`
(empty for a new one), what was `Typed`, the `Reason` (`New`, `Rename`,
`Admin`) and the player's `Pawn` while it plays that character (null on the
character screen). What you set is only checked for being empty, over 32
characters or taken, so the name rules don't refuse your own format.
`NormalizeName` is different: the gamemode asks it whenever a name is looked
up, so it must give the same answer for the same name every time.

`NameProblem( name )` checks what the player typed, as they type it and again
on the host before `AssignName`: null for nothing wrong, or what's wrong (empty
for the gamemode's "That name isn't allowed here."). Any rule's problem
refuses the name. `NameAlwaysAllowed( name )` true lets a name through that
the gamemode's own rules (3 to 32 letters, numbers, spaces, hyphens,
apostrophes and full stops, with a letter) would refuse, "#1138" say; it still
can't be empty or over 32 characters, and a problem from any rule still wins.

```csharp
public sealed class CallsignNameCheck : SWRP.INameRules
{
	public string NameProblem( string name ) =>
		name.ToLowerInvariant().Contains( "admin" ) ? "Names can't pretend to be staff." : null;
}
```

On the host, `SWRP.CharacterNames.All` lists every name on the server in lower
case, archived characters' included, with whose it is (`TakenName`: `Name`,
`SteamId`, `LifeId`): read numbers you've given out from it rather than
keeping a list of your own.
`SWRP.CharacterNames.Rename( steamId, lifeId, name, out var error, this, false )`
renames a character, online or not; a pawn playing it shows the new name at
once. It goes in the admin log under your addon's name, unless the last
argument is `true` (quiet) for a name that follows from something already
logged (a new prefix after a promotion); a call with an `out` argument has to
pass every optional argument, in place. Renames by addons skip `AssignName`,
and every naming fires `IServerEvents.OnCharacterNamed`.

Downed players can be brought back by code: `pawn.ReviveInPlace( 0.5f )`
(where they lie, at half health; `IPawnEvents.OnRevived` hears it),
`pawn.RespawnNow()`, `pawn.SetRespawnIn( seconds )`.

## Your own powers, on-hit effects and weapon behaviours

Derive from `SWRP.PowerBehaviour`, `SWRP.OnHitEffect` or
`SWRP.WeaponBehaviour`, give it an `Id` and a `Label`, and server owners pick
it in the Server Owner panel: a power with **Kind: Addon** and your
**Behaviour**; a weapon's **On hit** entry with **Kind: Addon**, your **Addon
effect**, a **Strength** and **Seconds**; a weapon's **Behaviour** (under
Hooks). The gamemode keeps doing everything else (slots, energy, cooldowns,
ammo, fire rate, models, sounds). All run on the host; a fresh instance each
call.

```csharp
public sealed class MedicHealBurst : SWRP.PowerBehaviour
{
	public override string Id => "medic.burst";
	public override string Label => "Heal burst";

	public override void Cast( SWRP.PowerCast cast )
	{
		foreach ( var ally in cast.Targets() )                // in the power's range and arc
			ally.Health.Heal( cast.Power.Force );
	}
}

public sealed class GrappleGunBehaviour : SWRP.WeaponBehaviour
{
	public override string Id => "grapple.gun";
	public override string Label => "Grappling hook";

	public override bool OnShot( SWRP.WeaponShot shot )      // true: no bolt of its own
	{
		var hit = shot.Trace( 1500f );
		if ( hit.Hit && shot.Pawn.IsValid() ) shot.Pawn.Movement.WalkTo( hit.HitPosition, speed: 600f );
		return true;
	}
}
```

`PowerCast` has the caster, the power (its Range, ArcDegrees, Force, Damage,
DurationSeconds), `Origin`, `Forward`, `Targets()` and `Damage( target,
amount )`. `OnHitContext` has the attacker, the target (the victim, or the
attacker for **Apply to: Self**), the weapon and the entry (`Spec.Strength`,
`Spec.Seconds`). `WeaponShot` has the shooter, the weapon, the aim, the
muzzle, `Trace( range )` and `Damage( health, amount )`. `WeaponBehaviour`
also hears `OnHit` (every hit of the weapon, any kind) and, on every machine,
`OnEquipped`, `OnHolstered` and `OnHeldUpdate`; with `DrawsOwnImpacts => true`
the gamemode leaves out its own hit sparks where the weapon lands, for a
weapon that draws its own. `FireBlocked( shot )` (SDK 11) holds a shot back:
null lets it fire; any text holds it (nothing fires, no ammo is spent, the
trigger clicks) and tells the player, empty without a word. It's asked on the
shooter's machine as they pull the trigger and on the host before each shot,
so read synced state and keep it cheap:

```csharp
public override string FireBlocked( SWRP.WeaponShot shot ) =>
	shot.Trace( 120f ).Hit ? "Too close to fire the net." : null;
```

If your addon is taken off, those powers do nothing, the effects are skipped
and the weapons fire as usual.

## NPC routines

```csharp
public sealed class MarketShopkeeper : SWRP.NpcRoutine
{
	public override string Id => "market.shopkeeper";
	public override string Label => "Shopkeeper";

	public override void Tick( SWRP.NpcRoutineContext c )      // host, a few times a second
	{
		if ( c.Motor.IsMoving ) return;
		var side = c.State.ContainsKey( "side" ) ? (int)c.State["side"] : 1;
		c.State["side"] = -side;
		c.Motor.MoveTo( c.StandPoint( c.Post + Vector3.Left * 80f * side ), run: false );
	}
}
```

A routine is what an NPC does with no order and nothing to fight. Server
owners pick it as an NPC type's **Routine**; code sets it on one NPC with
`npc.Brain.RoutineId`. The context has the NPC, its `Motor` (`MoveTo`, `Stop`,
`IsMoving`, `LookAt`), its `Post` (home), `State` (notes kept on that NPC) and
`StandPoint( point )`. Fighting, orders and following still come first.

## Chat channels and radio networks

```csharp
public sealed class PoliceDispatch : SWRP.AddonChatChannel
{
	public override string Id => "police.dispatch";
	public override string Label => "Dispatch";
	public override Color Colour => new Color( 0.3f, 0.7f, 1f );
	public override string[] Commands => new[] { "dispatch", "disp" };
	public override HashSet<ulong> Recipients( SWRP.Pawn sender ) =>
		SWRP.Players.All.Where( p => p.HasFlag( "addon.police.officer" ) ).Select( p => p.SteamId ).ToHashSet();
}
```

A chat channel gets its own command (listed and completed like any), chip
and colour in the chat, and goes through the mute and the chat filters.
`Permission` limits who sees and uses the command, and `SpeakBlocked( sender )`
(SDK 11, host) decides each message: null lets it go, any text stops it and
tells the sender (empty: "You can't talk on" the channel).
`SWRP.AddonChatChannels.Send( id, pawn, text )` speaks on it from code.

```csharp
public override string SpeakBlocked( SWRP.Pawn sender ) =>
	sender.HasFlag( "addon.police.officer" ) ? null : "Only officers use dispatch.";
```

A `SWRP.RadioNetwork` (`Id`, `Label`, `Names`, `CanListen( pawn )`,
`CanTalk( pawn )`) is a radio channel beside Global, the regiment's, the
player's frequencies and the officers' channels: it shows in the radio panel
and wheel (K) and on the HUD, the radio cycles to it, `/channel <name>` picks
it, and voice and `/r` on it work as on any channel. Its optional `Colour`
(null for the usual blue) colours it everywhere, and `CanMute => false` keeps
players from muting it, as with Global. It's asked on every machine, so read
synced state.

A radio channel is a key: `RadioChannels.Global`, `"regiment:<id>"`,
`"freq:<frequency>"`, `"ch:<id>"` for an officer's channel, or `"net:<id>"`
for yours. `SWRP.RadioChannels.Channels( pawn )` lists a player's channels in
their order (the numbers the HUD, `/r2` and the Alt+1 to 4 keys use),
`Listens( pawn, key )` says the channel is on their radio and `Hears( pawn,
key )` that they haven't muted it; `Label`, `Caption`, `Colour` and `Describe`
put a key in words. `SWRP.OfficerChannels.All` lists the channels officers
have set up (`Name`, `Tag`, `Members`, `Talkers`, `Open`, `Keep`,
`OwnerName`); read them, the gamemode changes them. An `IChatFilter` sees a
radio message's channel key in `Frequency`.

## Voice

```csharp
public sealed class GagMuzzle : Component, SWRP.IPawnAddon, SWRP.IVoiceRules
{
	[Sync( SyncFlags.FromHost )] public bool Gagged { get; set; }

	public SWRP.VoiceHeard Hear( SWRP.Pawn speaker, SWRP.Pawn listener ) =>
		Gagged && speaker == SWRP.PawnAddonExtensions.GetPawn( this ) ? SWRP.VoiceHeard.Silent : SWRP.VoiceHeard.Default;
}
```

A part with `IVoiceRules` says how one player hears another: `Default`
(distance and radio, as usual), `Silent`, `Near` (from where the speaker
stands, however far), `Radio` (in the ear with the radio sound) or `Clear` (in
the ear, like a phone call). Parts on the speaker and on the listener are both
asked, every frame, on both machines: any `Silent` wins, otherwise the first
answer that isn't `Default`. Leave early when there's nothing to say.

## The camera and the gamemode's HUD

A part with `SWRP.IPawnCameraModifier` changes its player's view every frame
after the gamemode places the camera: `view.Position`, `view.Rotation`,
`view.FieldOfView`, and `view.Camera` for anything else (cutscenes, a turret
sight, a shake), in either view. Aiming still goes from the player's eyes.

### First person

Players see through their character's eyes or over the shoulder (the Y key,
or the server's rule). `pawn.Camera.IsFirstPerson` says which on the player's
own game, and a camera part's `view.FirstPerson` says whether the camera is at
the eyes this frame. In first person the player's head is hidden on their own
screen, and what's in their hands is drawn in view on its own; everyone else
sees the body as always, so nothing you do on the body changes.

- **Asking for a view:** a part with `SWRP.ICameraModeRule` asks for one while
  its `View` says so: `ViewRequest.FirstPerson` (a turret's sight,
  binoculars), `ViewRequest.ThirdPerson` (a cutscene) or `ViewRequest.None`.
  It goes before the player's own choice and the server's rule, and the
  player can't switch meanwhile; when two parts disagree, third person wins.
  Asked every frame on the player's own game.
- **Seen from outside anyway:** a player who's dead, emoting, seated,
  customizing, looking round their character, or lying in a body of yours
  (`IBodyStandIn`) is seen over the shoulder whatever they chose, and is back
  in first person after.
- **Hands:** while a part `HoldsHands`, nothing is drawn in view in their
  hands, and they see their own arms wherever your pose puts them (cuffed
  hands behind the back are out of sight).
- **Lights you put on a player:** in first person their arms and gun in view
  aren't where the body holds them, so a light near the body throws the
  body's shadow into their view. Turn its shadows off on their own screen
  while `pawn.Camera.FirstPersonAmount >= 0.5f`; everyone else keeps them.

### Sights on a weapon you ship

Aiming down the sights raises the gun to the eye, in first person and as
everyone sees it, and iron sights are read from the model's top. For a sight
its shape can't show, set it in the `.weapon` under **Sight**, in the model's
own space (like the grip points): **Has Sight**; **Sight Point**, the point
the eye looks through (the middle of a scope's back end, a sight's window, a
ring's hole); **Sight Lens Radius** in inches for a lens (the zoomed view is
shown on its glass) with **Sight Lens Shape** (Flat, Curved or Round),
**Sight Lens Fill** (below 1 keeps a rim) and **Sight Dot Only** (a red dot,
no cross); or **Sight Over Top** for a gun with no sights, aimed over its top
with the crosshair kept. A weapon whose ADS field of view is 20° or less shows
a full-screen scope instead. **First Person Support Point** and **First Person
Thumb Point** (under Grip Points) move the other hand in first person where
the `secondhand` point is no place for it.

### The HUD

A part with `SWRP.IHudRules` hides parts of the gamemode's own HUD on its
player's screen while `Hides( element )` says so: `Crosshair`,
`InteractPrompt`, `RadioIndicator`, `VehicleReticle`, `PlayerCard`,
`WeaponPanel`, `Hotbar`, `Powers`, `VoiceTalkers`, `VehicleHud`,
`DeathScreen`, `DamageFlash`, `DamageNumbers`, `Chat`, `Notifications`,
`Nameplates`. Pair it with an `AddonHudPanel` to replace one. `Hides` is
asked once a frame for each of the sixteen; give the part
`public bool HidesAnything => Carrying;` (SDK 11) and while it's false the
part is asked once a frame instead of sixteen times.

## The players list and the admin panel

Badges show on the Tab players list too (`BadgePlace.PlayerList`; the
default, `Everywhere`, includes it). An `SWRP.IPlayerListColumn` (`Id`,
`Title`, `Order`, `IsVisible( viewer )`, `Value( pawn, viewer )`) adds a
column to every row; it's asked on the viewer's game, so read synced state.

An `AddonMenuTab` with `Host => SWRP.UI.AddonMenuHost.Admin` is a view in the
admin panel (P): under `AdminGroup` (`"players"`, `"moderation"`, `"server"`,
or its own `"addons"` tab), for admins with its `Permission`. As with every
panel, the host must check whatever the panel asks it to do.

## Sounds and effects you can use

Your addon can play the gamemode's sounds and draw its fire, smoke and
explosions without shipping files of its own. Everything listed here is always
there: the gamemode's files come with the gamemode, and the rest is part of
s&box. A weapon package's sounds are there only when the server has that
package, so ship your own copy of any you need.

Sounds and effects play on the machine that calls them, for that player only.
So make them on every machine: from a component on a networked object (one of
your own objects, or a part on a player), which runs everywhere, when its
synced state says so. A dedicated server has no screen or speakers, so skip
them there:

```csharp
public sealed class DemoBarrel : Component
{
	[Sync( SyncFlags.FromHost )] public int Blasts { get; set; }   // the host adds one per blast
	int _shown = -1;

	protected override void OnUpdate()
	{
		if ( _shown < 0 ) _shown = Blasts;   // just arrived: don't replay old ones
		if ( Blasts == _shown ) return;
		_shown = Blasts;
		if ( Networking.IsHost && Networking.IsDedicatedServer ) return;

		SWRP.Explosion.Spawn( WorldPosition, 0.6f, 40f, 0f, pieces: 0 );
		SWRP.Explosion.Scorch( WorldPosition, 220f );
		SWRP.GunAudio.Blast( "", WorldPosition );
	}
}
```

### Sounds

`SWRP.SoundEventExtensions.PlayAt( "sounds/weapons/explosion.sound",
position )` plays one at a spot; `PlayOn( path, go, position )` plays one that
moves with an object. They're extension methods, so with `using SWRP;` at the
top of the file the short form works too:
`"sounds/weapons/explosion.sound".PlayAt( position )`. Both give back the
engine's `SoundHandle`, to change its `Volume` or `Stop()` it. `SWRP.GunAudio.Blast( sound, position )`
plays a bang that players far away hear too (an empty sound is the gamemode's
explosion).

The gamemode's:

| Path | What it is |
|---|---|
| `sounds/weapons/explosion.sound` | An explosion (`Explosion.DefaultSound`) |
| `sounds/weapons/rocket_flight.sound` | A rocket in flight |
| `sounds/weapons/bolt_flyby.sound` | A blaster bolt passing close |
| `sounds/weapons/bolt_hit_body.sound` | A bolt hitting a body (`GunAudio.BodyHit`) |
| `sounds/weapons/dry_fire.sound` | The trigger on an empty gun (`GunAudio.DryFire`) |
| `sounds/weapons/detonator_arm.sound`, `detonator_beep.sound`, `detonator_bounce.sound` | A thermal detonator armed, beeping, bouncing |
| `sounds/weapons/shell_in.sound`, `shell_rack.sound` | A shell loaded, a pump racked |
| `sounds/physgun/physgun_grab.sound`, `physgun_release.sound`, `physgun_freeze.sound`, `physgun_unfreeze.sound`, `physgun_hum.sound` | The physgun |
| `sounds/toolgun/toolgun_spawn.sound`, `toolgun_remove.sound` | The toolgun placing and removing |
| `sounds/radio/radio_on.sound`, `radio_off.sound` | The radio clicking on and off |
| `sounds/ui/notification.sound` | A notification |

s&box's:

| Path | What it is |
|---|---|
| `sounds/effects/fire/fire_burn_loop01.sound` | A fire crackling, 28 seconds; play it again when it ends (`VehicleFx.FireSound`) |
| `sounds/effects/explosion/explosion_small.sound` | A small explosion |
| `sounds/Impacts/Bullets/impact-bullet-<surface>.sound` | A bullet hitting `cloth`, `concrete`, `dirt`, `flesh`, `foliage`, `generic`, `glass`, `metal`, `plaster`, `plastic`, `sand`, `snow`, `water` or `wood` |
| `sounds/Impacts/Melee/impact-melee-<surface>.sound` | A melee hit on `cloth`, `concrete`, `dirt`, `flesh`, `glass`, `grass`, `metal`, `sand`, `snow` or `wood` |
| `sounds/footsteps/footstep-<surface>.sound` | A footstep on `concrete`, `dirt`, `glass`, `grass`, `metal` or `wood`; `concrete` and `wood` also have `-jump` and `-land` |
| `sounds/water/water_splash_medium.sound`, `water_bullet_impact.sound` | A splash, a shot into water |
| `sounds/kenney/ui/ui.button.press.sound` | UI clicks; the same folder has `ui.button.over`, `ui.button.deny`, `ui.navigate.forward`, `ui.navigate.back`, `ui.navigate.deny`, `ui.popup.message.open`, `ui.popup.message.close`, `ui.drag.start`, `ui.drag.stop` |

### Explosions, flashes and sparks

Ready-made, each one call:

| Call | What it draws |
|---|---|
| `Explosion.Spawn( centre, size, span, height )` | A full explosion: a white-hot flash, fireballs rolling into smoke, a rising cloud, sparks, burning pieces thrown out (`pieces`), a light and a shake for cameras close by. `size` 1 is a small vehicle, up to 4.5; a thermal detonator is about 0.6. `span` and `height` are how wide and tall what blew is. No sound: add `GunAudio.Blast` |
| `Explosion.Scorch( centre, radius )` | A burnt mark on the ground (or on the surface facing `normal`), which fades |
| `ImpactBurst.SpawnBlast( at, tint )` | A smaller blast: a flash, a light and sparks |
| `ImpactBurst.SpawnGlow( at, tint, size )` | A soft glow that pops and fades (the toolgun's) |
| `ImpactBurst.SpawnImpact( at, normal, tint )` | A hit spark on a surface |
| `ImpactBurst.SpawnMuzzle( at, forward, tint )` | A flash at a barrel |
| `Spark.Spawn( at, velocity, tint )` | One spark that flies and falls |

All are in `SWRP`. `Explosion.Spawn` draws about half as much for players who
set Effects to Low.

### Camera shakes

`SWRP.CameraShakes.At( position, radius, amplitude, frequency, seconds )`
(SDK 11) shakes the camera on this machine as the gamemode's explosions do:
full strength (`amplitude`, in units) at `position`, fading to nothing at
`radius`, jolting `frequency` times a second and dying out over `seconds` (at
most 10). Only a camera in range shakes, and only the view moves, never the
aim. Call it where your other effects are made, on every machine (it does
nothing on a dedicated server); from the host, `SWRP.CameraShakes.Broadcast(
… )` does the same on every machine. A small explosion of the gamemode's is
about `( position, 1250f, 5.5f, 28f, 0.8f )`:

```csharp
SWRP.Explosion.Spawn( WorldPosition, 0.6f, 40f, 0f, pieces: 0, shake: false );
SWRP.CameraShakes.At( WorldPosition, 900f, 3f, 24f, 0.5f );   // a softer shake of your own
```

### Fire and smoke

`SWRP.VehicleFx` names s&box's animated fire and smoke images, 64 frames each:
`Fireball` (rolling into dark smoke), `Flash` (a white-hot burst), `Flames` (a
loop), `SmokeCloud` and `SmokeBillow` (darker), plus `Ember`, a still glowing
dot. s&box has more in the same folders, `textures/particles/flame/` and
`textures/particles/smoke/`. `VehicleFx.Particles( go, texture, max,
additive )` makes a particle effect drawn with one; `VehicleFx.Range`,
`Curve` and `InDisc` fill in its values; a `VehicleFx.Stream` feeds it a set
number a second from a point that can move. `VehicleFx.Object` makes an
object for it that isn't networked or saved, and `VehicleFx.Low` says the
player chose fewer particles.

A steady fire, as on a burning wreck:

```csharp
public sealed class CampCampfire : Component
{
	SWRP.VehicleFx.Stream _flames;
	SoundHandle _crackle;

	protected override void OnStart()
	{
		if ( Networking.IsHost && Networking.IsDedicatedServer ) return;
		var go = SWRP.VehicleFx.Object( "Campfire flames", WorldPosition );
		var fx = SWRP.VehicleFx.Particles( go, SWRP.VehicleFx.Flames, 24, additive: false, loopsPerSecond: 0.45f );
		fx.Lifetime = SWRP.VehicleFx.Range( 0.9f, 1.5f );
		fx.Tint = new Color( 1f, 0.85f, 0.7f );
		fx.Brightness = 1.7f;
		fx.Alpha = SWRP.VehicleFx.Curve( (0f, 0f), (0.15f, 1f), (0.7f, 0.85f), (1f, 0f) );
		fx.Scale = SWRP.VehicleFx.Range( 80f, 130f );
		fx.ApplyRotation = false;
		_flames = new SWRP.VehicleFx.Stream( fx );
		_flames.Spread = 12f;
		_flames.StandOnPoint( SWRP.VehicleFx.FlameFoot );   // the flames grow up from the point
	}

	protected override void OnUpdate()
	{
		if ( _flames == null ) return;
		_flames.Feed( 5f, WorldPosition );   // flames a second
		if ( _crackle == null || _crackle.IsStopped || _crackle.Finished )
			_crackle = SWRP.SoundEventExtensions.PlayOn( SWRP.VehicleFx.FireSound, GameObject, WorldPosition );
	}

	protected override void OnDestroy()
	{
		_crackle?.Stop();
		_flames?.Object.Destroy();
	}
}
```

A one-off puff is the same effect fed by hand: `fx.Emit( position, 0f )` for
each particle, with its own `Velocity`, on an object that removes itself
(`go.Components.Create<SWRP.AutoDestroy>().Lifetime = 5f`). A
`SWRP.FadingLight` (`Radius`, `Peak`, `Seconds`) adds a light that flares and
fades.

## Hooks for scripts (SDK 11)

A script can't write a member with an `out` parameter, so every SDK hook that
answers through one has a twin a script can write (Galaxy Wars RP v1.7.35, SDK
11). The twin answers with **text**: **null** for no objection (or "it
worked"), any other text for the refusal the player is told, and **empty**
text to refuse with the gamemode's own words, or without a word where it said
nothing before. The gamemode still calls the older member, which asks the
twin unless a compiled addon wrote it, so both kinds of addon work. Write
`SdkVersion => 11` in your manifest when you use them.

| Write this (SDK 11) | In place of | Empty text means |
|---|---|---|
| `EntityKind.Create( spawn )`: the object, or null with `spawn.Error` | `Spawn( spawn, out error )` | "couldn't be placed there" |
| `WeaponBehaviour.FireBlocked( shot )` | `CanFire( shot, out reason )` | held, nothing said |
| `IActionBlocker.BlockReason( action )` | `Blocks( action, out reason )` | blocked, nothing said |
| `IPawnInteractable.Interact( user )` | `OnUsed( user, out error )` | didn't happen, nothing said |
| `IJobRules.JobBlocked( pawn, job )` | `CanTakeJob( pawn, job, out reason )` | "You can't take this job right now." |
| `IRankRules.RankBlocked( actor, target, rank )` | `CanSetRank( …, out reason )` | "can't be given that rank right now" |
| `IRankRules.TrainingBlocked( trainer, target, training, regimentId )` | `CanStartTraining( …, out reason )` | "That training can't start right now." |
| `IRespawnRules.RespawnBlocked( pawn )` | `AllowRespawn( pawn, out waitingFor )` | "Waiting to respawn" |
| `INameRules.NameProblem( name )`, `NameAlwaysAllowed( name )` | `IsValidName( name, out error )` | "That name isn't allowed here." |
| `IShopRules.BuyBlocked( buyer, vendor, entry )` | `CanBuy( …, out reason )` | greyed with its usual line; "You can't buy that." |
| `IShopRules.Charge( buyer, vendor, entry, price )` | `TakePayment( …, out error )` | "You can't pay for that." |
| `AddonChatChannel.SpeakBlocked( sender )` | `CanSpeak( sender, out reason )` | "You can't talk on" the channel |
| `ToolMode.Click( user, secondary, origin, direction )` | `Use( …, out error )` | did nothing, nothing said |

Each is asked where the older one was: see its section for when and on which
machine. A short example of each:

```csharp
// Things admins place (Entities admins place)
public override GameObject Create( SWRP.EntitySpawn spawn )
{
	if ( spawn.Position.z < -5000f ) { spawn.Error = "Too deep to place a beacon."; return null; }
	var go = new GameObject( true, "Beacon" );
	go.WorldPosition = spawn.Position;
	return go;
}

// A weapon behaviour: hold the shot
public override string FireBlocked( SWRP.WeaponShot shot ) => shot.Trace( 120f ).Hit ? "Too close to fire." : null;

// A part on players: stop them doing things
public string BlockReason( SWRP.PawnAction action ) => Carrying && action == SWRP.PawnAction.Attack ? "Put the crate down first." : null;

// A part on players: Use on them
public string UsePrompt( SWRP.Pawn looker ) => "Search";
public string Interact( SWRP.Pawn user ) => Searched ? "Already searched." : null;   // null: it happened

// Jobs
public string JobBlocked( SWRP.Pawn pawn, SWRP.JobResource job ) =>
	job.Id == "flares_medic" && !pawn.HasFlag( "addon.flares.medic" ) ? "Medics need their licence." : null;

// Ranks and trainings
public string RankBlocked( SWRP.Pawn actor, SWRP.Pawn target, SWRP.RegimentRank rank ) => Probation( target ) ? "On probation: no promotions." : null;
public string TrainingBlocked( SWRP.Pawn trainer, SWRP.Pawn target, SWRP.RegimentTraining training, string regimentId ) => null;

// Respawning: hold a downed player
public string RespawnBlocked( SWRP.Pawn pawn ) => MedicNear( pawn ) ? "Waiting for a medic" : null;

// Names: checked as they're typed and on the host
public string NameProblem( string name ) => name.Length > 20 ? "Keep it to 20 characters." : null;
public bool NameAlwaysAllowed( string name ) => name.StartsWith( "#" );

// Shops: who may buy, and your own currency
public string BuyBlocked( SWRP.Pawn buyer, SWRP.Vendor vendor, SWRP.VendorEntry entry ) => entry.BuyPrice > 5000 && !Vip( buyer ) ? "VIPs only." : null;
public bool HandlesPayment( SWRP.Pawn buyer, SWRP.Vendor vendor, SWRP.VendorEntry entry ) => true;
public string Charge( SWRP.Pawn buyer, SWRP.Vendor vendor, SWRP.VendorEntry entry, int price ) => TakeTokens( buyer, price ) ? null : "Not enough tokens.";

// A chat channel
public override string SpeakBlocked( SWRP.Pawn sender ) => sender.IsDead ? "The dead don't talk on dispatch." : null;

// A toolgun mode (a class deriving from SWRP.ToolMode: Id, Label, Permission, PrimaryHint, SecondaryHint)
public override string Click( SWRP.Pawn user, bool secondary, Vector3 origin, Vector3 direction )
{
	var hit = Aim( user, origin, direction, 4000f );   // what the aim hits, past the admin
	if ( !hit.Hit ) return "";
	MarkAt( hit.HitPosition );
	return null;
}
```

(`Probation`, `MedicNear`, `Vip`, `TakeTokens` and `MarkAt` stand for your own
code.) Also new in SDK 11: [settings per item](#settings-per-item),
`ItemBehaviour.UseLabel`, `IHudRules.HidesAnything` ([the HUD](#the-hud)) and
[camera shakes](#camera-shakes).

The gamemode asks `IBodyStandIn.HidesBody`, `IPawnAnimator.HoldsHands` and
`IHudRules.Hides` at most once a frame for each body (and again in each fixed
update), however often it reads them, so a change your part makes to what they
say shows from the next frame.

## Rules for addons

- **Prefix every class name** with your addon's name: every addon's scripts
  share one namespace ([why](#one-namespace-for-every-addon)).
- **Prefix every id with your slug:** item ids, behaviour ids, command names,
  settings ids, tab ids and permission keys (`addon.<slug>.…`). The
  gamemode's own ids always win a clash; between addons the first by class
  name does, and the loser is dropped with a warning.
- **Keep the whole addon in one folder**, with its manifest at the top, and
  name the folder after your slug.
- **Items are `.item` files with an `ItemBehaviour`**; scripts can't add file
  types.
- **Derive from `Component` directly** for anything with `[Sync]`, never from
  a gamemode component.
- **Nothing static that changes:** statics are `const`, `static readonly` or
  methods; shared values that change live on a `static readonly` holder
  object ([how](#what-scripts-cant-do)).
- **The host decides.** Each hook says where it runs; game state changes on
  the host, and what others need to see is `[Sync]`ed. The gamemode owns the
  network calls behind every surface (commands, settings, items, side cards),
  so an addon needs none of its own for them.
- **Host-only code goes in `.server.csx` files**; secrets go in a server's
  own scripts folder, not a Workshop upload.
- **Keep per-frame code light** ([how](#per-frame-cost)): `IsVisible`,
  `Tick`, `Badges`, `SpeedMultiplier`, `Prompt`, `Animate`, `Hear`, `Hides`,
  `OnHeldUpdate` and the gear members run every frame.
- **A hook that throws is logged once** per hook (later failures there
  aren't logged), and the game carries on without it.
- **Watch `GwrpSdk.Version`:** the [changelog](CHANGELOG.md) says what
  changed in each; update `SdkVersion` when you've checked your addon
  against a new one.
