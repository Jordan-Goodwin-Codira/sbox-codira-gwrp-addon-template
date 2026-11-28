/// <summary>
/// A burning flare in the world: a networked object the host makes with
/// LightAt, so every player sees it. It burns down on the host, and everyone
/// sees the same seconds left because SecondsLeft is synced from the host.
/// Players stamp it out with Use, which the gamemode offers for any component
/// that is IInteractable (the prompt is read on every player's game, so it
/// shows synced state).
/// </summary>
public sealed class FlaresFlare : Component, SWRP.IInteractable
{
	[Sync( SyncFlags.FromHost )] public int SecondsLeft { get; set; }

	TimeSince _sinceTick;

	/// <summary>Host: light a flare at a spot, burning for this many seconds.
	/// Builds the object and spawns it over the network. Null on a player's
	/// game, which can't spawn things for everyone.</summary>
	public static GameObject LightAt( Vector3 position, float seconds )
	{
		if ( !Networking.IsHost ) return null;
		var go = new GameObject( true, "Flare" );
		go.WorldPosition = position;
		go.WorldScale = 0.25f;
		var renderer = go.Components.Create<ModelRenderer>();
		renderer.Model = Model.Load( "models/dev/sphere.vmdl" );
		renderer.Tint = new Color( 1f, 0.35f, 0.1f );
		var collider = go.Components.Create<SphereCollider>();
		collider.Radius = 16f;
		var light = go.Components.Create<PointLight>();
		light.LightColor = new Color( 1f, 0.45f, 0.15f ) * 4f;
		light.Radius = 400f;
		var flare = go.Components.Create<FlaresFlare>();
		flare.SecondsLeft = (int)MathF.Max( 1f, seconds );
		go.NetworkSpawn();
		return go;
	}

	protected override void OnStart()
	{
		_sinceTick = 0f;
	}

	protected override void OnFixedUpdate()
	{
		// Players' games only draw it: leave straight away there. The host
		// counts it down once a second.
		if ( !Networking.IsHost || _sinceTick < 1f ) return;
		_sinceTick = 0f;
		SecondsLeft--;
		if ( SecondsLeft <= 0 ) GameObject.Destroy();
	}

	public float InteractRange => 96f;

	public string Prompt( SWRP.Pawn looker ) => $"Stamp out the flare ({SecondsLeft} s left)";

	/// <summary>Host: a player pressed Use on it (the gamemode checked the range).</summary>
	public void Use( SWRP.Pawn user )
	{
		SWRP.NotificationService.Notify( user.SteamId, "You stamp the flare out." );
		GameObject.Destroy();
	}
}
