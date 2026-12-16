#ifndef FISHER_JADEUNLIT_INCLUDED
#define FISHER_JADEUNLIT_INCLUDED

// Apply the bend after the object transform so the world-space phase and
// the normals used by the depth prepass match the visible leaves.
#if defined(SHADER_STAGE_VERTEX) && defined(SHADERPASS) && !defined(SHADERGRAPH_PREVIEW)
#define HAVE_VERTEX_MODIFICATION
static float3 jadeCurrent = 0;
void ApplyVertexModification(Attributes input, inout float3 normalWS, inout float3 world, float3 timeParameters)
{
    if (jadeCurrent.x < 0.5) return;
    float sway = jadeCurrent.y;
    float t = jadeCurrent.z;
    float3 positionOS = input.positionOS.xyz;
    // Vegetation meshes have a root pivot and unit height. Neighbours
    // share the swell while the shorter waves travel up each stem.
    float3 root = TransformObjectToWorld(float3(0, 0, 0));
    float h = saturate(positionOS.y);
    float phase = dot(root.xz, float2(0.081, 0.053));
    float eddy = dot(root.xz, float2(-0.143, 0.117));
    float3 a = float3(t * 1.13 + phase, t * 1.87 + eddy, t * 0.73 - eddy);
    float3 lag = float3(2.1, 4.3, 1.6);
    float3 wave, slope;
    sincos(a - h * lag, wave, slope);
    float2 flow = float2(wave.x + 0.24 * wave.y, 0.42 * wave.z + 0.18 * wave.x);
    world.xz += sway * (world.y - root.y) * h * flow;

    // Inverse transpose of the horizontal bend for the normals pass.
    slope *= lag;
    float2 dFlow = float2(slope.x + 0.24 * slope.y, 0.42 * slope.z + 0.18 * slope.x);
    normalWS.y -= dot(normalWS.xz, sway * h * (2 * flow - h * dFlow));
}
#endif

void JadeSway_float(float3 PositionOS, float Active, float Sway, float Clock, out float3 Position)
{
    Position = PositionOS;
    #if defined(SHADER_STAGE_VERTEX) && defined(SHADERPASS) && !defined(SHADERGRAPH_PREVIEW)
    jadeCurrent = float3(Active, Sway, Clock);
    #endif
}

#endif
