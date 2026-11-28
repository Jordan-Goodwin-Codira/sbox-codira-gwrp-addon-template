/// <summary>
/// A kind of thing admins place: a flare beacon, a post with a flare burning
/// on top until it's removed. It's listed in the spawn menu's Entities list
/// and the toolgun's Entities mode for admins with the admin.entity
/// permission (a kind can name its own in Permission). The gamemode spawns it
/// over the network, puts it on the admin's undo, lets the physgun move it
/// and keeps it in the map's save (/savemap), so it comes back when the map
/// loads.
/// </summary>
public sealed class FlaresBeaconKind : SWRP.EntityKind
{
	public override string Id => "flares.beacon";
	public override string Label => "Flare beacon";
	public override string Description => "A post that keeps a flare burning until it's removed.";

	/// <summary>The spawn menu's thumbnail and the toolgun's ghost.</summary>
	public override string PreviewModel => "models/dev/box.vmdl";

	/// <summary>Host: build the object where the admin placed it, without
	/// spawning it over the network (the gamemode does that). Return null to
	/// refuse, with spawn.Error set to what the admin is told. spawn.User is
	/// null when the map's save lays one back in.</summary>
	public override GameObject Create( SWRP.EntitySpawn spawn )
	{
		if ( spawn.User.IsValid() && spawn.User.IsDead )
		{
			spawn.Error = "Not while you're down.";
			return null;
		}

		var go = new GameObject( true, "Flare beacon" );
		go.WorldPosition = spawn.Position;
		go.WorldRotation = spawn.Rotation;

		// What the toolgun, the physgun and players bump into: the post and its flare.
		var collider = go.Components.Create<BoxCollider>();
		collider.Scale = new Vector3( 12f, 12f, 64f );
		collider.Center = new Vector3( 0f, 0f, 32f );

		// The post: the engine's 50-unit box, thinned and stretched.
		var post = new GameObject( go, true, "Post" );
		post.LocalPosition = new Vector3( 0f, 0f, 30f );
		post.LocalScale = new Vector3( 0.24f, 0.24f, 1.2f );
		var postRenderer = post.Components.Create<ModelRenderer>();
		postRenderer.Model = Model.Load( "models/dev/box.vmdl" );
		postRenderer.Tint = new Color( 0.2f, 0.22f, 0.25f );

		// The flare on top, and its light (kept unscaled).
		var flame = new GameObject( go, true, "Flame" );
		flame.LocalPosition = new Vector3( 0f, 0f, 64f );
		flame.LocalScale = 0.2f;
		var flameRenderer = flame.Components.Create<ModelRenderer>();
		flameRenderer.Model = Model.Load( "models/dev/sphere.vmdl" );
		flameRenderer.Tint = new Color( 1f, 0.35f, 0.1f );

		var glow = new GameObject( go, true, "Light" );
		glow.LocalPosition = new Vector3( 0f, 0f, 66f );
		var light = glow.Components.Create<PointLight>();
		light.LightColor = new Color( 1f, 0.45f, 0.15f ) * 4f;
		light.Radius = 500f;

		return go;
	}

	/// <summary>The physgun's label and the toolgun's remove prompt.</summary>
	public override string Describe( GameObject entity ) => "Flare beacon";
}
