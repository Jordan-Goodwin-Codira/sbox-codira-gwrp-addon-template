using Sandbox.UI;

/// <summary>
/// A panel on the HUD, built in code (scripts can't use Razor). The gamemode
/// puts one of each AddonHudPanel on its addon layer, which hides with the
/// rest of the HUD, scales with it and steps aside while a menu is up. The
/// layer's stylesheet gives the gamemode's look through classes: here
/// anchor-top-right puts the panel in that corner, hud-plate is the dark
/// card, hud-title, hud-value and hud-pill style the text, and good colours
/// it green.
/// </summary>
public sealed class FlaresHud : SWRP.UI.AddonHudPanel
{
	Label _count;
	Label _gliding;

	// What it shows, worked out twice a second rather than every frame.
	TimeSince _sinceCounted = 10f;
	int _burning;
	bool _showCount;
	bool _isGliding;
	FlaresGlidePack _pack;

	// What the labels show now, so they're only changed when that differs.
	int _shownBurning = -1;
	bool _shownGliding = true;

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

		_gliding = new Label();
		_gliding.Text = "Gliding";
		_gliding.AddClass( "hud-pill" );
		_gliding.AddClass( "good" );
		AddChild( _gliding );
	}

	/// <summary>Read every frame: shown while gliding, or while the server
	/// wants the count and a flare is burning.</summary>
	public override bool IsVisible( SWRP.Pawn local )
	{
		if ( _sinceCounted > 0.5f )
		{
			_sinceCounted = 0f;
			_burning = Game.ActiveScene.IsValid() ? Game.ActiveScene.GetAllComponents<FlaresFlare>().Count() : 0;
			_showCount = FlaresSettings.Values().ShowCount;
		}
		_isGliding = IsGliding( local );
		return _isGliding || _showCount && _burning > 0;
	}

	/// <summary>Every frame while it's up: the labels change only when what
	/// they say does.</summary>
	public override void Tick()
	{
		if ( _burning != _shownBurning )
		{
			_shownBurning = _burning;
			_count.Text = $"{_burning} burning";
		}
		if ( _isGliding != _shownGliding )
		{
			_shownGliding = _isGliding;
			_gliding.Style.Display = _isGliding ? DisplayMode.Flex : DisplayMode.None;
		}
	}

	/// <summary>Whether this player's glide pack is gliding. The part is looked
	/// up once, then kept until the player's object changes.</summary>
	bool IsGliding( SWRP.Pawn local )
	{
		if ( !local.IsValid() ) return false;
		if ( !_pack.IsValid() || _pack.GameObject != local.GameObject ) _pack = local.Components.Get<FlaresGlidePack>();
		return _pack.IsValid() && _pack.Gliding;
	}
}
