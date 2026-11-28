// The Flares example's manifest. Every script in this folder, and in the
// folders under it, belongs to the addon this class names: the gamemode tells
// by the folder, so keep this file at the top of the addon's code folder.

/// <summary>
/// The addon's manifest: one per addon. The gamemode finds it when the
/// scripts load, names the addon on the Server Owner panel's Addons tab and
/// in the help screen, and greets it in the server log. Change the id and the
/// name to your own, and keep the id the same between versions: the addon's
/// saved player data is kept under it.
/// </summary>
public sealed class FlaresAddon : SWRP.GwrpAddon
{
	public override string Id => "local.gwrp_addon";
	public override string Name => "Flares";
	public override string Version => "2.0";

	/// <summary>The SDK version these scripts were written for (11: the
	/// beacon's EntityKind.Create, the glide pack's BlockReason and the flare's
	/// per-item settings need Galaxy Wars RP v1.7.35). Write the number:
	/// scripts compile on the server against the gamemode it runs, so
	/// <c>GwrpSdk.Version</c> would always match.</summary>
	public override int SdkVersion => 11;

	/// <summary>The permissions the addon checks, so the role editor can grant them.</summary>
	public override IEnumerable<SWRP.PermissionDef> Permissions => new[]
	{
		new SWRP.PermissionDef { Key = "addon.flares.light", Description = "Light a flare on any player from the admin panel" },
	};

	/// <summary>Every machine, once, when the addon's scripts are in.</summary>
	public override void OnLoaded() => Log.Info( "[flares] loaded" );
}
