#ifndef ABYSS_LOWPOLY_COMMON_INCLUDED
#define ABYSS_LOWPOLY_COMMON_INCLUDED

// Shared helpers for the Abyss stylized low-poly shaders: faceted (flat) normals reconstructed per pixel from screen
// derivatives (so meshes keep shared vertices), global wind driven by AbyssWindController, cheap 3D value noise and a
// URP Blinn-Phong lighting wrapper (main + Forward+ additional lights, shadows, SH ambient, fog, SSAO).

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// xyz = horizontal wind direction (normalized), w = strength (0 calm .. 1 blizzard). Set globally at runtime.
float4 _AbyssWind;
// Gust envelope 0..1, Set globally at runtime.
float _AbyssGust;
// Rain wetness 0..1 (darkens and adds sheen), set globally at runtime.
float _AbyssWetness;
float _AbyssHeartPulse; // 0..1, the Dark Pulse's heartbeat (set by HeartbeatVeinPulse)
// Explorer position (xyz) and the radius (w) inside which grass and plants bend away from it. Set by AbyssFoliageInteraction.
float4 _AbyssPlayer;
// x = rim light strength, y = height fog density (per metre looking down), z = height fog reach (m below the camera), w = unused. Set by AbyssAtmosphere.
float4 _AbyssLook;

