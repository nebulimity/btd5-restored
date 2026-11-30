using System;

public static class Intersection
{
	private static Vec2 _v1 = new Vec2();
	private static Vec2 _v2 = new Vec2();
	private static Vec2 _a = new Vec2();

	public static bool TestCircleCircle(Vec2 centerA, double radiusA, Vec2 centerB, double radiusB)
	{
		return (centerA.X - centerB.X) * (centerA.X - centerB.X) + (centerA.Y - centerB.Y) * (centerA.Y - centerB.Y) <= (radiusA + radiusB) * (radiusA + radiusB);
	}

	public static bool TestLineLine(Vec2 startA, Vec2 endA, Vec2 startB, Vec2 endB)
	{
		_v1 = Vec2.Subtract(endA, startA, _v1);
		_v2 = Vec2.Subtract(endB, startB, _v2);

		Vec2 startDiff = Vec2.Subtract(startB, startA, _a);
		double denominator = _v1.Cross(_v2);

		if (denominator == 0)
		{
			return false;
		}

		double tA = startDiff.Cross(_v2) / denominator;
		double tB = startDiff.Cross(_v1) / denominator;

		return tA >= 0 && tA <= 1 && tB >= 0 && tB <= 1;
	}

	public static bool TestCircleLine(Vec2 start, Vec2 segment, Vec2 center, double radius)
	{
		Vec2 toStart = Vec2.Subtract(start, center, _v1);

		double a = segment.Dot(segment);
		double b = 2 * toStart.Dot(segment);
		double c = toStart.Dot(toStart) - radius * radius;
		double discriminant = b * b - 4 * a * c;

		if (discriminant < 0)
		{
			return false;
		}

		discriminant = Math.Sqrt(discriminant);

		double t1 = (-b + discriminant) / (2 * a);
		double t2 = (-b - discriminant) / (2 * a);

		if (t1 * t2 < 0 || t1 >= 0 && t1 <= 1 || t2 >= 0 && t2 <= 1)
		{
			return true;
		}

		return false;
	}

	public static bool PointInCircle(double px, double py, double cx, double cy, double radius)
	{
		return (px - cx) * (px - cx) + (py - cy) * (py - cy) <= radius * radius;
	}

	public static bool CircleIntersectsRect(double cx, double cy, double radius, double rectX, double rectY, double width, double height)
	{
		double distX = Math.Abs(cx - rectX - width * 0.5);
		double maxDistX = width * 0.5 + radius;

		if (distX > maxDistX)
		{
			return false;
		}

		double distY = Math.Abs(cy - rectY - height * 0.5);
		double maxDistY = height * 0.5 + radius;

		if (distY > maxDistY)
		{
			return false;
		}

		if (distX <= width * 0.5 || cy <= height * 0.5) // checked with bytecode, checks against cy instead of distY, ninja kiwi bug
		{
			return true;
		}

		double cornerDistX = distX - width * 0.5;
		double cornerDistY = distY - height * 0.5;

		return cornerDistX * cornerDistX + cornerDistY * cornerDistY <= radius * radius;
	}
}
