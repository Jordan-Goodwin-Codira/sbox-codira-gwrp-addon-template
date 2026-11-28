// Host only. A file whose name ends in .server.csx runs on the server and
// nowhere else: s&box doesn't send it to players' games. Use it for code only
// the host needs. (A Workshop upload is still a download anyone can open, so
// keep real secrets in a server's own scripts folder, not in a Workshop addon.)

/// <summary>
/// Lights a flare where a player goes down, so medics can find them, while
/// the Flare where players go down setting is on. IServerEvents hears what
/// happens across the game, on the host: write only the methods you need. The
/// gamemode makes a fresh one for each event, so keep nothing on it.
/// </summary>
public sealed class FlaresDownedFlare : SWRP.IServerEvents
{
	public void OnPawnDied( SWRP.Pawn pawn, SWRP.DamageSource lastHit )
	{
		var settings = FlaresSettings.Values();
		if ( !settings.FlareWhereDown || !pawn.IsValid() ) return;
		FlaresFlare.LightAt( pawn.WorldPosition + Vector3.Up * 4f, settings.DefaultBurnSeconds );
	}
}
