using Microsoft.Xna.Framework.Graphics;
using Origins.Core.Structures;
using Origins.Items.Materials;
using Origins.Items.Tools.Wiring;
using Origins.Journal;
using Origins.UI;
using Origins.World.BiomeData;
using PegasusLib.Networking;
using ReLogic.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using Terraria.UI;
using Terraria.UI.Chat;
using static Origins.Items.Tools.Wiring.Logic_Gate_System;

namespace Origins.Tiles.Ashen; 
public class Delay_Component : OriginTile, IComplexMineDamageTile, IAshenWireTile, IAshenPowerConduitTile {
	public static int ID { get; private set; }
	AutoLoadingTexture dotsTexture = typeof(Delay_Component).GetDefaultTMLName("_Dots");
	public override void Load() {
		new TileItem(this, textureOverride: Texture)
		.WithExtraStaticDefaults(this.DropTileItem)
		.WithExtraStaticDefaults(SprockeyEntry.AddEntryOnUse<Delay_Component_Entry>)
		.WithOnAddRecipes(item => {
			Recipe.Create(item.type, 5)
			.AddRecipeGroup(ALRecipeGroups.CopperBars)
			.AddIngredient<Silicon_Bar>()
			.AddTile<Metal_Presser>()
			.Register();
		}).RegisterItem();
	}
	public override void SetStaticDefaults() {
		Main.tileFrameImportant[Type] = true;
		Main.tileCut[Type] = false;
		Main.tileNoFail[Type] = true;
		Main.tileSolid[Type] = false;
		Main.tileSolidTop[Type] = false;
		TileID.Sets.IsATrigger[Type] = true;
		TileID.Sets.IsAMechanism[Type] = true;
		TileID.Sets.HasOutlines[Type] = true;
		TileID.Sets.FramesOnKillWall[Type] = true;
		TileID.Sets.CanBeClearedDuringGeneration[Type] = false;
		PlaceTile.IndividualTileDescriptors[Type] = typeof(PlaceDelayComponent);
		AddMapEntry(new Color(255, 81, 0));

		TileObjectData.newTile.Width = 1;
		TileObjectData.newTile.Height = 1;
		TileObjectData.newTile.Origin = new Point16(0, 0);
		TileObjectData.newTile.UsesCustomCanPlace = true;
		TileObjectData.newTile.CoordinateHeights = [16];

		TileObjectData.newTile.CoordinateWidth = 16;
		TileObjectData.newTile.CoordinatePadding = 2;
		TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<Delay_Component_TE>().Generic_HookPostPlaceMyPlayer;
		TileObjectData.addTile(Type);
		ID = Type;
		DustType = Ashen_Biome.DefaultTileDust;
	}
	public void UpdatePowerState(int i, int j, bool powered) {
		if (TileEntity.TryGet(i, j, out Delay_Component_TE te)) te.TriggerAshen(powered);
	}
	bool isProcessingDelayComponent = false;
	public bool IsPowered(int i, int j) {
		Tile tile = Main.tile[i, j];
		Point16 pos = new(i, j);
		bool inputPower = false;
		if (tile.Get<Ashen_Wire_Data>().AnyPower) {
			using ScopedOverride<bool> process = isProcessingDelayComponent.ScopedOverride(true);
			using IAshenPowerConduitTile.WalkedConduitOutput _ = new(pos);
			inputPower = IAshenPowerConduitTile.FindValidPowerSource(pos, 0)
					|| IAshenPowerConduitTile.FindValidPowerSource(pos, 1)
					|| IAshenPowerConduitTile.FindValidPowerSource(pos, 2);
		}
		return inputPower;
	}
	static readonly HashSet<Point16> steppedForPower = [];
	public bool ShouldCountAsPowerSource(Point16 position, int forWireType) {
		if (!isProcessingDelayComponent) return true;
		if (!steppedForPower.Add(position)) return false;
		try {
			return IsPowered(position.X, position.Y);
		} finally {
			steppedForPower.Remove(position);
		}
	}
	public void Poke(Point16 position, int fromWireType) => UpdatePowerState(position.X, position.Y, IsPowered(position.X, position.Y));
	public override void HitWire(int i, int j) {
		if (!Ashen_Wire_Data.HittingAshenWires && TileEntity.TryGet(i, j, out Delay_Component_TE te)) te.TriggerVanilla();
	}
	public override bool RightClick(int i, int j) {
		SetComponentUI(new UI(i, j));
		return true;
	}
	public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY, ref int height, ref short tileFrameX, ref short tileFrameY) {
		tileFrameX = 0;
		tileFrameY = 0;
	}
	public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData) {
		if (TileEntity.TryGet(i, j, out Delay_Component_TE te)) {
			drawData.glowTexture = dotsTexture;
			drawData.glowColor = Color.White;
			drawData.glowSourceRect = new(0, 18 * te.Frame, 16, 16);
		}
	}
	public record class UI(Point16 Position) : AComponentUI(Position) {
		public UI(int i, int j) : this(new Point16(i, j)) { }
		public override bool ShouldClose => base.ShouldClose || !GetTE(out _);
		bool GetTE(out Delay_Component_TE tileEntity) => TileEntity.TryGet(Position, out tileEntity);
		public override LocalizedText Title => Language.GetOrRegister("Mods.Origins.Items.Delay_Component_Item.DisplayName");
		public override Action Initialize(UIElement root) {
			root.Append(new UIImageFramed(ComponentUI.Textures, new(728, 2, 240, 150)));
			root.Append(new Delay_Element(Position) {
				Left = new(2, 0),
				Top = new(0, 1)
			});
			return () => {};
		}
		public class Delay_Element(Point16 position) : UIImageFramed(ComponentUI.Textures, new(316, 202, 112, 24)) {
			readonly Time_Radix[] timeRadices = Time_Radix.ParseRadices(Language.GetOrRegister($"Mods.Origins.Items.{nameof(Delay_Component)}_Item.Time").Value);
			bool GetTE(out Delay_Component_TE tileEntity) => TileEntity.TryGet(position, out tileEntity);
			public override void OnInitialize() {
				if (!GetTE(out Delay_Component_TE tileEntity)) return;
				Append(ComponentUI.ReframingButton.Disableable(
					() => tileEntity.Delay <= Delay_Component_TE.increment,
					() => {
						new Delay_Component_TE.Set_Delay_Action(position.X, position.Y, tileEntity.Delay - Delay_Component_TE.CurrentIncrement).Perform();
						SoundEngine.PlaySound(SoundID.Item50.WithPitch(1.5f).WithVolume(0.2f));
						SoundEngine.PlaySound(SoundID.Item51.WithPitch(2f).WithVolume(0.2f));
					},
					new(248, 180, 18, 18),
					new(248, 200, 18, 18)
				).MoveTo(new(4, 2)));
				Append(ComponentUI.ReframingButton.Disableable(
					() => tileEntity.Delay >= Delay_Component_TE.max,
					() => {
						new Delay_Component_TE.Set_Delay_Action(position.X, position.Y, tileEntity.Delay + Delay_Component_TE.CurrentIncrement).Perform();
						SoundEngine.PlaySound(SoundID.Item50.WithPitch(1.5f).WithVolume(0.2f));
						SoundEngine.PlaySound(SoundID.Item51.WithPitch(2f).WithVolume(0.2f));
					},
					new(292, 180, 18, 18),
					new(292, 200, 18, 18)
				).MoveTo(new(22, 2)));
			}
			protected override void DrawSelf(SpriteBatch spriteBatch) {
				if (!GetTE(out Delay_Component_TE tileEntity)) return;
				base.DrawSelf(spriteBatch);
				DynamicSpriteFont font = FontAssets.ItemStack.Value;
				string time = timeRadices.FormatTime(tileEntity.Delay);
				Vector2 scale = Vector2.One * 0.75f;
				ChatManager.DrawColorCodedString(
					spriteBatch,
					font,
					time,
					GetDimensions().Position() + new Vector2(98, 12),
					new Color(255, 81, 0),
					0,
					(font.MeasureString(time) - Vector2.UnitY * 6) * scale,
					scale
				);
			}
		}
	}
}
public class Delay_Component_TE : ModTileEntity {
	private readonly int[] timer = new int[2];
	private bool targetPowered;
	public const int increment = 6;
	public const int max = increment * 10 * 10;
	public static int CurrentIncrement => ItemSlot.ShiftInUse ? (increment * 10) : increment;
	public int Delay { get; private set; } = 60;
	public int Frame => (timer[0] * 3) / Delay + (targetPowered ^ (timer[0] != 0)).Mul(3);