float AbyssHash31(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float AbyssValueNoise(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    float3 u = f * f * (3.0 - 2.0 * f);
    float n000 = AbyssHash31(i);
    float n100 = AbyssHash31(i + float3(1, 0, 0));
    float n010 = AbyssHash31(i + float3(0, 1, 0));
    float n110 = AbyssHash31(i + float3(1, 1, 0));
    float n001 = AbyssHash31(i + float3(0, 0, 1));
    float n101 = AbyssHash31(i + float3(1, 0, 1));
    float n011 = AbyssHash31(i + float3(0, 1, 1));
    float n111 = AbyssHash31(i + float3(1, 1, 1));
    float nx00 = lerp(n000, n100, u.x), nx10 = lerp(n010, n110, u.x);
    float nx01 = lerp(n001, n101, u.x), nx11 = lerp(n011, n111, u.x);
    return lerp(lerp(nx00, nx10, u.y), lerp(nx01, nx11, u.y), u.z);
}

// Per-pixel face normal; the sign follows the reference direction. Pass the view direction: every facet the camera
// sees faces it, so back faces of double-sided walls light like rock instead of turning black.
float3 AbyssFacetNormal(float3 positionWS, float3 referenceWS)
{
    float3 c = cross(ddy(positionWS), ddx(positionWS));
    float len2 = dot(c, c);
    if (len2 < 1e-20) return referenceWS; // degenerate derivatives (a sliver seen edge-on): never a NaN
    float3 n = c * rsqrt(len2);
    return dot(n, referenceWS) < 0.0 ? -n : n;
}

// Interpolated mesh normal, safe: double-sided blades and petals carry zero normals (both windings cancel out), and
// normalize(0) is NaN, which bloom would spread over the whole screen. Falls back to the given direction.
float3 AbyssSafeNormal(float3 normalWS, float3 fallbackWS)
{
    float len2 = dot(normalWS, normalWS);
    return len2 > 1e-8 ? normalWS * rsqrt(len2) : fallbackWS;
}

// Wind sway in world space: weight 0 at the base, 1 at the tip; phase varies per object/position.
float3 AbyssWindOffset(float3 positionWS, float3 pivotWS, float weight, float flexibility)
{
    float strength = _AbyssWind.w * (0.55 + 0.45 * _AbyssGust);
    float phase = dot(pivotWS, float3(0.37, 0.0, 0.29));
    float t = _Time.y;
    float sway = sin(t * 1.7 + phase) * 0.6 + sin(t * 3.9 + phase * 1.7 + positionWS.y * 0.4) * 0.25;
    float flutter = sin(t * 11.0 + dot(positionWS, float3(2.1, 1.3, 1.7))) * 0.08;
    float3 dir = _AbyssWind.xyz;
    // gust waves roll across the fields along the wind
    float wave = sin(dot(pivotWS.xz, dir.xz) * 0.09 - t * 2.3) * 0.5 + 0.5;
    float amount = weight * weight * flexibility * strength * (0.75 + 0.6 * wave * wave);
    float3 offset = dir * amount * (0.6 + sway) + float3(0.0, -0.15, 0.0) * amount * abs(sway) + dir * flutter * amount;
    // grass and plants part around the explorer: each blade leans away from it, rotating about its own root, so it keeps its length
    // the direction and strength come from a 0.5 m cell around the vertex, so a whole flower head or tuft leans as one piece
    float2 cell = (floor(positionWS.xz * 2.0) + 0.5) * 0.5;
    float3 away = float3(cell.x, 0.0, cell.y) - float3(_AbyssPlayer.x, 0.0, _AbyssPlayer.z);
    float dist = length(away);
    float push = _AbyssPlayer.w > 0.0 ? saturate(1.0 - dist / _AbyssPlayer.w) * saturate(1.0 - abs(pivotWS.y - _AbyssPlayer.y) * 0.35) : 0.0;
    float rise = max(0.0, positionWS.y - pivotWS.y);
    float lowPlant = saturate((1.8 - rise) / 0.6); // only what grows below the explorer's hips bends: trees keep their crowns
    float lean = smoothstep(0.0, 1.0, push) * 1.05 * saturate(flexibility * 3.0) * saturate(weight * 1.5) * lowPlant;
    offset += (dist > 0.001 ? away / dist : float3(0.0, 0.0, 0.0)) * rise * sin(lean) - float3(0.0, rise * (1.0 - cos(lean)), 0.0);
    return offset;
}

// Stylized shading (Far Far West / Satisfactory look): URP Blinn-Phong for every light, shadow and SSAO, then a wrapped
// terminator for the sun (soft, painterly falloff; wide on foliage), shade tinted toward the sky's colour and a warm
// glow along the line where light turns to shade.
half4 AbyssShadeWrap(float3 positionWS, float4 positionCS, float3 normalWS, half3 albedo, half smoothness, half3 emission, float fogFactor, half wrap)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalWS = normalWS;
    inputData.viewDirectionWS = SafeNormalize(GetWorldSpaceNormalizeViewDir(positionWS));
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    inputData.shadowCoord = TransformWorldToShadowCoord(positionWS);
#else
    inputData.shadowCoord = float4(0, 0, 0, 0);
#endif
    inputData.fogCoord = InitializeInputDataFog(float4(positionWS, 1.0), fogFactor);
    inputData.vertexLighting = half3(0, 0, 0);
    inputData.bakedGI = SampleSH(normalWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    inputData.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.specular = half3(1, 1, 1) * smoothness * 0.35;
    surface.smoothness = smoothness;
    surface.normalTS = half3(0, 0, 1);
    surface.emission = emission;
    surface.occlusion = 1.0;
    surface.alpha = 1.0;
    half4 color = UniversalFragmentBlinnPhong(inputData, surface);
    Light sun = GetMainLight(inputData.shadowCoord, positionWS, half4(1, 1, 1, 1));
    half ndl = dot(normalWS, sun.direction);
    half lambert = saturate(ndl), wrapped = saturate((ndl + wrap) / (1.0 + wrap));
    half atten = sun.distanceAttenuation * sun.shadowAttenuation;
    color.rgb += albedo * sun.color * atten * (wrapped - lambert);
    half3 sky = SampleSH(half3(0.0, 1.0, 0.0));
    half3 skyHue = sky / max(max(sky.r, max(sky.g, sky.b)), 0.001);
    color.rgb *= lerp(lerp(half3(1.0, 1.0, 1.0), skyHue, 0.22), half3(1.0, 1.0, 1.0), saturate(wrapped * atten * 1.6));
    half terminator = saturate(1.0 - abs(ndl - 0.06) * 5.0) * sun.shadowAttenuation;
    color.rgb += albedo * sun.color * terminator * half3(0.075, 0.052, 0.036);
    // rim of sky light: silhouettes read against the fog in every layer
    half rim = pow(1.0 - saturate(dot(normalWS, inputData.viewDirectionWS)), 4.0) * _AbyssLook.x;
    color.rgb += rim * (SampleSH(half3(0.0, 1.0, 0.0)) * 0.9 + unity_FogColor.rgb * 0.5);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    // height fog: looking down into the abyss, the depths drown in the layer's fog sooner
    float below = saturate((_WorldSpaceCameraPos.y - positionWS.y) / max(1.0, _AbyssLook.z));
    float travel = length(positionWS - _WorldSpaceCameraPos);
    float deep = (1.0 - exp(-travel * _AbyssLook.y)) * below;
    color.rgb = lerp(color.rgb, unity_FogColor.rgb, saturate(deep));
    return color;
}

half4 AbyssShade(float3 positionWS, float4 positionCS, float3 normalWS, half3 albedo, half smoothness, half3 emission, float fogFactor)
{
    return AbyssShadeWrap(positionWS, positionCS, normalWS, albedo, smoothness, emission, fogFactor, 0.2);
}

// ---- shared shadow/depth helpers ---------------------------------------------------------------------------------
float3 _LightDirection;
float3 _LightPosition;

float4 AbyssShadowPositionCS(float3 positionWS, float3 normalWS)
{
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
    return ApplyShadowClamping(positionCS);
}

#endif
