#ifdef GLOW_CANVAS_ITEM

#ifndef CANVAS_GROUP
uniform bool allow_out_of_bounds = true;
#endif
uniform float blur_x : hint_range(0.0, 255.0, 0.1) = 6.0;
uniform float blur_y : hint_range(0.0, 255.0, 0.1) = 6.0;
uniform float strength : hint_range(0.0, 255.0, 0.01) = 2.0; // flash strength (1.0 = 100%)
uniform int quality : hint_range(0, 3) = 1;
uniform vec4 glow_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform bool knockout = false;
uniform float floor_bias_per_pass : hint_range(0.0, 1.0, 0.01) = 0.33; // quality 2+ only

#ifdef CANVAS_GROUP
uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
uniform sampler2D screen_tex_linear : hint_screen_texture, filter_linear;
#define GLOW_SRC screen_tex
varying flat vec2 v_screen_scale;
#else
uniform bool scale_blur_with_oversampling = true;
#define GLOW_SRC TEXTURE
varying flat vec2 v_pad;
varying flat vec2 v_node_scale;
#endif

const int HALF = 15;
const int MAX_R = 24;
const int TAPS = 2 * MAX_R + 1;
const int PAIRS = MAX_R + 1;

#ifndef CANVAS_GROUP
bool is_inside_usquare(vec2 x) {
	return x == clamp(x, vec2(0.0), vec2(1.0));
}

float local_pad(float blur, float s, int passes) {
	return blur > 0.0 ? ceil(float(max(passes, 1)) * (blur / s + 1.0)) : 0.0;
}
#endif

vec4 blend(vec4 bottom, vec4 top) {
	float alpha = top.a + bottom.a * (1.0 - top.a);
	if (alpha < 0.0001) return vec4(0.0);
	vec3 color = mix(bottom.rgb * bottom.a, top.rgb, top.a) / alpha;
	return vec4(color, alpha);
}

vec3 box_kernel(float width) {
	width = min(width, 255.0);
	if (width <= 1.0) return vec3(0.0);
	float radius = (width - 1.0) * 0.5;
	float m = ceil(radius) - 1.0;
	float edge = floor((radius - m) * 255.0);
	return vec3(m, edge, width);
}

int kernel_reach(vec3 k) {
	return k.z > 0.0 ? int(k.x) + 1 : 0;
}

int floor_div(int num, float den) {
	int q = int(floor(float(num) / den));
	if (float(q + 1) * den <= float(num)) {
		q += 1;
	} else if (float(q) * den > float(num)) {
		q -= 1;
	}
	return q;
}

int alpha_byte(sampler2D tex, ivec2 p, ivec2 size) {
	if (p.x < 0 || p.y < 0 || p.x >= size.x || p.y >= size.y) return 0;
	return int(round(texelFetch(tex, p, 0).a * 255.0));
}

// quality 1

int hblur(sampler2D tex, ivec2 p, ivec2 size, vec3 k) {
	if (k.z <= 0.0) return alpha_byte(tex, p, size);
	int m = int(k.x);
	int sum = alpha_byte(tex, p, size) * 255;
	for (int i = 1; i <= m; i++) {
		sum += (alpha_byte(tex, p + ivec2(i, 0), size) + alpha_byte(tex, p - ivec2(i, 0), size)) * 255;
	}
	ivec2 e = ivec2(m + 1, 0);
	sum += (alpha_byte(tex, p + e, size) + alpha_byte(tex, p - e, size)) * int(k.y);
	return floor_div(sum, 255.0 * k.z);
}

int box_blur_alpha(sampler2D tex, ivec2 p, ivec2 size, vec3 kx, vec3 ky) {
	if (ky.z <= 0.0) return hblur(tex, p, size, kx);
	int m = int(ky.x);
	int sum = hblur(tex, p, size, kx) * 255;
	for (int i = 1; i <= m; i++) {
		sum += (hblur(tex, p + ivec2(0, i), size, kx) + hblur(tex, p - ivec2(0, i), size, kx)) * 255;
	}
	ivec2 e = ivec2(0, m + 1);
	sum += (hblur(tex, p + e, size, kx) + hblur(tex, p - e, size, kx)) * int(ky.y);
	return floor_div(sum, 255.0 * ky.z);
}

// quality 2+

int fit_stride(vec2 width, int passes) {
	vec3 kx = box_kernel(width.x);
	vec3 ky = box_kernel(width.y);
	int need = passes * max(kernel_reach(kx), kernel_reach(ky));
	if (need <= MAX_R) return 1;
	int stride = max(2, int(ceil(float(need) / float(MAX_R - 1))));
	for (int t = 0; t < 8; t++) {
		kx = box_kernel(width.x / float(stride));
		ky = box_kernel(width.y / float(stride));
		if (passes * max(kernel_reach(kx), kernel_reach(ky)) <= MAX_R) break;
		stride += 1;
	}
	return stride;
}

