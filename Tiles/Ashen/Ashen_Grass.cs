using Origins.Core;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Origins.Tiles.Ashen {
	public class Ashen_Grass : OriginTile, IAshenTile {
		public override void SetStaticDefaults() {
			Origins.PotType.Add(Type, ((ushort)ModContent.TileType<Ashen_Pot>(), 0, 0));
			Origins.PileType.Add(Type, ((ushort)ModContent.TileType<Ashen_Foliage>(), 0, 6));
			TileID.Sets.Grass[Type] = true;
			TileID.Sets.NeedsGrassFraming[Type] = true;
			TileID.Sets.NeedsGrassFramingDirt[Type] = TileID.Dirt;
			TileID.Sets.ChecksForMerge[Type] = true;
			TileID.Sets.Conversion.Grass[Type] = true;
			TileID.Sets.Conversion.MergesWithDirtInASpecialWay[Type] = true;
			TileID.Sets.CanBeClearedDuringGeneration[Type] = true;
			TileID.Sets.CanBeDugByShovel[Type] = true;
			Main.tileMerge[Type][ModContent.TileType<Murky_Sludge>()] = true;
			Main.tileMerge[ModContent.TileType<Murky_Sludge>()][Type] = true;
			Origins.TileTransformsOnKill[Type] = true;
			Main.tileBrick[Type] = true;
			Main.tileSolid[Type] = true;
			Main.tileBlockLight[Type] = true;
			AddMapEntry(FromHexRGB(0x5a4e6d));
			DustType = DustID.Demonite;
			Ashen_Grass_Seeds.TileAssociations[TileID.Dirt] = Type;
			RegisterItemDrop(ItemID.DirtBlock);
			OriginsSets.Tiles.AshenBiomeTiles.Add(Type);
		}
		public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => tileTypeBeingPlaced != TileID.Dirt;
		public override void RandomUpdate(int i, int j) {
			Tile above = Framing.GetTileSafely(i, j - 1);
			if (!above.HasTile && Main.tile[i, j].BlockType == BlockType.Solid) {
				if (WorldGen.genRand.NextBool(250)) above.SetToType((ushort)ModContent.TileType<Fungarust>(), Main.tile[i, j].TileColor);
				else above.SetToType((ushort)ModContent.TileType<Ashen_Foliage>(), Main.tile[i, j].TileColor);

				WorldGen.TileFrame(i, j - 1);
			}
		}
	}
	public class Ashen_Jungle_Grass : OriginTile, IAshenTile {
		public override void SetStaticDefaults() {
			if (ModLoader.HasMod("InfectedQualities")) {
				TileID.Sets.JungleBiome[Type] = 1;
				TileID.Sets.RemixJungleBiome[Type] = 1;
			}
			Origins.PotType.Add(Type, ((ushort)ModContent.TileType<Ashen_Pot>(), 0, 0));
			Origins.PileType.Add(Type, ((ushort)ModContent.TileType<Ashen_Foliage>(), 0, 6));
			TileID.Sets.GrassSpecial[Type] = true;
			TileID.Sets.NeedsGrassFraming[Type] = true;
			TileID.Sets.NeedsGrassFramingDirt[Type] = TileID.Mud;
			TileID.Sets.ChecksForMerge[Type] = true;
			TileID.Sets.Conversion.JungleGrass[Type] = true;
			TileID.Sets.CanBeClearedDuringGeneration[Type] = true;
			TileID.Sets.CanBeDugByShovel[Type] = true;
			Origins.TileTransformsOnKill[Type] = true;
			Main.tileBrick[Type] = true;
			Main.tileSolid[Type] = true;
			Main.tileBlockLight[Type] = true;
			AddMapEntry(FromHexRGB(0x5a4e6d));
			DustType = DustID.Demonite;
			Ashen_Grass_Seeds.TileAssociations[TileID.Mud] = Type;
			RegisterItemDrop(ItemID.MudBlock);
			OriginsSets.Tiles.AshenBiomeTiles.Add(Type);
		}
		public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => tileTypeBeingPlaced != TileID.Mud;
		public override void RandomUpdate(int i, int j) {
			Tile above = Framing.GetTileSafely(i, j - 1);
			if (!above.HasTile && Main.tile[i, j].BlockType == BlockType.Solid) {
				if (WorldGen.genRand.NextBool(250)) above.SetToType((ushort)ModContent.TileType<Fungarust>(), Main.tile[i, j].TileColor);
				else above.SetToType((ushort)ModContent.TileType<Ashen_Foliage>(), Main.tile[i, j].TileColor);

				WorldGen.TileFrame(i, j - 1);
			}
		}
	}
	public class Ashen_Murky_Sludge_Grass : OriginTile, IAshenTile {
		public override void SetStaticDefaults() {
			Murky_Sludge.TilesForSound[Type] = true;
			Origins.PotType.Add(Type, ((ushort)ModContent.TileType<Ashen_Pot>(), 0, 0));
			Origins.PileType.Add(Type, ((ushort)ModContent.TileType<Ashen_Foliage>(), 0, 6));
			TileID.Sets.NeedsGrassFraming[Type] = true;
			TileID.Sets.NeedsGrassFramingDirt[Type] = ModContent.TileType<Murky_Sludge>();
			TileID.Sets.ChecksForMerge[Type] = true;
			TileID.Sets.CanBeClearedDuringGeneration[Type] = true;
			TileID.Sets.CanBeDugByShovel[Type] = true;
			Origins.TileTransformsOnKill[Type] = true;
			OriginsSets.Tiles.LavaAboveEmitsSmoke[Type] = true;
			Main.tileBrick[Type] = true;
			Main.tileSolid[Type] = true;
			Main.tileBlockLight[Type] = true;
			AddMapEntry(FromHexRGB(0x5a4e6d));
			DustType = DustID.Demonite;
			HitSound = SoundID.NPCHit18;
			TileLoader.RegisterConversion(Type, BiomeConversionID.Purity, ModContent.TileType<Murky_Sludge>());
			TileLoader.RegisterConversion(Type, BiomeConversionID.PurificationPowder, ModContent.TileType<Murky_Sludge>());
			TileLoader.RegisterConversion(Type, BiomeConversionID.Chlorophyte, ModContent.TileType<Murky_Sludge>());
			Ashen_Grass_Seeds.TileAssociations[ModContent.TileType<Murky_Sludge>()] = Type;
			RegisterItemDrop(ModContent.ItemType<Murky_Sludge_Item>());
			OriginsSets.Tiles.AshenBiomeTiles.Add(Type);
		}
		public override bool CanReplace(int i, int j, int tileTypeBeingPlaced) => tileTypeBeingPlaced != ModContent.TileType<Murky_Sludge>();
		public override void RandomUpdate(int i, int j) {
			Tile above = Framing.GetTileSafely(i, j - 1);
			if (!above.HasTile && Main.tile[i, j].BlockType == BlockType.Solid) {
				if (WorldGen.genRand.NextBool(250)) above.SetToType((ushort)ModContent.TileType<Fungarust>(), Main.tile[i, j].TileColor);
				else above.SetToType((ushort)ModContent.TileType<Ashen_Foliage>(), Main.tile[i, j].TileColor);

				WorldGen.TileFrame(i, j - 1);
			}
		}
		public override void FloorVisuals(Player player) {
			player.AddBuff(ModContent.BuffType<Murky_Sludge_Debuff>(), 2);
			MathUtils.LinearSmoothing(ref player.gfxOffY, 4, 2);
		}
		public override bool HasWalkDust() {
			return Main.rand.NextBool(3, 25);
		}
		public override void WalkDust(ref int dustType, ref bool makeDust, ref Color color) {
			dustType = DustID.Snow;
			color = Main.rand.NextBool() ? FromHexRGB(0x5a4e6d) : FromHexRGB(0x2c212a);
		}
	}
	[ReinitializeDuringResizeArrays]
	public class Ashen_Grass_Seeds : ModItem {
		public static int[] TileAssociations = TileID.Sets.Factory.CreateIntSet(-1);
		public override void SetStaticDefaults() {
			ItemID.Sets.GrassSeeds[Type] = true;
			ItemID.Sets.GrassSeedDirtTiles[Type] = [TileID.Dirt, TileID.Mud, ModContent.TileType<Murky_Sludge>()];
			ItemID.Sets.DisableAutomaticPlaceableDrop[Type] = true;
			Item.ResearchUnlockCount = 25;
		}
		public override void SetDefaults() {
			Item.CloneDefaults(ItemID.CorruptSeeds);
		}
		public override void OverridePlacementTile(int i, int j, ref int tileToCreate, ref int previewPlaceStyle, ref int? forcedRandom, ref bool? overrideCanPlace) {
			Tile tile = Main.tile[i, j];
			if (tile.HasTile && TileAssociations[tile.TileType] != -1) tileToCreate = TileAssociations[tile.TileType];
		}
	}
}
