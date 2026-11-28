/// <summary>
/// A part on every player. A component marked IPawnAddon is put on each
/// player's object before it's spawned over the network, so its [Sync] state
/// reaches everyone, players who join later included. Derive from Component
/// directly, never from a gamemode component, or the engine can't make the
/// [Sync] code.
///
/// This one is a glide pack: hold Jump while falling and you fall slowly. The
/// player's own machine moves their body, so the glide runs there and syncs
/// Gliding to everyone else, who see a Gliding tag on the player's nameplate
/// (IPawnBadges). They can't attack while gliding (IActionBlocker), and
/// landing from a glide slows them for a second (IMovementModifier).
/// </summary>
public sealed class FlaresGlidePack : Component, SWRP.IPawnAddon, SWRP.IPawnBadges, SWRP.IActionBlocker, SWRP.IMovementModifier
{
	/// <summary>How fast a glide falls, in units a second.</summary>
	const float FallSpeed = 90f;

	/// <summary>Set by the player's own machine, seen by everyone.</summary>
	[Sync] public bool Gliding { get; set; }

	TimeSince _sinceLanding = 10f;
	SWRP.Pawn _pawn;
	Rigidbody _body;

	protected override void OnFixedUpdate()
	{
		// Every machine runs this for every player: leave at once unless this
		// is the player's own machine, so it costs next to nothing elsewhere.
		if ( IsProxy ) return;
		if ( !_pawn.IsValid() ) _pawn = SWRP.PawnAddonExtensions.GetPawn( this );
		if ( !_pawn.IsValid() || !_pawn.Controller.IsValid() ) return;

		var airborne = _pawn.Controller.IsAirborne;
		var falling = airborne && (Gliding || _pawn.Velocity.z < -FallSpeed);
		var wants = falling && Input.Down( "Jump" ) && _pawn.Can( SWRP.PawnAction.Move );
		if ( Gliding && !airborne ) _sinceLanding = 0f;
		// Written only when it changes, so nothing is sent the rest of the time.
		if ( Gliding != wants ) Gliding = wants;
		if ( !wants ) return;

		if ( !_body.IsValid() ) _body = Components.Get<Rigidbody>();
		if ( !_body.IsValid() || !_body.PhysicsBody.IsValid() ) return;
		_body.PhysicsBody.Velocity = _body.PhysicsBody.Velocity.WithZ( -FallSpeed );
	}

	/// <summary>Asked every frame by every machine that draws the player:
	/// read synced state, and hand back nothing new when there's no badge.</summary>
	public IEnumerable<SWRP.PawnBadge> Badges( SWRP.Pawn viewer )
	{
		if ( !Gliding ) return Enumerable.Empty<SWRP.PawnBadge>();
		return new[] { new SWRP.PawnBadge( "Gliding", new Color( 0.5f, 0.85f, 1f ), SWRP.BadgePlace.Nameplate ) };
	}

	/// <summary>No attacking while gliding. Null lets the player do it; text
	/// stops them and is what they're told. Asked often, on whichever machine
	/// asks, so it reads the synced Gliding, and it's one comparison when
	/// they aren't gliding.</summary>
	public string BlockReason( SWRP.PawnAction action )
	{
		if ( !Gliding ) return null;
		return action == SWRP.PawnAction.Attack ? "Not while you're gliding." : null;
	}

	/// <summary>Half speed for a second after landing from a glide.</summary>
	public float SpeedMultiplier => _sinceLanding < 1f ? 0.5f : 1f;
}
