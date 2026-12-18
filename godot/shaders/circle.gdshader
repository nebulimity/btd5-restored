shader_type canvas_item;

void fragment() {
	float d = length(UV * 2.0 - 1.0);
	float aa = max(fwidth(d), 1e-4);
	COLOR.a *= clamp((1.0 - d) / aa + 0.5, 0.0, 1.0);
}
