shader_type spatial;

// Cara de los modelos: el dibujo (PNG con fondo transparente) va encima del color de piel.
uniform vec4 skin_color : source_color = vec4(0.8, 0.55, 0.42, 1.0);
uniform sampler2D face_texture : source_color, filter_nearest, hint_default_transparent;
// Para que la cara se vea en la oscuridad (los zombies la usan).
uniform float face_glow = 0.0;

void fragment() {
	vec4 face = texture(face_texture, UV);
	ALBEDO = mix(skin_color.rgb, face.rgb, face.a);
	EMISSION = face.rgb * face.a * face_glow;
	ROUGHNESS = 0.9;
}
