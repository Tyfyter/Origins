using Microsoft.Xna.Framework.Graphics;
using MonoMod.Cil;
using Origins.Reflection;
using Origins.Tiles.Ashen;
using Origins.World;
using PegasusLib.Content;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;

namespace Origins.Items.Tools.Wiring {
	public class Brown_Wire_Mode : WireMode {
		AutoLoadingAsset<Texture2D> back = "Origins/Items/Tools/Wiring/Ashen_Wires_BG";
		public override Color? WireKiteColor => Color.Chocolate;
		public override void SetupSets() {
			OriginsSets.WireModes.AshenWires[Type] = true;
		}
		public override bool GetWire(int x, int y) => Main.tile[x, y].Get<Ashen_Wire_Data>().HasBrownWire;
		public override bool SetWire(int x, int y, bool value) {
			if (Main.tile[x, y].Get<Ashen_Wire_Data>().HasBrownWire != value) {
				Ashen_Wire_Data.SetWire(x, y, 0, value);
				return true;
			}
			return false;
		}
		public override void Draw(Vector2 position, bool hovered, WirePetalData data) {
			GetTints(hovered, data.HasFlag(WirePetalData.Enabled), out Color backTint, out Color iconTint);
			DrawIcon(TextureAssets.WireUi[hovered.ToInt() + data.HasFlag(WirePetalData.Cutter).ToInt() * 8].Value, position, backTint);
			if (!data.HasFlag(WirePetalData.Cutter)) DrawIcon(back, position, backTint);
			DrawIcon(Texture2D.Value, position, iconTint);
		}
	}
	public class Black_Wire_Mode : WireMode {
		AutoLoadingAsset<Texture2D> back = "Origins/Items/Tools/Wiring/Ashen_Wires_BG";
		public override Color? WireKiteColor => Color.Black;
		public override void SetupSets() {
			OriginsSets.WireModes.AshenWires[Type] = true;
		}
		public override bool GetWire(int x, int y) => Main.tile[x, y].Get<Ashen_Wire_Data>().HasBlackWire;
		public override bool SetWire(int x, int y, bool value) {
			if (Main.tile[x, y].Get<Ashen_Wire_Data>().HasBlackWire != value) {
				Ashen_Wire_Data.SetWire(x, y, 1, value);
				return true;
			}
			return false;
		}
		public override void Draw(Vector2 position, bool hovered, WirePetalData data) {
			GetTints(hovered, data.HasFlag(WirePetalData.Enabled), out Color backTint, out Color iconTint);
			DrawIcon(TextureAssets.WireUi[hovered.ToInt() + data.HasFlag(WirePetalData.Cutter).ToInt() * 8].Value, position, backTint);
			if (!data.HasFlag(WirePetalData.Cutter)) DrawIcon(back, position, backTint);
			DrawIcon(Texture2D.Value, position, iconTint);
		}
		public override IEnumerable<WireMode> SortAfter() => [ModContent.GetInstance<Brown_Wire_Mode>()];
	}
	public class White_Wire_Mode : WireMode {
		AutoLoadingAsset<Texture2D> back = "Origins/Items/Tools/Wiring/Ashen_Wires_BG";
		public override Color? WireKiteColor => Color.White;
		public override void SetupSets() {
			OriginsSets.WireModes.GreaterAshenWires[Type] = true;
		}
		public override bool GetWire(int x, int y) => Main.tile[x, y].Get<Ashen_Wire_Data>().HasWhiteWire;
		public override bool SetWire(int x, int y, bool value) {
			if (Main.tile[x, y].Get<Ashen_Wire_Data>().HasWhiteWire != value) {
				Ashen_Wire_Data.SetWire(x, y, 2, value);
				return true;
			}
			return false;
		}
		public override void Draw(Vector2 position, bool hovered, WirePetalData data) {
			GetTints(hovered, data.HasFlag(WirePetalData.Enabled), out Color backTint, out Color iconTint);
			DrawIcon(TextureAssets.WireUi[hovered.ToInt() + data.HasFlag(WirePetalData.Cutter).ToInt() * 8].Value, position, backTint);
			if (!data.HasFlag(WirePetalData.Cutter)) DrawIcon(back, position, backTint);
			DrawIcon(Texture2D.Value, position, iconTint);
		}
		public override IEnumerable<WireMode> SortAfter() => [ModContent.GetInstance<Black_Wire_Mode>()];
	}
	public class Brown_Wire_Toggle : WireBuilderToggle {
		public override string Texture => $"{GetType().Namespace.Replace('.','/')}/Ashen_Wire_Builder_Icons";
		public override Position OrderPosition => new After(ModContent.GetInstance<YellowWireVisibilityBuilderToggle>());
		public override bool Draw(SpriteBatch spriteBatch, ref BuilderToggleDrawParams drawParams) {
			drawParams.Frame.X = 0;
			drawParams.Frame.Width = 14;
			return base.Draw(spriteBatch, ref drawParams);
		}
	}
	public class Black_Wire_Toggle : WireBuilderToggle {
		public override string Texture => $"{GetType().Namespace.Replace('.','/')}/Ashen_Wire_Builder_Icons";
		public override Position OrderPosition => new After(ModContent.GetInstance<Brown_Wire_Toggle>());
		public override bool Draw(SpriteBatch spriteBatch, ref BuilderToggleDrawParams drawParams) {
			drawParams.Frame.X = 16;
			drawParams.Frame.Width = 14;
			return base.Draw(spriteBatch, ref drawParams);
		}
	}
	public class White_Wire_Toggle : WireBuilderToggle {
		public override string Texture => $"{GetType().Namespace.Replace('.','/')}/Ashen_Wire_Builder_Icons";
		public override Position OrderPosition => new After(ModContent.GetInstance<Black_Wire_Toggle>());
		public override bool Draw(SpriteBatch spriteBatch, ref BuilderToggleDrawParams drawParams) {
			drawParams.Frame.X = 32;
			drawParams.Frame.Width = 14;
			return base.Draw(spriteBatch, ref drawParams);
		}
	}
	public abstract class WireBuilderToggle : BuilderToggle {
		public override int NumberOfStates => 3;
		public override bool Active() => Main.LocalPlayer.OriginPlayer().InfoAccMechShowAshenWires;
		LocalizedText name;
		public override void SetStaticDefaults() {
			name = Language.GetOrRegister($"Mods.{Mod.Name}.BuilderToggle.{Name}");
		}
		public override string DisplayValue() {
			string modeText = "";
			switch (CurrentState) {
				case 0:
				modeText = Language.GetTextValue("GameUI.Bright");
				break;
				case 1:
				modeText = Language.GetTextValue("GameUI.Normal");
				break;
				case 2:
				modeText = Language.GetTextValue("GameUI.Faded");
				break;
				case 3: //Should never reach here but vanilla has it
				Language.GetTextValue("GameUI.Hidden");
				break;
			}

			return $"{name.Value}: {modeText}";
		}

