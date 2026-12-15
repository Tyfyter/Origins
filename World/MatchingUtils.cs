using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;

namespace Origins.World {
	public class TilePatternMatcher {
		readonly Point origin;
		readonly Predicate<Tile>[,] pattern;
		public TilePatternMatcher(string pattern, IDictionary<char, Predicate<Tile>> types, char origin = 'O') {
			string[] rows = pattern.Split('\n');
			this.pattern = new Predicate<Tile>[rows[0].Length, rows.Length];

			for (int j = 0; j < rows.Length; j++) {
				for (int i = 0; i < rows[j].Length; i++) {
					if (rows[j][i] == origin) {
						this.origin = new(i, j);
					}
					types.TryGetValue(rows[j][i], out this.pattern[i, j]);
				}
			}
			for (int i = 0; i < this.pattern.GetLength(0); i++)
				for (int j = 0; j < this.pattern.GetLength(1); j++)
					this.pattern[i, j] ??= _ => true;
		}
		public bool Matches(Point pos) {
			pos.X -= origin.X;
			pos.Y -= origin.Y;
			for (int i = 0; i < pattern.GetLength(0); i++) {
				int x = i + pos.X;
				for (int j = 0; j < pattern.GetLength(1); j++) {
					int y = j + pos.Y;
					if (!pattern[i, j](Framing.GetTileSafely(x, y))) return false;
				}
			}
			return true;
		}
	}
	public ref struct AreaAnalysis {
		int minX;
		int minY;
		int maxX;
		int maxY;
		bool broke;
		HashSet<Point> walked;
		List<Point> counted;
		public readonly int MinX => minX;
		public readonly int MinY => minY;
		public readonly int MaxX => maxX;
		public readonly int MaxY => maxY;
		public readonly bool Broke => broke;
		public readonly IReadOnlySet<Point> Walked => walked;
		public readonly IReadOnlyList<Point> Counted => counted;
		public readonly bool[,] GetCountedMap() {
			bool[,] output = new bool[maxX + 1 - minX, maxY + 1 - minY];
			for (int i = 0; i < counted.Count; i++) {
				Point pos = counted[i];
				output[pos.X - minX, pos.Y - minY] = true;
			}
			return output;
		}
		public readonly void AndCountedMap(bool[,] output, int mapMinX, int mapMinY) {
			for (int i = 0; i < counted.Count; i++) {
				Point pos = counted[i];
				output[pos.X - mapMinX, pos.Y - mapMinY] &= true;
			}
		}
		public readonly void OrCountedMap(bool[,] output, int mapMinX, int mapMinY) {
			for (int i = 0; i < counted.Count; i++) {
				Point pos = counted[i];
				output[pos.X - mapMinX, pos.Y - mapMinY] |= true;
			}
		}
		public delegate bool Breaker(AreaAnalysis analysis);
		public delegate bool Counter(Point position);
		public static Point[] Orthogonals => [new(0, 1), new(0, -1), new(1, 0), new(-1, 0)];
		//public static bool HasFullSolidTile { get; } = _HasFullSolidTile;
		//public static bool DoNotBreak { get; } = _DoNotBreak;
		public static bool HasFullSolidTile(Point position) => Main.tile[position].HasFullSolidTile();
		public static bool DoNotBreak(AreaAnalysis _) => false;
		public static AreaAnalysis March(int i, int j, Point[] directions, Counter shouldCount, Breaker shouldBreak, HashSet<Point> walkedSet, List<Point> countedList) {
			AreaAnalysis analysis = new() {
				minX = i,
				maxX = i,
				minY = j,
				maxY = j,
				walked = walkedSet,
				counted = countedList
			};
			analysis.DoMarch(new(i, j), directions, shouldCount, shouldBreak);
			return analysis;
		}
		public static AreaAnalysis March(int i, int j, Point[] directions, Counter shouldCount, Breaker shouldBreak) {
			AreaAnalysis analysis = new() {
				minX = i,
				maxX = i,
				minY = j,
				maxY = j,
				walked = [],
				counted = []
			};
			analysis.DoMarch(new(i, j), directions, shouldCount, shouldBreak);
			return analysis;
		}
		void DoMarch(Point start, Span<Point> directions, Counter shouldCount, Breaker shouldBreak) {
			Stack<Point> queue = new();
			queue.Push(start);
			walked.Add(start);
			while (queue.TryPop(out Point position)) {
				if (shouldCount(position)) {
					Min(ref minX, position.X);
					Max(ref maxX, position.X);
					Min(ref minY, position.Y);
					Max(ref maxY, position.Y);
					counted.Add(position);
					for (int i = 0; i < directions.Length; i++) {
						Point next = directions[i];
						next.X += position.X;
						next.Y += position.Y;
						if (walked.Add(next)) {
							queue.Push(next);
						}
					}
					if (shouldBreak(this)) {
						broke = true;
						break;
					}
				}
			}
		}
		static void Min(ref int current, int @new) {
			if (current > @new) current = @new;
		}
		static void Max(ref int current, int @new) {
			if (current < @new) current = @new;
		}
	}
	public ref struct AreaAnalysis16 {
		int minX;
		int minY;
		int maxX;
		int maxY;
		bool broke;
		HashSet<Point16> walked;
		List<Point16> counted;
		public readonly int MinX => minX;
		public readonly int MinY => minY;
		public readonly int MaxX => maxX;
		public readonly int MaxY => maxY;
		public readonly bool Broke => broke;
		public readonly IReadOnlySet<Point16> Walked => walked;
		public readonly IReadOnlyList<Point16> Counted => counted;
		public readonly bool[,] GetCountedMap() {
			bool[,] output = new bool[maxX + 1 - minX, maxY + 1 - minY];
			for (int i = 0; i < counted.Count; i++) {
				Point16 pos = counted[i];
				output[pos.X - minX, pos.Y - minY] = true;
			}
			return output;
		}
		public readonly void AndCountedMap(bool[,] output, int mapMinX, int mapMinY) {
			for (int i = 0; i < counted.Count; i++) {
				Point16 pos = counted[i];
				output[pos.X - mapMinX, pos.Y - mapMinY] &= true;
			}
		}
		public readonly void OrCountedMap(bool[,] output, int mapMinX, int mapMinY) {
			for (int i = 0; i < counted.Count; i++) {
				Point16 pos = counted[i];
				output[pos.X - mapMinX, pos.Y - mapMinY] |= true;
			}
		}
		public delegate bool Breaker(AreaAnalysis16 analysis);
		public delegate bool Counter(Point16 position);
		public static Point16[] Orthogonals => [new(0, 1), new(0, -1), new(1, 0), new(-1, 0)];
		//public static bool HasFullSolidTile { get; } = _HasFullSolidTile;
		//public static bool DoNotBreak { get; } = _DoNotBreak;
		public static bool HasFullSolidTile(Point16 position) => Main.tile[position].HasFullSolidTile();
		public static bool DoNotBreak(AreaAnalysis16 _) => false;
		public static AreaAnalysis16 March(int i, int j, Point16[] directions, Counter shouldCount, Breaker shouldBreak, HashSet<Point16> walkedSet, List<Point16> countedList) {
			AreaAnalysis16 analysis = new() {
				minX = i,
				maxX = i,
				minY = j,
				maxY = j,
				walked = walkedSet,
				counted = countedList
			};
			analysis.DoMarch(new(i, j), directions, shouldCount, shouldBreak);
			return analysis;
		}
		public static AreaAnalysis16 March(int i, int j, Point16[] directions, Counter shouldCount, Breaker shouldBreak) {
			AreaAnalysis16 analysis = new() {
				minX = i,
				maxX = i,
				minY = j,
				maxY = j,
				walked = [],
				counted = []
			};
			analysis.DoMarch(new(i, j), directions, shouldCount, shouldBreak);
			return analysis;
		}
		void DoMarch(Point16 start, Span<Point16> directions, Counter shouldCount, Breaker shouldBreak) {
			Stack<Point16> queue = new();
			queue.Push(start);
			walked.Add(start);
			while (queue.TryPop(out Point16 position)) {
				if (shouldCount(position)) {
					Min(ref minX, position.X);
					Max(ref maxX, position.X);
					Min(ref minY, position.Y);
					Max(ref maxY, position.Y);
					counted.Add(position);
					for (int i = 0; i < directions.Length; i++) {
						Point16 next = position + directions[i];
						if (walked.Add(next)) queue.Push(next);
					}
					if (shouldBreak(this)) {
						broke = true;
						break;
					}
				}
			}
		}
		static void Min(ref int current, int @new) {
			if (current > @new) current = @new;
		}
		static void Max(ref int current, int @new) {
			if (current < @new) current = @new;
		}
	}
}
