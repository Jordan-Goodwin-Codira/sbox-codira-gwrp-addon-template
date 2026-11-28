/// <summary>
/// A chat command: /flares says how many flares are burning and how far the
/// nearest is. It's listed in the help screen's Commands tab and in the
/// chat's list as you type, and runs on the host. A name that one of the
/// gamemode's own commands has is dropped.
/// </summary>
public sealed class FlaresCommand : SWRP.ChatCommand
{
	public override SWRP.ChatCommandInfo Info =>
		new SWRP.ChatCommandInfo( "Flares", new[] { "flares" }, "", "Say how many flares are burning, and how far the nearest is." );

	public override void Run( SWRP.Pawn sender, string args )
	{
		var count = 0;
		var nearest = float.MaxValue;
		foreach ( var flare in sender.Scene.GetAllComponents<FlaresFlare>() )
		{
			count++;
			nearest = MathF.Min( nearest, flare.WorldPosition.Distance( sender.WorldPosition ) );
		}
		if ( count == 0 )
		{
			SWRP.ChatCommands.NotifyInfo( sender, "No flares are burning." );
			return;
		}
		SWRP.ChatCommands.NotifyInfo( sender, $"{count} flare{(count == 1 ? "" : "s")} burning; the nearest is {nearest:0} units away." );
	}
}