float combined_blur_alpha(sampler2D tex, ivec2 p, ivec2 size, vec2 width, int passes) {
	int stride = fit_stride(width, passes);

	float w[2 * TAPS];
	float tmp[2 * PAIRS];
	int rad[2];
	for (int axis = 0; axis < 2; axis++) {
		int o = axis * TAPS + MAX_R;
		vec3 k = box_kernel((axis == 0 ? width.x : width.y) / float(stride));
		int b = kernel_reach(k);
		for (int i = -MAX_R; i <= MAX_R; i++) w[o + i] = 0.0;
		if (b == 0) {
			w[o] = 1.0;
			rad[axis] = 0;
			continue;
		}
		int m = int(k.x);
		float den = 255.0 * k.z;
		float c = 255.0 / den;
		float edge = k.y / den;
		for (int t = -m; t <= m; t++) w[o + t] = c;
		w[o + m + 1] = edge;
		w[o - m - 1] = edge;
		int r = b;
		for (int pass = 1; pass < passes; pass++) {
			int nr = min(r + b, MAX_R);
			for (int d = -nr; d <= nr; d++) {
				float s = 0.0;
				for (int t = -b; t <= b; t++) {
					int src_i = d - t;
					if (src_i >= -r && src_i <= r) {
						s += (abs(t) <= m ? c : edge) * w[o + src_i];
					}
				}
				tmp[MAX_R + d] = s;
			}
			for (int d = -nr; d <= nr; d++) w[o + d] = tmp[MAX_R + d];
			r = nr;
		}
		rad[axis] = r;
	}

	int rx = rad[0];
	int ry = rad[1];
	float acc = 0.0;
#ifdef CANVAS_GROUP
	if (stride == 1) {
		int nx = 0;
		for (int i = -rx; i <= rx; i += 2) {
			float a = w[MAX_R + i];
			float b = i < rx ? w[MAX_R + i + 1] : 0.0;
			float sw = a + b;
			tmp[nx] = float(i) + (sw > 1e-8 ? b / sw : 0.0);
			tmp[PAIRS + nx] = sw;
			nx++;
		}
		vec2 inv = 1.0 / vec2(size);
		vec2 base = vec2(p) + 0.5;
		for (int j = -ry; j <= ry; j += 2) {
			float a = w[TAPS + MAX_R + j];
			float b = j < ry ? w[TAPS + MAX_R + j + 1] : 0.0;
			float sw = a + b;
			if (sw <= 1e-8) continue;
			float oy = float(j) + b / sw;
			float row = 0.0;
			for (int n = 0; n < nx; n++) {
				row += tmp[PAIRS + n] * texture(screen_tex_linear, (base + vec2(tmp[n], oy)) * inv).a;
			}
			acc += sw * row;
		}
		acc *= 255.0;
	} else
#endif
	{
		for (int j = -ry; j <= ry; j++) {
			float row = 0.0;
			for (int i = -rx; i <= rx; i++) {
				row += w[MAX_R + i] * float(alpha_byte(tex, p + ivec2(i, j) * stride, size));
			}
			acc += w[TAPS + MAX_R + j] * row;
		}
	}
	return max(acc - floor_bias_per_pass * float(2 * passes), 0.0);
}

void vertex() {
#ifdef CANVAS_GROUP
	v_screen_scale = max(vec2(length(CANVAS_MATRIX[0].xy), length(CANVAS_MATRIX[1].xy)), vec2(1e-4));
#else
	v_node_scale = max(vec2(length(MODEL_MATRIX[0].xy), length(MODEL_MATRIX[1].xy)), vec2(1e-4));
	v_pad = vec2(0.0);
	if (allow_out_of_bounds) {
		v_pad = vec2(local_pad(blur_x, v_node_scale.x, quality), local_pad(blur_y, v_node_scale.y, quality));
		VERTEX += (UV * 2.0 - 1.0) * v_pad;
	}
#endif
}

void fragment() {
#ifdef CANVAS_GROUP
	ivec2 isize = textureSize(screen_tex, 0);
	vec2 f = FRAGCOORD.xy;
	vec4 src = texelFetch(screen_tex, ivec2(f), 0);
	if (src.a > 0.0001) src.rgb /= src.a;
#else
	vec2 base_size = 1.0 / TEXTURE_PIXEL_SIZE;
	ivec2 isize = textureSize(TEXTURE, 0);
	vec2 raster_size = vec2(isize);
	vec2 ovs = raster_size / base_size;

	vec2 uv = (UV * (base_size + 2.0 * v_pad) - v_pad) / base_size;
	vec4 src = is_inside_usquare(uv) ? texture(TEXTURE, uv) : vec4(0.0);
	vec2 f = uv * raster_size;
#endif

	if (knockout && src.a >= 1.0) {
		COLOR = vec4(glow_color.rgb, 0.0);
	} else {
		vec2 b = vec2(blur_x, blur_y);
#ifdef CANVAS_GROUP
		vec2 width = b * v_screen_scale;
#else
		vec2 width = scale_blur_with_oversampling ? ((b - 1.0) * ovs + 1.0) / v_node_scale : b / v_node_scale;
#endif
		width = round(width * 65536.0) / 65536.0;
		vec3 kx = box_kernel(width.x);
		vec3 ky = box_kernel(width.y);

		ivec2 p = ivec2(floor(f));
		float blurred;
		if (quality <= 0) {
			blurred = float(alpha_byte(GLOW_SRC, p, isize));
		} else if (quality == 1 && max(kernel_reach(kx), kernel_reach(ky)) <= HALF) {
			blurred = float(box_blur_alpha(GLOW_SRC, p, isize, kx, ky));
		} else {
			blurred = combined_blur_alpha(GLOW_SRC, p, isize, width, max(quality, 1));
		}
		float blur = blurred / 255.0;

		float q_strength = floor(strength * 256.0 + 1e-4) / 256.0;
		float q_alpha = floor(glow_color.a * 255.0 + 1e-3) / 255.0;
		float g = q_alpha * clamp(blur * q_strength, 0.0, 1.0);

		if (knockout) {
			COLOR = vec4(glow_color.rgb, g * (1.0 - src.a));
		} else {
			COLOR = blend(vec4(glow_color.rgb, g), src);
		}
	}
}
#endif
