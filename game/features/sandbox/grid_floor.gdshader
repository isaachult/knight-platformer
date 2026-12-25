// A floor with grid lines fixed in world space (1 unit = 1 m), so movement and distances are visible.
// Every number is a uniform; the material in the scene sets them.
shader_type spatial;

uniform vec4 base_color : source_color = vec4(0.35, 0.3, 0.27, 1.0);
uniform vec4 line_color : source_color = vec4(0.27, 0.23, 0.21, 1.0);
uniform vec4 major_line_color : source_color = vec4(0.2, 0.17, 0.16, 1.0);
// Grid cell size in metres.
uniform float cell_size : hint_range(0.1, 10.0) = 1.0;
// Every this many cells a line is drawn as a major line.
uniform int major_every : hint_range(1, 20) = 5;
// Line width in metres.
uniform float line_width : hint_range(0.0, 0.5) = 0.03;
uniform float major_line_width : hint_range(0.0, 0.5) = 0.06;

varying vec2 world_xz;

void vertex() {
	world_xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

// 1 on a line of the given spacing and width, 0 away from it, smoothed over one pixel.
float grid_line(vec2 position, float spacing, float width) {
	vec2 distance_to_line = abs(fract(position / spacing + 0.5) - 0.5) * spacing;
	vec2 pixel = fwidth(position);
	vec2 line = 1.0 - smoothstep(vec2(width * 0.5), vec2(width * 0.5) + pixel, distance_to_line);
	return max(line.x, line.y);
}

void fragment() {
	float minor = grid_line(world_xz, cell_size, line_width);
	float major = grid_line(world_xz, cell_size * float(major_every), major_line_width);
	vec3 color = mix(base_color.rgb, line_color.rgb, minor);
	ALBEDO = mix(color, major_line_color.rgb, major);
	ROUGHNESS = 1.0;
}