		public override bool Draw(SpriteBatch spriteBatch, ref BuilderToggleDrawParams drawParams) {
			base.Draw(spriteBatch, ref drawParams);
			drawParams.Color = default;
			switch (CurrentState) {
				case 0:
				drawParams.Color = Color.White;
				break;
				case 1:
				drawParams.Color = new Color(127, 127, 127);
				break;
				case 2:
				drawParams.Color = new Color(127, 127, 127).MultiplyRGBA(new Color(0.66f, 0.66f, 0.66f, 0.66f));
				break;
				case 3: //Should never reach here but vanilla has it
				drawParams.Color = new Color(127, 127, 127).MultiplyRGBA(new Color(0.33f, 0.33f, 0.33f, 0.33f));
				break;
			}
			return true;
		}
	}
	public struct Ashen_Wire_Data : ITileData {
		public readonly struct HittingWiresOverride : IDisposable {
			readonly bool wasHittingWires = HittingAshenWires;
			public HittingWiresOverride(bool hittingWires) => HittingAshenWires = hittingWires;
			void IDisposable.Dispose() => HittingAshenWires = wasHittingWires;
		}
		public static bool HittingAshenWires { get; private set; }
		public static readonly FrameCachedValue<float> pulse = new(() => MathF.Sin((float)Main.timeForVisualEffects / 20) * 0.5f + 0.5f);
		internal byte data;
		public bool HasBrownWire {
			readonly get => GetBit(data, 0);
			private set => SetBit(value, ref data, 0);
		}
		public bool BrownWirePowered {
			readonly get => GetBit(data, 1);
			private set => SetBit(value, ref data, 1);
		}
		public bool HasBlackWire {
			readonly get => GetBit(data, 2);
			private set => SetBit(value, ref data, 2);
		}
		public bool BlackWirePowered {
			readonly get => GetBit(data, 3);
			private set => SetBit(value, ref data, 3);
		}
		public bool HasWhiteWire {
			readonly get => GetBit(data, 4);
			private set => SetBit(value, ref data, 4);
		}
		public bool WhiteWirePowered {
			readonly get => GetBit(data, 5);
			private set => SetBit(value, ref data, 5);
		}
		public readonly bool AnyWire => HasBrownWire || HasBlackWire || HasWhiteWire;
		public readonly bool AnyPower => BrownWirePowered || BlackWirePowered || WhiteWirePowered;
		public readonly bool WirePowered(int kind) => GetBit(data, 1 + kind * 2);
		public bool IsTilePowered {
			readonly get => GetBit(data, 7);
			private set => SetBit(value, ref data, 7);
		}
		public void ValidatePowerStates() {
			BrownWirePowered &= HasBrownWire;
			BlackWirePowered &= HasBlackWire;
			WhiteWirePowered &= HasWhiteWire;
		}
		public readonly bool GetWire(int wireType) => GetBit(data, wireType << 1);
		public readonly bool GetPower(int wireType) => GetBit(data, (wireType << 1) + 1);
		public static bool GetPower(int i, int j, int wireType) => Main.tile[i, j].Get<Ashen_Wire_Data>().GetPower(wireType);
		static bool GetBit(int bits, int offset)
			=> (bits & 1 << offset) != 0;
		static void SetBit(bool value, ref byte bits, int offset) {
			byte didDone = (byte)(1 << offset);
			if (value) bits |= didDone;
			else bits &= (byte)~didDone;
		}
		public static void SetWire(int i, int j, int wireType, bool value) {
			ref Ashen_Wire_Data data = ref Main.tile[i, j].Get<Ashen_Wire_Data>();
			if (value != data.GetWire(wireType)) {
				SetBit(value, ref data.data, wireType << 1);
				if (value) {
					if (GetPower(i + 1, j, wireType) || GetPower(i - 1, j, wireType) || GetPower(i, j + 1, wireType) || GetPower(i, j - 1, wireType)) {
						SetPowered(i, j, wireType, true);
						if (!GetPower(i + 1, j, wireType) || !GetPower(i - 1, j, wireType) || !GetPower(i, j + 1, wireType) || !GetPower(i, j - 1, wireType)) PropegatePowerState(i, j, wireType, true);
					} else if (data.IsTilePowered) PropegatePowerState(i, j, wireType, true);
				} else {
					SetPowered(i, j, wireType, false);
					TryPropegateDepowered(i + 1, j, wireType);
					TryPropegateDepowered(i - 1, j, wireType);
					TryPropegateDepowered(i, j + 1, wireType);
					TryPropegateDepowered(i, j - 1, wireType);
					if (TileLoader.GetTile(Main.tile[i, j].TileType) is IAshenPowerConduitTile conduitTile) conduitTile.Poke(new(i, j), wireType);
				}
				Ashen_Wire_System.SendWireData(i, j, Main.myPlayer);
			}
		}
		static void SetPowered(int i, int j, int wireType, bool value) {
			Tile tile = Main.tile[i, j];
			ref Ashen_Wire_Data data = ref tile.Get<Ashen_Wire_Data>();
			bool wasPowered = data.AnyPower;
			if (value != data.GetPower(wireType)) {
				Logic_Gate_Data.Update(new(i, j), tile => {
					SetBit(value, ref tile.Get<Ashen_Wire_Data>().data, (wireType << 1) + 1);
				});
			}
			bool isConduit = TileLoader.GetTile(Main.tile[i, j].TileType) is IAshenPowerConduitTile;
			if (!WiringMethods._wireSkip.Value.ContainsKey(new(i, j))) {
				if (data.AnyPower != wasPowered || isConduit) {
					bool powerMultiTile = true;
					if (wasPowered && !isConduit && TileObjectData.GetTileData(Main.tile[i, j]) is TileObjectData tileData) {
						TileUtils.GetMultiTileTopLeft(i, j, tileData, out int left, out int top);
						for (int x = 0; x < tileData.Width && powerMultiTile; x++) {
							for (int y = 0; y < tileData.Height && powerMultiTile; y++) {
								if (Main.tile[left + x, top + y].Get<Ashen_Wire_Data>().AnyPower) powerMultiTile = false;
							}
						}
					}
					if (powerMultiTile) {
						using HittingWiresOverride _ = new(true);
						WiringMethods.HitWireSingle(i, j);
					}
				}
			}
			Ashen_Wire_System.SendWireData(i, j, Main.myPlayer);
		}
		public static void SetMultiTilePowered(int i, int j, bool value) {
			TileObjectData data = TileObjectData.GetTileData(Main.tile[i, j]);
			TileUtils.GetMultiTileTopLeft(i, j, data, out int left, out int top);
			for (int x = 0; x < data.Width; x++) {
				for (int y = 0; y < data.Height; y++) {
					SetTilePowered(left + x, top + y, value, false);
				}
			}
			WiringMethods._wireSkip.Value.Clear();
		}
		public static void SetTilePowered(int i, int j, bool value, bool clearWireSkip = true) {
			Tile tile = Main.tile[i, j];
			ref Ashen_Wire_Data data = ref tile.Get<Ashen_Wire_Data>();
			if (value == data.IsTilePowered) return;
			data.IsTilePowered = value;
			if (value) {
				if (TileLoader.GetTile(tile.TileType) is IAshenPowerConduitTile conduitTile) {
					Point16 position = new(i, j);
					if (conduitTile.ShouldCountAsPowerSource(position, 0)) PropegatePowerState(i, j, 0, value);
					if (conduitTile.ShouldCountAsPowerSource(position, 1)) PropegatePowerState(i, j, 1, value);
					if (conduitTile.ShouldCountAsPowerSource(position, 2)) PropegatePowerState(i, j, 2, value);
				} else {
					PropegatePowerState(i, j, 0, value);
					PropegatePowerState(i, j, 1, value);
					PropegatePowerState(i, j, 2, value);
				}
			} else {
				TryPropegateDepowered(i, j, 0);
				TryPropegateDepowered(i, j, 1);
				TryPropegateDepowered(i, j, 2);
			}
			if (clearWireSkip) WiringMethods._wireSkip.Value.Clear();
		}
		public static void TryPropegateDepowered(int i, int j, int wireType) {
			bool Counter(Point16 position) {
				return Framing.GetTileSafely(position).Get<Ashen_Wire_Data>().GetWire(wireType);
			}
			bool powered = false;
			bool Breaker(AreaAnalysis16 analysis) {
				Point16 position = analysis.Counted[^1];
				Tile tile = Framing.GetTileSafely(position);
				if (tile.Get<Logic_Gate_Data>().ShouldCountAsPowerSource(position, wireType)) powered = true;
				ref Ashen_Wire_Data data = ref tile.Get<Ashen_Wire_Data>();
				if (!data.IsTilePowered || (TileLoader.GetTile(tile.TileType) is IAshenPowerConduitTile conduitTile && !conduitTile.ShouldCountAsPowerSource(analysis.Counted[^1], wireType))) return false;
				powered = data.IsTilePowered;
				return false;
			}
			AreaAnalysis16 analysis = AreaAnalysis16.March(i, j, AreaAnalysis16.Orthogonals, Counter, Breaker);
			IReadOnlyList<Point16> tiles = analysis.Counted;
			for (int k = 0; k < tiles.Count; k++) {
				if (!powered) SetPowered(tiles[k].X, tiles[k].Y, wireType, false);
				if (TileLoader.GetTile(Framing.GetTileSafely(tiles[k]).TileType) is IAshenPowerConduitTile conduitTile) conduitTile.Poke(tiles[k], wireType);
			}
		}
		public static void PropegatePowerState(int i, int j, int wireType, bool value) {
			bool Counter(Point16 position) {
				return Framing.GetTileSafely(position).Get<Ashen_Wire_Data>().GetWire(wireType);
			}
			bool Breaker(AreaAnalysis16 analysis) => false;
			IReadOnlyList<Point16> tiles = AreaAnalysis16.March(i, j, AreaAnalysis16.Orthogonals, Counter, Breaker).Counted;
			for (int k = 0; k < tiles.Count; k++) {
				SetPowered(tiles[k].X, tiles[k].Y, wireType, value);
				if (TileLoader.GetTile(Framing.GetTileSafely(tiles[k]).TileType) is IAshenPowerConduitTile conduitTile) conduitTile.Poke(tiles[k], wireType);
			}
		}
		static readonly HashSet<Point16> poked = [];
		public static void PokeConnected(Point16 position, int exceptWire) {
			if (!poked.Add(position)) return;
			try {
				for (int i = 0; i < 3; i++) {
					if (i != exceptWire) PokeKind(position.X, position.Y, i);
				}
			} finally {
				poked.Remove(position);
			}
			static void PokeKind(int i, int j, int wireType) {
				bool Counter(Point16 position) {
					return Framing.GetTileSafely(position).Get<Ashen_Wire_Data>().GetWire(wireType);
				}
				static bool Breaker(AreaAnalysis16 analysis) => false;
				IReadOnlyList<Point16> tiles = AreaAnalysis16.March(i, j, AreaAnalysis16.Orthogonals, Counter, Breaker).Counted;
				for (int k = 0; k < tiles.Count; k++) {
					if (TileLoader.GetTile(Framing.GetTileSafely(tiles[k]).TileType) is IAshenPowerConduitTile conduitTile) conduitTile.Poke(tiles[k], wireType);
				}
			}
		}
		public readonly void DrawWires(int i, int j) {
			DrawWire<Brown_Wire_Toggle>(i, j, 0);
			DrawWire<Black_Wire_Toggle>(i, j, 1);
			DrawWire<White_Wire_Toggle>(i, j, 2);
		}
		readonly void DrawWire<TBuilderToggle>(int i, int j, int wireType) where TBuilderToggle : WireBuilderToggle {
			if (GetWire(wireType)) {
				Color color = Lighting.GetColor(i, j);
				int num15 = 0;
				if (Main.tile[i, j - 1].Get<Ashen_Wire_Data>().GetWire(wireType)) num15 += 18;
				if (Main.tile[i + 1, j].Get<Ashen_Wire_Data>().GetWire(wireType)) num15 += 36;
				if (Main.tile[i, j + 1].Get<Ashen_Wire_Data>().GetWire(wireType)) num15 += 72;
				if (Main.tile[i - 1, j].Get<Ashen_Wire_Data>().GetWire(wireType)) num15 += 144;
				float colorMult = 1;
				switch (Main.LocalPlayer.OriginPlayer().InfoAccMechShowAshenWires ? Main.LocalPlayer.BuilderToggleState<TBuilderToggle>() : 1) {
					case 0:
					color = Color.White;
					break;
					case 2:
					color *= 0.5f;
					colorMult = 0.5f;
					break;
					case 3:
					color = Color.Transparent;
					colorMult = 0;
					break;
				}
				Tile thisTile = Main.tile[i, j];
				float opacityReduction = 1 + thisTile.RedWire.ToInt() + thisTile.GreenWire.ToInt() + thisTile.BlueWire.ToInt() + thisTile.YellowWire.ToInt();
				for (int k = wireType - 1; k >= 0; k--) {
					if (GetWire(k)) opacityReduction++;
				}
				color *= 1 / opacityReduction;
				Main.spriteBatch.Draw(
					underlayTexture.Value,
					new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y),
					new Rectangle(num15, wireType * 18, 16, 16),
					color * (WiresUI.Settings.HideWires ? 0.5f : 1f),
					0f,
					Vector2.Zero,
					1f,
					SpriteEffects.None,
					0f
				);
				if (GetPower(wireType)) Main.spriteBatch.Draw(
						glowTexture.Value,
						new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y),
						new Rectangle(num15, 0, 16, 16),
						new Color(255, 255, 255, 0) * (colorMult * pulse.Value),
						0f,
						Vector2.Zero,
						1f,
						SpriteEffects.None,
						0f
					);
			}
		}
		internal static Asset<Texture2D> underlayTexture;
		internal static Asset<Texture2D> glowTexture;
		static void IL_Main_DrawWires(ILContext il) {
			ILCursor c = new(il);
			int x = -1;
			int y = -1;
			int _tile = -1;
			c.GotoNext(MoveType.AfterLabel,
				i => i.MatchLdsflda<Main>(nameof(Main.tile)),
				i => i.MatchLdloc(out x),
				i => i.MatchLdloc(out y),
				i => i.MatchCall<Tilemap>("get_Item"),
				i => i.MatchStloc(out _tile),
				i => i.MatchLdloca(_tile),
				i => i.MatchCall<Tile>("actuator"),
				i => i.MatchBrfalse(out _)
			);
			c.EmitLdloc(x);
			c.EmitLdloc(y);
			c.EmitDelegate((int i, int j) => Main.tile[i, j].Get<Ashen_Wire_Data>().DrawWires(i, j));
		}
		public static void Load() {
			IL_Main.DrawWires += IL_Main_DrawWires;
			const string texture = "Origins/Items/Tools/Wiring/Ashen_Wires";
			underlayTexture = ModContent.Request<Texture2D>(texture);
			glowTexture = ModContent.Request<Texture2D>(texture + "_Active");
		}
	}
	public class Ashen_Wire_Global_Tile : GlobalTile {
		public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem) {
			if (!fail) Ashen_Wire_Data.SetTilePowered(i, j, false);
		}
	}
	public class Ashen_Wire_System : ModSystem {
		public override void Load() {
			Ashen_Wire_Data.Load();
		}
		public static void SendWireData(int i, int j, int ignoreClient = -1) {
			if (NetmodeActive.SinglePlayer) return;
			ModPacket packet = Origins.instance.GetPacket();
			packet.Write(Origins.NetMessageType.sync_ashen_wires);
			packet.Write((ushort)i);
			packet.Write((ushort)j);
			packet.Write(Main.tile[i, j].Get<Ashen_Wire_Data>().data);
			packet.Send(ignoreClient: ignoreClient);
		}
		public override void SaveWorldData(TagCompound tag) {
			using MemoryStream data = new(Main.maxTilesX);
			using (BinaryWriter writer = new(data, Encoding.UTF8)) {
				writer.Write((byte)0); // version just in case 
									   // if MyTileData is updated, update this 'version' number 
									   // and add handling logic in LoadWorldData for backwards compat
				writer.Write(checked((ushort)Main.maxTilesX));
				writer.Write(checked((ushort)Main.maxTilesY));
				ReadOnlySpan<byte> worldData = MemoryMarshal.Cast<Ashen_Wire_Data, byte>(Main.tile.GetData<Ashen_Wire_Data>());
				writer.Write(worldData);
				int count = 0;
				for (int i = 0; i < worldData.Length; i++) {
					if (worldData[i] != 0) count++;
				}
			}
			tag["AshenWires"] = data.ToArray();
		}
		public override void LoadWorldData(TagCompound tag) {
			if (tag.TryGet("AshenWires", out byte[] data)) {
				using BinaryReader reader = new(new MemoryStream(data), Encoding.UTF8);
				byte version = reader.ReadByte();
				if (version == 0) {
					int width = reader.ReadUInt16();
					int height = reader.ReadUInt16();
					if (width != Main.maxTilesX || height != Main.maxTilesY) {
						// the world was somehow resized
						// up to you what to do here 
						throw new NotImplementedException("World size was changed");
					} else {
						Span<byte> worldData = MemoryMarshal.Cast<Ashen_Wire_Data, byte>(Main.tile.GetData<Ashen_Wire_Data>().AsSpan());
						int length = reader.Read(worldData);
						int count = 0;
						for (int i = 0; i < worldData.Length; i++) {
							if (worldData[i] != 0) count++;
						}
						for (int i = 0; i < Main.maxTilesX; i++) {
							for (int j = 0; j < Main.maxTilesY; j++) {
								Main.tile[i, j].Get<Ashen_Wire_Data>().ValidatePowerStates();
							}
						}
					}
				}
				// add more else-ifs for newer versions of the data
				else {
					throw new Exception("Unknown world data saved version");
				}
				for (int j = 0; j < Main.maxTilesY; j++) {
					for (int i = 0; i < Main.maxTilesX; i++) {
						Tile tile = Main.tile[i, j];
						if (tile.HasTile && TileLoader.GetTile(tile.TileType) is IAshenWireTile ashenWireTile) {
							ashenWireTile.UpdatePowerState(i, j, ashenWireTile.IsPowered(i, j));
						}
					}
				}
			}
		}
	}
	public interface IAshenPowerConduitTile {
		static readonly FungibleSet<Point16> walkedConduitOutputs = [];
		public bool ShouldCountAsPowerSource(Point16 position, int forWireType);
		public void Poke(Point16 position, int fromWireType) => Ashen_Wire_Data.PokeConnected(position, fromWireType);
		public static bool FindValidPowerSource(Point16 position, int wireType) {
			bool Counter(Point16 position) {
				return Framing.GetTileSafely(position).Get<Ashen_Wire_Data>().GetWire(wireType);
			}
			bool Breaker(AreaAnalysis16 analysis) {
				Point16 position = analysis.Counted[^1];
				Tile tile = Framing.GetTileSafely(position);
				if (tile.Get<Logic_Gate_Data>().ShouldCountAsPowerSource(position, wireType, true)) return true;
				if (walkedConduitOutputs[position] > 0) return false;
				ref Ashen_Wire_Data data = ref tile.Get<Ashen_Wire_Data>();
				if (data.IsTilePowered && TileLoader.GetTile(tile.TileType) is IAshenPowerConduitTile conduitTile && !conduitTile.ShouldCountAsPowerSource(position, wireType)) return false;
				return data.IsTilePowered;
			}
			return AreaAnalysis16.March(position.X, position.Y, AreaAnalysis16.Orthogonals, Counter, Breaker).Broke;
		}
		protected readonly struct WalkedConduitOutput : IDisposable {
			public readonly Point16 position;
			public WalkedConduitOutput(Point16 position) {
				this.position = position;
				walkedConduitOutputs[position]++;
			}
			public void Dispose() => walkedConduitOutputs[position]--;
		}
		protected readonly struct WalkedConduitOutputs : IDisposable {
			public readonly WalkedConduitOutput[] positions;
			public WalkedConduitOutputs(params Point16[] positions) {
				this.positions = new WalkedConduitOutput[positions.Length];
				for (int i = 0; i < positions.Length; i++) this.positions[i] = new(positions[i]);
			}
			public WalkedConduitOutputs(int i, int j, int width, int height) {
				positions = new WalkedConduitOutput[width * height];
				for (int l = 0; l < height; l++) {
					for (int k = 0; k < width; k++) positions[k + l * height] = new(new(i + k, j + l));
				}
			}
			public void Dispose() {
				for (int i = 0; i < positions.Length; i++) positions[i].Dispose();
			}
		}
	}
}
