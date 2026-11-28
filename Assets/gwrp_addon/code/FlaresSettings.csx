/// <summary>
/// The addon's section on the Server Owner panel's Settings tab. The host
/// keeps the values in its data folder (server/addons/flares.json) and sends
/// them to every player, so read them anywhere with Values().
/// </summary>
public sealed class FlaresSettings : SWRP.AddonSettings
{
	public override string Id => "flares";
	public override string Title => "Flares";
	public override string Description => "How flares burn and show.";

	/// <summary>How long a flare burns: one lit from a flare item whose own
	/// Burn seconds is 0, one lit where a player goes down, and one the admin
	/// command lights when the admin types no number.</summary>
	[Property, Title( "Burn seconds" ), Range( 5f, 300f )]
	public float DefaultBurnSeconds { get; set; } = 60f;

	/// <summary>Whether the HUD counts the flares burning on the map.</summary>
	[Property, Title( "Show the flare count" )]
	public bool ShowCount { get; set; } = true;

	/// <summary>Whether a flare is lit where a player goes down, so medics can find them.</summary>
	[Property, Title( "Flare where players go down" )]
	public bool FlareWhereDown { get; set; } = true;

	/// <summary>Every machine: the values changed, or arrived from the host.</summary>
	public override void OnChanged() =>
		Log.Info( $"[flares] settings: {DefaultBurnSeconds:0} s, count {(ShowCount ? "shown" : "hidden")}, flare where down {(FlareWhereDown ? "on" : "off")}" );

	/// <summary>The values in use: the server's, else the defaults. Call it
	/// each time you need them rather than keeping the result: a new instance
	/// comes when the values change.</summary>
	public static FlaresSettings Values()
	{
		var saved = SWRP.AddonSettingsStore.Get<FlaresSettings>();
		return saved != null ? saved : new FlaresSettings();
	}
}
