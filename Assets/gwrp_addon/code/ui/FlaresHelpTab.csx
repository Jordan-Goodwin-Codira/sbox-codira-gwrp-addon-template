using Sandbox.UI;

/// <summary>
/// A tab on the help screen (H), after the gamemode's own. Create makes a
/// fresh panel each time the tab opens; section-title and hint are the help
/// screen's own text styles. With <c>Host =&gt; SWRP.UI.AddonMenuHost.Player</c>
/// the tab would go in the player menu's sidebar instead (with an Icon), and
/// with <c>AddonMenuHost.Admin</c> in the admin panel.
/// </summary>
public sealed class FlaresHelpTab : SWRP.UI.AddonMenuTab
{
	public override string Id => "flares.help";
	public override string Title => "Flares";

	public override Panel Create()
	{
		var panel = new Panel();
		panel.Style.FlexDirection = FlexDirection.Column;
		panel.AddChild( Line( "Flares", "section-title" ) );
		panel.AddChild( Line( "Use a flare from your hotbar to light one where you aim. Press Use on a burning flare to stamp it out.", "hint" ) );
		panel.AddChild( Line( "Hold Jump while falling to glide down on your pack.", "hint" ) );
		panel.AddChild( Line( "Type /flares in chat to hear how many are burning.", "hint" ) );
		return panel;
	}

	/// <summary>A line of text in one of the help screen's styles.</summary>
	static Label Line( string text, string style )
	{
		var label = new Label();
		label.Text = text;
		label.AddClass( style );
		return label;
	}
}
