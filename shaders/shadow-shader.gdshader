shader_type canvas_item;
render_mode unshaded;

uniform vec4 color : source_color; 
uniform float angle : hint_range(0,360); 
uniform float max_dist : hint_range(0,1000) = 100; 
uniform int max_steps : hint_range(4, 64) = 24;
uniform sampler2D gradientTexture;

vec4 get_gradient_color(float position) { 
    return texture(gradientTexture, vec2(position, 0.5)); 
}

void fragment() { 
    vec2 at = screen_uv_to_sdf(SCREEN_UV); 
    float d = texture_sdf(at);

    // Early out for pixels too far from any occluder to receive a shadow.
    if (d >= max_dist) {
        discard;
    }

    float ang_rad = angle * 3.1416 / 180.0;
    vec2 dir = vec2(sin(ang_rad), cos(ang_rad)); 
    float accum = 0.0;

    for (int i = 0; i < max_steps; i++) {
        accum += d;
        if (d < 0.5 || accum >= max_dist) {
            break;
        }
        at += d * dir;
        d = texture_sdf(at);
    }

    float alpha = 1.0 - min(1.0, accum / max_dist);
    
    // the gradient controls the falloff of the shadow
    alpha = get_gradient_color(alpha).r;
    
    COLOR = vec4(color.rgb, alpha * color.a);
}