shader_type canvas_item;
render_mode unshaded;

uniform float circle_size : hint_range(0.0, 1.05);
uniform float circle_x : hint_range(0.0, 1.0);
uniform float circle_y : hint_range(0.0, 1.0);
uniform float screen_width;
uniform float screen_height;

varying float v_ratio;

void vertex() {
	v_ratio = screen_width / screen_height;
}

void fragment() {
	vec2 d = vec2((UV.x - circle_x) * v_ratio, UV.y - circle_y);
	float dist = length(d);
	float aa = max(fwidth(dist), 1e-5);
	
	COLOR.a = clamp((dist - circle_size) / aa + 0.5, 0.0, 1.0);
}
