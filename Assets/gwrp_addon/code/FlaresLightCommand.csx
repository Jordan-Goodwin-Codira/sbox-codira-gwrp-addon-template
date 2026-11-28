/// <summary>
/// An admin command: a button on the admin panel's Players tab, under a chip
/// named after the addon, with its option filled in first. The gamemode
/// checks that the admin has the permission and outranks the player, runs it
/// on the host and writes the audit log. The id is prefixed with the addon's
/// slug so it can't clash with another addon's.
/// </summary>
public sealed class FlaresLightCommand : SWRP.AdminPlayerCommand
{
	public override SWRP.AdminCommand Info => new SWRP.AdminCommand
	{
		Id = "flares.light",
		Name = "Light a flare",
		Glyph = "🔥",
		Permission = "addon.flares.light",
		Description = "Light a flare at the player's feet.",
		Params = new[] { new SWRP.CommandParam { Key = "seconds", Label = "Burn seconds", Type = "number", Placeholder = "60" } },
	};

	public override bool Run( SWRP.AdminCommandRun run )
	{
		var seconds = run.FloatArg( "seconds", FlaresSettings.Values().DefaultBurnSeconds );
		if ( seconds <= 0f ) return run.Fail( "Give it a number of seconds above 0." );
		var flare = FlaresFlare.LightAt( run.Target.WorldPosition + Vector3.Up * 4f, seconds );
		if ( !flare.IsValid() ) return run.Fail( "The flare couldn't be lit." );
		run.TellTarget( $"{run.Actor.DisplayName} lit a flare at your feet." );
		run.AuditDetails = $"{seconds:0} s";
		return true;
	}
}