	public override void NetSend(BinaryWriter writer) {
		for (int i = 0; i < timer.Length; i++) writer.Write(timer[i]);
		writer.Write(Delay);
		writer.Write(targetPowered);
	}
	public override void NetReceive(BinaryReader reader) {
		for (int i = 0; i < timer.Length; i++) timer[i] = reader.ReadInt32();
		Delay = reader.ReadInt32();
		targetPowered = reader.ReadBoolean();
	}
	public override void Update() {
		if (!IsTileValidForEntity(Position.X, Position.Y)) {
			Kill(Position.X, Position.Y);
			return;
		}
		if (timer[0] > 0 && ++timer[0] > Delay) {
			timer[0] = 0;
			Ashen_Wire_Data.SetTilePowered(Position.X, Position.Y, targetPowered);
		}
		if (timer[1] > 0 && ++timer[1] > Delay) {
			timer[1] = 0;
			Wiring.TripWire(Position.X, Position.Y, 1, 1);
		}
	}
	public void TriggerVanilla() {
		timer[1] = (timer[1] == 0).ToInt();
	}
	public void TriggerAshen(bool powered) {
		if (powered == targetPowered) return;
		timer[0] = (Main.tile[Position].Get<Ashen_Wire_Data>().IsTilePowered != powered).ToInt();
		targetPowered = powered;
	}
	public override bool IsTileValidForEntity(int x, int y) {
		if (x < 0 || y < 0) return false;
		return Main.tile[x, y].TileIsType(ModContent.TileType<Delay_Component>());
	}
	public override void SaveData(TagCompound tag) => tag[nameof(Delay)] = Delay;
	public override void LoadData(TagCompound tag) => Delay = tag.SafeGet(nameof(Delay), Delay);
	public record class Set_Delay_Action(int I, int J, int Delay) : AutoSyncedAction {
		protected override bool ShouldPerform => TryGet<Delay_Component_TE>(I, J, out _);
		protected override void Perform() {
			if (!TryGet(I, J, out Delay_Component_TE te)) return;
			te.Delay = int.Clamp(Delay, increment, max);
		}
	}
}
public class PlaceDelayComponent : PlaceSpecialTile {
	static AutoLoadingTexture texture = typeof(Delay_Component).GetDefaultTMLName();
	static readonly CachedTileType tileType = new($"{nameof(Origins)}/{nameof(Delay_Component)}");
	public override void Load() {
		AddSerializer(tile => {
			if (tile.HasTile && GetDescriptorType(tile) == typeof(PlaceDelayComponent)) {
				(int i, int j) = tile.GetTilePosition();
				TileEntity.TryGet(i, j, out Delay_Component_TE te);
				return $"PlaceDelayComponent({te?.Delay})";
			}
			return null;
		});
	}
	protected override TileDescriptor Create(string[] parameters, string originalText) {
		return new((_, _, i, j) => PlaceTile(i, j, tileType, 0, 0, parameters), Parts: Initial(parameters));
	}
	public override void PlaceTile(int i, int j, CachedTileType type, int style, int dir, string[] parameters) {
		base.PlaceTile(i, j, type, style, dir, parameters);
		new Delay_Component_TE.Set_Delay_Action(i, j, int.Parse(parameters[0])).Perform();
	}
	public override IEnumerable<(string name, Color color)> GetDisplayLayers(string[] parameters) => [
		(parameters[0], Color.White)
	];
	public override void Draw(SpriteBatch spriteBatch, Rectangle destination, Color color, bool[,] map, int x, int y, string name) {
		spriteBatch.Draw(
			texture,
			destination,
			color
		);
	}
}