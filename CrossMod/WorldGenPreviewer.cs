using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil;
using MonoMod.Cil;
using Origins.Core.Structures;
using ReLogic.Graphics;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI.Chat;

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
		Rectangle rect = default;
		for (int i = 0; i < rooms.Length; i++) {
			Rectangle item = rooms[i].GetBoundingBox();

			rect.X = (int)((item.X - offscreenXMin) * Main.mapFullscreenScale + panX);
			rect.Y = (int)((item.Y - offscreenYMin) * Main.mapFullscreenScale + panY);
			rect.Width = (int)(item.Width * Main.mapFullscreenScale);
			rect.Height = (int)(item.Height * Main.mapFullscreenScale);

			// offscreenMin offsets the draw by 10 pixels

			Main.spriteBatch.Draw(
				TextureAssets.MagicPixel.Value,
				rect,
				i == rooms.Length - 1 ? new(153, 69, 0, 153) : orange
			);
		}
		for (int i = 0; i < socketTracker.sockets.Count; i++) {
			SocketTracker.TrackedSocket item = socketTracker.sockets[i];


			rect.X = (int)((item.I - offscreenXMin) * Main.mapFullscreenScale + panX);
			rect.Y = (int)((item.J - offscreenYMin) * Main.mapFullscreenScale + panY);
			rect.Width = (int)Main.mapFullscreenScale;
			rect.Height = (int)Main.mapFullscreenScale;

			// offscreenMin offsets the draw by 10 pixels
			bool fail = failed.TryGetValue(new(item.I, item.J), out (Rectangle rect, Color color)[] rects);
			Main.spriteBatch.Draw(
				TextureAssets.MagicPixel.Value,
				rect,
				fail ? Color.Red : item.Socket.Optional ? gold : blue
			);
			if (fail) {
				Vector2 socketPos = rect.TopRight();
				(rect, Color color) = rects[rects.Modulo((int)(Origins.gameFrameCount / 30))];
				rect.X = (int)((rect.X - offscreenXMin) * Main.mapFullscreenScale + panX);
				rect.Y = (int)((rect.Y - offscreenYMin) * Main.mapFullscreenScale + panY);
				rect.Width = (int)(rect.Width * Main.mapFullscreenScale);
				rect.Height = (int)(rect.Height * Main.mapFullscreenScale);
				Main.spriteBatch.Draw(
					TextureAssets.MagicPixel.Value,
					rect,
					color
				);
				ChatManager.DrawColorCodedStringWithShadow(
					Main.spriteBatch,
					FontAssets.ItemStack.Value,
					$"{item.I}, {item.J}\n{item.Socket.Key}",
					socketPos - new Vector2(0, 29 * 2),
					Color.Red,
					0,
					default,
					Vector2.One
				);
			} else if (rect.Contains(Main.MouseScreen)) {
				ChatManager.DrawColorCodedStringWithShadow(
					Main.spriteBatch,
					FontAssets.ItemStack.Value, $"{item.I}, {item.J}\n{item.Socket.Key}",
					rect.TopRight() - new Vector2(0, 29 * 2),
					item.Socket.Optional ? Color.Goldenrod : Color.Blue,
					0,
					default,
					Vector2.One
				);
			}
		}
	}
	static Emissary<T> Const<T>(T value) => Emissary<T>.Const(value);
	internal static Dictionary<Point, (Rectangle rect, Color color)[]> failed = [];
}
