using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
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
using Terraria.ModLoader.UI;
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
		Rectangle rect = default;
		if (shouldHideMap) {
			rect.X = (int)((0 - offscreenXMin) * Main.mapFullscreenScale + panX);
			rect.Y = (int)((0 - offscreenYMin) * Main.mapFullscreenScale + panY);
			rect.Width = (int)(Main.maxTilesX * Main.mapFullscreenScale);
			rect.Height = (int)(Main.maxTilesY * Main.mapFullscreenScale);
			Main.spriteBatch.Draw(
				TextureAssets.MagicPixel.Value,
				rect,
				Color.Black
			);
		}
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
		bool hoveringAny = false;
		KeyboardState keyboardState = Keyboard.GetState();
		bool backspace = keyboardState.IsKeyDown(Keys.Back);
		bool random = keyboardState.IsKeyDown(Keys.R);
		bool up = keyboardState.IsKeyDown(Keys.PageUp);
		bool down = keyboardState.IsKeyDown(Keys.PageDown);
		bool hideMap = keyboardState.IsKeyDown(Keys.H);
		bool logOptions = keyboardState.IsKeyDown(Keys.O);
		for (int i = 0; i < socketTracker.sockets.Count; i++) {
			SocketTracker.TrackedSocket item = socketTracker.sockets[i];
			float colorMult = i == selectedSocket ? 1 : 0.6f;

			rect.X = (int)((item.I - offscreenXMin) * Main.mapFullscreenScale + panX);
			rect.Y = (int)((item.J - offscreenYMin) * Main.mapFullscreenScale + panY);
			rect.Width = (int)Main.mapFullscreenScale;
			rect.Height = (int)Main.mapFullscreenScale;

			// offscreenMin offsets the draw by 10 pixels
			Color thisSocketColor = (item.Socket.Optional ? Color.White : Color.Blue);
			bool fail = failed.TryGetValue(new(item.I, item.J), out (Rectangle rect, Color color)[] rects);
			Main.spriteBatch.Draw(
				TextureAssets.MagicPixel.Value,
				rect,
				fail ? Color.Red : (thisSocketColor * colorMult)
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
					thisSocketColor,
					0,
					default,
					Vector2.One
				);
				hoveringAny = true;
				if (Main.mouseLeft && !oldMouseLeft) {
					selectedSocket = selectedSocket == i ? -1 : i; 
				}
			}
		}
		if (selectedSocket != -1 && (fakeSelectionOptions?.TryGetValue(selectedSocket, out RoomInstance[] options) ?? false)) {
			Vector2 pos = new(16, 16);
			for (int i = 0; i < options.Length; i++) {
				if (i < scroll) continue;
				snippet[0].Text = options[i].Room.Identifier;
				if (options[i].Repetitions.Count != 0) snippet[0].Text += $" x{options[i].Repetitions.Count} ({options[i].Repetitions.Direction})";
				ChatManager.DrawColorCodedStringWithShadow(
					spriteBatch,
					FontAssets.ItemStack.Value,
					snippet,
					pos,
					0,
					Vector2.Zero,
					Vector2.One,
					out int hoveredSnippet
				);
				if (hoveredSnippet != -1) {
					UICommon.TooltipMouseText(snippet[0].Text);
					if (Main.mouseLeft && !oldMouseLeft) {
						fakeSelection = new(options[i], selectedSocket);
						selectedSocket = -1;
						break;
					}
					Rectangle item = options[i].GetBoundingBox();

					rect.X = (int)((item.X - offscreenXMin) * Main.mapFullscreenScale + panX);
					rect.Y = (int)((item.Y - offscreenYMin) * Main.mapFullscreenScale + panY);
					rect.Width = (int)((item.Width + 1) * Main.mapFullscreenScale);
					rect.Height = (int)((item.Height + 1) * Main.mapFullscreenScale);

					// offscreenMin offsets the draw by 10 pixels

					Main.spriteBatch.Draw(
						TextureAssets.MagicPixel.Value,
						rect,
						Color.Lime
					);
					for (int x = 0; x < item.Width; x++) {
						for (int y = 0; y < item.Height; y++) {
							if (options[i].Room.SocketKey.TryGetValue(options[i].Room.SplitMap[y][x], out RoomSocket socket)) {

								rect.X = (int)((item.X + x - offscreenXMin) * Main.mapFullscreenScale + panX);
								rect.Y = (int)((item.Y + y - offscreenYMin) * Main.mapFullscreenScale + panY);
								rect.Width = (int)Main.mapFullscreenScale;
								rect.Height = (int)Main.mapFullscreenScale;

								// offscreenMin offsets the draw by 10 pixels
								Color thisSocketColor = (socket.Optional ? Color.White : Color.Blue);
								Main.spriteBatch.Draw(
									TextureAssets.MagicPixel.Value,
									rect,
									thisSocketColor * 0.6f
								);
							}
						}
					}
					hoveringAny = true;
				}
				pos.Y += 32;
				if (pos.Y > Main.screenHeight) {
					if (down && !oldDown) {
						scroll += Main.screenHeight / 32;
					}
					break;
				}
			}
			if (options.Length == 0) {
				snippet[0].Text = "No options";
				if (!socketTracker.sockets[selectedSocket].Socket.Optional) snippet[0].Text += ", picking this room should have immediately failed";
				ChatManager.DrawColorCodedStringWithShadow(
					spriteBatch,
					FontAssets.ItemStack.Value,
					snippet,
					pos,
					0,
					Vector2.Zero,
					Vector2.One,
					out _
				);
			}
			if (up && !oldUp) {
				scroll -= Main.screenHeight / 32;
			}
			Max(ref scroll, 0);
		} else scroll = 0;
		if (backspace && !oldBackspace) {
			fakeSelectionCanceled = true;
		}
		if (random && (!oldRandom || keyboardState.PressingShift())) {
			fakeSelectionDoRandom = true;
		}
		if (logOptions && !oldLogOptions) {
			string[] lines = string.Join('\n', fakeSelectionOptions.Select(o => $"{socketTracker.sockets[o.Key].Socket.Key}_{socketTracker.sockets[o.Key].Socket.Direction}:[\n{
				string.Join(",\n", o.Value.Select(r => $"\t{r.Room.Identifier} ({r.Room.SocketKey.Count})"))}\n]")).Split('\n');
			foreach (string line in lines) Origins.instance.Logger.Info(line);
		}
		if (hideMap && !oldHideMap) shouldHideMap = !shouldHideMap;
		if (!hoveringAny && Main.mouseLeft && !oldMouseLeft) {
			selectedSocket = -1;
		}
		oldMouseLeft = Main.mouseLeft;
		oldBackspace = backspace;
		oldRandom = random;
		oldUp = up;
		oldDown = down;
		oldHideMap = hideMap;
		oldLogOptions = logOptions;
	}
	static readonly TextSnippet[] snippet = [new()];
	static bool oldMouseLeft;
	static bool oldBackspace;
	static bool oldRandom;
	static bool oldUp;
	static bool oldDown;
	static bool oldHideMap;
	static bool shouldHideMap;
	static bool oldLogOptions;
	static int selectedSocket = -1;
	static int scroll = 0;
	static Emissary<T> Const<T>(T value) => Emissary<T>.Const(value);
	internal static Dictionary<Point, (Rectangle rect, Color color)[]> failed = [];
	internal static volatile Dictionary<int, RoomInstance[]> fakeSelectionOptions;
	internal static volatile FakeSelection fakeSelection;
	internal static volatile bool fakeSelectionCanceled;
	internal static volatile bool fakeSelectionDoRandom;
	internal record class FakeSelection(RoomInstance Room, int Socket);
}
