shader_type spatial;
render_mode unshaded, cull_back, depth_draw_opaque;

// 图块图集，例如 192x224、每格 16x16 的地面图集
uniform sampler2D atlas : source_color, filter_nearest, repeat_disable;
// 图集内格子的数量（列, 行）
uniform vec2 atlas_tiles = vec2(12.0, 14.0);
// 纯色地块的起始格（列, 行）
uniform vec2 base_tile = vec2(0.0, 8.0);
// 从 base_tile 开始向右可取几块变体，用于打散重复感
uniform float variant_count = 6.0;
// 每 1 个世界单位对应多少格（1 格 = 1 单位时为 1.0）
uniform float tiles_per_unit = 1.0;
uniform vec4 tint : source_color = vec4(1.0, 1.0, 1.0, 1.0);

varying vec2 world_xz;

float hash21(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

void vertex() {
	// 用世界坐标铺砖，地面缩放、位移都不会让图块拉伸
	world_xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
	vec2 uv = world_xz * tiles_per_unit;
	vec2 cell = floor(uv);
	vec2 local_uv = fract(uv);

	// 按格子随机挑一块变体
	float rnd = hash21(cell);
	float variant = floor(rnd * variant_count);
	vec2 tile = base_tile + vec2(variant, 0.0);
	vec2 tile_uv = (tile + local_uv) / atlas_tiles;

	vec3 color = texture(atlas, tile_uv).rgb * tint.rgb;
	// 每格轻微明暗差，进一步降低重复感
	color *= mix(0.94, 1.05, hash21(cell + 31.7));
	ALBEDO = color;
}
