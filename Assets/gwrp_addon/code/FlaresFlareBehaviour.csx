/// <summary>
/// What a flare item does. Scripts can't add item file types of their own,
/// so the addon ships an ordinary item (gameresources/items/flare.item) whose
/// Kind is Addon and whose Behaviour is this class's Id. Server owners can
/// make more flare items on the Items tab the same way (Use Kind: Addon,
/// Behaviour: Flare). The item keeps its own numbers: its Use Range is how
/// far the flare can be thrown, and its cooldown, stack and Consume On Use
/// work as for any item. Each flare item also has a Burn seconds of its own
/// (ItemFields), so a server can sell short and long flares.
/// </summary>
public sealed class FlaresFlareBehaviour : SWRP.ItemBehaviour
{
	public override string Id => "flares.flare";
	public override string Label => "Flare";

	/// <summary>Addon, the default: only items that name this behaviour. A
	/// behaviour can instead drive every item of a built-in kind, as the
	/// Handcuffs addon drives every Restraint item with
	/// <c>=&gt; SWRP.ItemKind.Restraint</c>. Taking a kind the gamemode
	/// handles itself (Healing, say) replaces what it does for all of them.</summary>
	public override SWRP.ItemKind TakesKind => SWRP.ItemKind.Addon;

	/// <summary>Settings every flare item has of its own, shown on the Items
	/// tab under the item's Behaviour settings. Its id ("burn") is the key the
	/// value is kept under on each item, so keep it the same between versions.
	/// Made new on each read, as the Items tab asks.</summary>
	public override SWRP.ItemBehaviourField[] ItemFields => new[]
	{
		SWRP.ItemBehaviourField.Number( "burn", "Burn seconds", 0f, 0f, 300f,
			"How long a flare from this item burns. 0 uses the Burn seconds in the server's Flares settings.", 1f ),
	};

	/// <summary>How long a flare from this item burns: the item's own Burn
	/// seconds, or the server's Flares setting while that is 0. Any machine,
	/// cheap enough to read every frame.</summary>
	public static float BurnSeconds( SWRP.ItemResource item )
	{
		var own = item.BehaviourNumber( "burn", 0f );   // 0: the default declared above
		return own > 0f ? own : FlaresSettings.Values().DefaultBurnSeconds;
	}

	public override string KindLabel( SWRP.ItemResource item ) => "Flare";

	public override string UseSummary( SWRP.ItemResource item ) =>
		$"Lights a flare for {BurnSeconds( item ):0} s";

	public override string WhatItDoes( SWRP.ItemResource item ) =>
		$"Drops a flare where you aim, up to {item.UseRange:0} units away, that burns for {BurnSeconds( item ):0} seconds.";

	public override bool CanUseFromMenu( SWRP.ItemResource item ) => false;

	/// <summary>Host: the player clicked with it in hand. True uses one up
	/// (if the item's Consume On Use says so) and starts its cooldown; false
	/// tells the player use.Error and takes nothing.</summary>
	public override bool Use( SWRP.ItemUse use )
	{
		var range = use.Item.UseRange;
		var trace = use.Trace( range );
		if ( !trace.Hit )
		{
			use.Error = "Aim at the ground nearby to light a flare.";
			return false;
		}
		FlaresFlare.LightAt( trace.HitPosition + trace.Normal * 4f, BurnSeconds( use.Item ) );
		use.Notify( "Flare lit." );
		return true;
	}
}
