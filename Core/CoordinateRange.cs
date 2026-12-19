using System;
using Terraria;

namespace Origins.Core; 
public record struct CoordinateRange(float Min, float Max) {
	public static CoordinateRange FromStart(float start, float movement) {
		movement += start;
		MinMax(ref start, ref movement);
		return new(start, movement);
	}
	public static CoordinateRange FromCenter(float start, float size) =>
		new(start - size * 0.5f, start + size * 0.5f);
	public readonly float Distance(CoordinateRange other) =>
		float.Abs(Clamp(other.Min) - other.Clamp(Min));
	public readonly float Clamp(float value) => float.Clamp(value, Min, Max);
	public readonly float Lerp(float value) => float.Lerp(Min, Max, value);
	public readonly float GetLerpValue(float value, bool clamped = false) => Utils.GetLerpValue(Min, Max, value, clamped);
}
public static class CoorinateExtensions {
	public static CoordinateRange RangeX(this Rectangle rectangle) => new(rectangle.X, rectangle.Right);
	public static CoordinateRange RangeY(this Rectangle rectangle) => new(rectangle.Y, rectangle.Bottom);
	public static (int start, int[] deviation) GetTerrainDeviation(this Rectangle rectangle, int range) {
		Span<int> height = stackalloc int[rectangle.Width];
		for (int i = rectangle.X; i < rectangle.Right; i++) {
			int j = rectangle.Y;
			while (j < rectangle.Bottom && !Main.tile[i, j].HasFullSolidTile()) j++;
			height[i - rectangle.X] = j;
		}
		int[] result = new int[rectangle.Width - range * 2];
		for (int i = range; i < result.Length; i++) {
			ref int diff = ref result[i];
			for (int d = -range; d < range; d++) diff += int.Abs(height[i + d] - height[i]);
		}
		return (rectangle.X + range, result);
	}
}