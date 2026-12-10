using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil;
using MonoMod.Cil;
using Origins.Core.Structures;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace Origins.CrossMod;
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0044:Add readonly modifier", Justification = "<Pending>")]
class WorldGenPreviewer : IModIntegration {
	struct AddWarning : IBroken {
		static string IBroken.BrokenReason => "Add config option with photosensitivity warning";
	}
	public static IEnumerable<string> RequiredMods => ["WorldGenPreviewer"];
	static Mod Instance;
	public static Emissary<bool> CancelRequested { get; private set; } = Const(false);
	static void IModIntegration.LateLoad() {
		System.Type type = Instance.Code.GetType("WorldGenPreviewer.UIWorldLoadSpecial");
		MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		MethodInfo method = type.GetMethod("DrawSelf", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		MonoModHooks.Modify(method, il => {
			ILCursor c = new(il);
			c.GotoNext(MoveType.After,
				i => i.MatchLdsfld(out FieldReference field) && field.Name == "showStructures",
				i => i.MatchBrfalse(out _)
			);
			c.EmitLdarg1();
			c.EmitDelegate(Draw);
		});
		CancelRequested = Emissary<bool>.Static(Instance.Code.GetType("WorldGenPreviewer.WorldGenPreviewerModSystem"), "cancelRequested");
	}
	static void Draw(SpriteBatch spriteBatch) {
		if (StructureInstance.currentlyGenerating is not { rooms: RoomInstance[] rooms, socketTracker: SocketTracker socketTracker }) return;
		float offscreenXMin = 10f;
		float offscreenYMin = 10f;

		float posX = Main.mapFullscreenPos.X;
		float posY = Main.mapFullscreenPos.Y;
		posX *= Main.mapFullscreenScale;
		posY *= Main.mapFullscreenScale;
		float panX = -posX + (Main.screenWidth / 2);
		float panY = -posY + (Main.screenHeight / 2);
		panX += offscreenXMin * Main.mapFullscreenScale;
		panY += offscreenYMin * Main.mapFullscreenScale;
		Color orange = Color.OrangeRed * 0.6f;
		Color gold = Color.Goldenrod * 0.6f;
		Color blue = Color.Blue * 0.6f;
		for (int i = 0; i < rooms.Length; i++) {
			Rectangle item = rooms[i].GetBoundingBox();

			int x = (int)((item.X - offscreenXMin) * Main.mapFullscreenScale + panX);
			int y = (int)((item.Y - offscreenYMin) * Main.mapFullscreenScale + panY);
			int width = (int)(item.Width * Main.mapFullscreenScale);
			int height = (int)(item.Height * Main.mapFullscreenScale);

			// offscreenMin offsets the draw by 10 pixels

			Main.spriteBatch.Draw(
				TextureAssets.MagicPixel.Value,
				new Rectangle(x, y, width, height),
				i == rooms.Length - 1 ? new(153, 69, 0, 153) : orange
			);
		}
		for (int i = 0; i < socketTracker.sockets.Count; i++) {
			SocketTracker.TrackedSocket item = socketTracker.sockets[i];


			int x = (int)((item.I - offscreenXMin) * Main.mapFullscreenScale + panX);
			int y = (int)((item.J - offscreenYMin) * Main.mapFullscreenScale + panY);
			int width = (int)Main.mapFullscreenScale;
			int height = (int)Main.mapFullscreenScale;

			// offscreenMin offsets the draw by 10 pixels

			Main.spriteBatch.Draw(
				TextureAssets.MagicPixel.Value,
				new Rectangle(x, y, width, height),
				item.Socket.Optional ? gold : blue
			);
		}
	}
	static Emissary<T> Const<T>(T value) => Emissary<T>.Const(value);
}
