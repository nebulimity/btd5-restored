using System;
using Godot;

public partial class GlowGroup : CanvasGroup
{
	private Vector2 _blur;
	private int _quality;
	private Vector2 _lastScale;

	private readonly Vector2[] _pairs = new Vector2[16];

	public override void _Ready()
	{
		UpdateOutlineParams();
	}

	private void UpdateOutlineParams()
	{
		ShaderMaterial material = (ShaderMaterial)Material;
		_blur = new Vector2((float)material.GetShaderParameter("blur_x"), (float)material.GetShaderParameter("blur_y"));
		_quality = (int)material.GetShaderParameter("quality");
		_lastScale = Vector2.Zero;

		UpdateMargins();
	}

	public void UpdateMargins()
	{
		Vector2 scale = GetViewportTransform().Scale.Abs();
		if (scale == _lastScale) return;
		_lastScale = scale;

		Vector2 reach = _quality * (_blur * scale * 0.5f + Vector2.One);
		FitMargin = Mathf.Ceil(Mathf.Max(reach.X, reach.Y));
		ClearMargin = FitMargin * 2f;

		double[] box = BoxWeights(_blur.X * scale.X);
		double[] weights = box;

		for (int i = 0; i < _quality - 1; i++)
		{
			weights = Convolve(weights, box);
		}

		int count = MakePairs(weights, _pairs);

		ShaderMaterial material = (ShaderMaterial)Material;
		material.SetShaderParameter("taps", _pairs);
		material.SetShaderParameter("tap_count", count);
	}

	private static double[] BoxWeights(double width)
	{
		if (width <= 1)
		{
			return [1.0];
		}

		double radius = (width - 1) / 2;
		int m = (int)Math.Ceiling(radius) - 1;
		double edge = Math.Floor((radius - m) * 255.0) / 255.0;

		double[] weights = new double[2 * m + 3];
		Array.Fill(weights, 1.0 / width);

		weights[0] = edge / width;
		weights[weights.Length - 1] = edge / width;

		return weights;
	}

	private static double[] Convolve(double[] a, double[] b)
	{
		double[] result = new double[a.Length + b.Length - 1];

		for (int i = 0; i < a.Length; i++)
		{
			for (int j = 0; j < b.Length; j++)
			{
				result[i + j] += a[i] * b[j];
			}
		}

		return result;
	}

	private static int MakePairs(double[] weights, Vector2[] pairs)
	{
		int center = (weights.Length - 1) / 2;
		int count = 0;

		for (int i = 0; i < weights.Length && count < pairs.Length; i += 2)
		{
			double a = weights[i];
			double b = i + 1 < weights.Length ? weights[i + 1] : 0;
			double sum = a + b;

			if (sum < 1e-8)
			{
				continue;
			}

			pairs[count] = new Vector2((float)(i - center + b / sum), (float)sum);
			count++;
		}

		return count;
	}
}
