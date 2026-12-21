shader_type canvas_item;

uniform float blur_x : hint_range(0.0, 255.0, 0.1) = 6.0;
uniform float blur_y : hint_range(0.0, 255.0, 0.1) = 6.0;
uniform float strength : hint_range(0.0, 255.0, 0.01) = 2.0; // flash strength (1.0 = 100%)
uniform int quality : hint_range(0, 3) = 1;
uniform vec4 glow_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform float floor_bias_per_pass : hint_range(0.0, 1.0, 0.01) = 0.33;

uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
uniform sampler2D screen_tex_linear : hint_screen_texture, filter_linear;

uniform vec2 taps[16];
uniform int tap_count;

void fragment() {
	float alpha = texelFetch(screen_tex, ivec2(FRAGCOORD.xy), 0).a;
	float total = 0.0;

	if (alpha < 1.0) {
		vec2 pixel_size = 1.0 / vec2(textureSize(screen_tex, 0));

		for (int j = 0; j < tap_count; j++) {
			float row = 0.0;
			for (int i = 0; i < tap_count; i++) {
				vec2 pos = FRAGCOORD.xy + vec2(taps[i].x, taps[j].x);
				row += textureLod(screen_tex_linear, pos * pixel_size, 0.0).a * taps[i].y;
			}
			total += row * taps[j].y;
		}
	}

	total -= floor_bias_per_pass * 2.0 * float(quality) / 255.0;
	total = clamp(total * strength, 0.0, 1.0);
	COLOR = vec4(glow_color.rgb, glow_color.a * total * (1.0 - alpha));
}
