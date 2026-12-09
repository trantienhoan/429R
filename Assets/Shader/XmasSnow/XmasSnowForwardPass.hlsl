// Made by make_shader.py (2026-12-08; snow on top added the same night; its height limit 2026-12-09) from URP 17.3's LitForwardPass.hlsl, plus the Christmas snow detail. Re-make it after a URP update.
#ifndef UNIVERSAL_FORWARD_LIT_PASS_INCLUDED
#define UNIVERSAL_FORWARD_LIT_PASS_INCLUDED
#define XMAS_SNOW_FORWARD_PASS

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

#if defined(_PARALLAXMAP)
#define REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR
#endif

#if (defined(_NORMALMAP) || (defined(_PARALLAXMAP) && !defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR))) || defined(_DETAIL)
#define REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR
#endif

// keep this file in sync with LitGBufferPass.hlsl

struct Attributes
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
    float4 tangentOS    : TANGENT;
    float2 texcoord     : TEXCOORD0;
    float2 staticLightmapUV   : TEXCOORD1;
    float2 dynamicLightmapUV  : TEXCOORD2;
    float3 snowRestPos        : TEXCOORD4;  // mesh uv4: the rest (bind) position, so skinned parts don't slide (0 = none)
    float4 snowRestNormal     : TEXCOORD5;  // mesh uv5: the rest normal (0 = none: use the mesh's own); w 0 = the mesh's
                                            // tangent is the snow's rest tangent (skinned snow), 1 / missing = it isn't
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv                       : TEXCOORD0;

#if defined(REQUIRES_WORLD_SPACE_POS_INTERPOLATOR)
    float3 positionWS               : TEXCOORD1;
#endif

    float3 normalWS                 : TEXCOORD2;
#if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR)
    half4 tangentWS                : TEXCOORD3;    // xyz: tangent, w: sign
#endif

#ifdef _ADDITIONAL_LIGHTS_VERTEX
    half4 fogFactorAndVertexLight   : TEXCOORD5; // x: fogFactor, yzw: vertex light
#else
    half  fogFactor                 : TEXCOORD5;
#endif

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord              : TEXCOORD6;
#endif

#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS                : TEXCOORD7;
#endif

    DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 8);
#ifdef DYNAMICLIGHTMAP_ON
    float2  dynamicLightmapUV : TEXCOORD9; // Dynamic lightmap UVs
#endif

#ifdef USE_APV_PROBE_OCCLUSION
    float4 probeOcclusion : TEXCOORD10;
#endif

    float3 snowPos                  : TEXCOORD11; // rest position x object scale x tiling
    half4 snowNormalOS              : TEXCOORD12; // rest normal (rest space); w 1 = turn the bumps with the rest frame
    half3 snowTangentRest           : TEXCOORD13; // the rest tangent (SnowRestTangent of the vertex's rest normal)
    half3 snowTangentWS             : TEXCOORD14; // the same tangent now (skinned), world space

    float4 positionCS               : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// ---- Christmas snow -------------------------------------------------------------------------------------------------
// The rest tangent the skinned snow meshes carry as their tangent (XmasSnowSetup.RestTangent, the same sums): skinning
// turns it with the bones, so the rest frame (it, the rest normal) maps onto the frame now exactly, whatever the bones do.
float3 SnowRestTangent(float3 n)
{
    float3 r = abs(n.y) < 0.95 ? float3(0, 1, 0) : float3(1, 0, 0);
    return normalize(cross(r, n));
}

// The rest normal turned to the surface's normal now (the shortest turn): exact for rigid parts, and for skinned parts it
// follows the bone's bend (the twist round the normal is lost, which a noise tile doesn't show).
half3 SnowTurn(half3 v, half3 from, half3 to)
{
    half c = dot(from, to);
    if (c < -0.99h) return -v;
    half3 k = cross(from, to);
    return v * c + cross(k, v) + k * (dot(k, v) / (1.0h + c));
}

// A soft value noise (0..1) in 3D: the ragged edge of the snow on top.
float SnowHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float SnowNoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(SnowHash(i), SnowHash(i + float3(1, 0, 0)), f.x),
                     lerp(SnowHash(i + float3(0, 1, 0)), SnowHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(SnowHash(i + float3(0, 0, 1)), SnowHash(i + float3(1, 0, 1)), f.x),
                     lerp(SnowHash(i + float3(0, 1, 1)), SnowHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// The snow on a palette swatch: the tile mapped three ways from the rest position (blended by the rest normal), as
// colour x2, a sparkle (shinier there) and bumps (whiteout blend).
// Snow on top (off while _SnowTop is 0; 2026-12-08, the tree's broken pieces): wherever the surface looked up at rest
// (its normal in object space against _SnowTopUp, so it stays on a piece as it tumbles), with a ragged edge; it covers
// the material's own colour, glow and bumps with _SnowTopColor x the same tile.
// _SnowTopAbove (2026-12-09, the magic hat tables): no snow on top below that height in the object (metres x its scale),
// so a shelf under a table top stays bare. -1000 = no limit.
void ApplySnow(Varyings input, inout SurfaceData surfaceData, inout InputData inputData)
{
    half mask = SAMPLE_TEXTURE2D(_SnowMask, sampler_SnowMask, input.uv).r * _SnowStrength;
    half3 nr = normalize(input.snowNormalOS.xyz);
    float3 p = input.snowPos;
    half top = 0.0h;
    UNITY_BRANCH
    if (_SnowTop > 0.001h)
    {
        half rag = (half)(SnowNoise(p * 2.3) * 0.65 + SnowNoise(p * 6.1 + 17.0) * 0.35) - 0.5h;
        top = smoothstep(_SnowTopFrom, _SnowTopTo, dot(nr, normalize((half3)_SnowTopUp.xyz)) + rag * _SnowTopNoise) * _SnowTop;
        top *= (half)step(_SnowTopAbove, p.y / max(_SnowTiling, 0.0001));
    }
    half cover = max(mask, top);
    UNITY_BRANCH
    if (cover < 0.004h) return;
    half3 w = pow(abs(nr), 4.0h);
    w /= (w.x + w.y + w.z);
    half4 dx = SAMPLE_TEXTURE2D(_SnowDetail, sampler_SnowDetail, p.zy);
    half4 dy = SAMPLE_TEXTURE2D(_SnowDetail, sampler_SnowDetail, p.xz);
    half4 dz = SAMPLE_TEXTURE2D(_SnowDetail, sampler_SnowDetail, p.xy);
    half4 d = dx * w.x + dy * w.y + dz * w.z;
    surfaceData.albedo *= lerp(half3(1, 1, 1), d.rgb * 2.0h, mask);
    surfaceData.albedo = lerp(surfaceData.albedo, _SnowTopColor.rgb * d.rgb * 2.0h, top);
    surfaceData.emission *= 1.0h - top;
    surfaceData.metallic *= 1.0h - top;
    half sparkle = d.a * cover * _SnowSparkle;
    surfaceData.smoothness = lerp(surfaceData.smoothness, 0.9h, sparkle);
    surfaceData.albedo += sparkle * 0.25h;

    UNITY_BRANCH
    if (_SnowNormalStrength > 0.001h)
    {
        half3 tx = UnpackNormalScale(SAMPLE_TEXTURE2D(_SnowNormal, sampler_SnowNormal, p.zy), _SnowNormalStrength);
        half3 ty = UnpackNormalScale(SAMPLE_TEXTURE2D(_SnowNormal, sampler_SnowNormal, p.xz), _SnowNormalStrength);
        half3 tz = UnpackNormalScale(SAMPLE_TEXTURE2D(_SnowNormal, sampler_SnowNormal, p.xy), _SnowNormalStrength);
        tx = half3(tx.xy + nr.zy, abs(tx.z) * nr.x);
        ty = half3(ty.xy + nr.xz, abs(ty.z) * nr.y);
        tz = half3(tz.xy + nr.xy, abs(tz.z) * nr.z);
        half3 nOS = normalize(tx.zyx * w.x + ty.xzy * w.y + tz.xyz * w.z);
        half3 n;
        if (input.snowNormalOS.w > 0.5h)
        {
            // skinned snow: the rest frame -> the frame now (tangent, bitangent, normal)
            half3 nc = normalize(inputData.normalWS);
            half3 tr = input.snowTangentRest; tr = normalize(tr - nr * dot(tr, nr));
            half3 tc = input.snowTangentWS; tc = normalize(tc - nc * dot(tc, nc));
            n = tc * dot(nOS, tr) + cross(nc, tc) * dot(nOS, cross(nr, tr)) + nc * dot(nOS, nr);
        }
        else
        {
            half3 restWS = normalize(TransformObjectToWorldNormal(nr));
            half3 bumpWS = normalize(TransformObjectToWorldNormal(nOS));
            n = SnowTurn(bumpWS, restWS, inputData.normalWS);
        }
        inputData.normalWS = normalize(lerp(inputData.normalWS, n, cover));
    }
}

void InitializeInputData(Varyings input, half3 normalTS, out InputData inputData)
{
    inputData = (InputData)0;

#if defined(REQUIRES_WORLD_SPACE_POS_INTERPOLATOR)
    inputData.positionWS = input.positionWS;
#endif

#if defined(DEBUG_DISPLAY)
    inputData.positionCS = input.positionCS;
#endif

    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
#if defined(_NORMALMAP) || defined(_DETAIL)
    float sgn = input.tangentWS.w;      // should be either +1 or -1
    float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
    half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz);

    #if defined(_NORMALMAP)
    inputData.tangentToWorld = tangentToWorld;
    #endif
    inputData.normalWS = TransformTangentToWorld(normalTS, tangentToWorld);
#else
    inputData.normalWS = input.normalWS;
#endif

    inputData.normalWS = NormalizeNormalPerPixel(inputData.normalWS);
    inputData.viewDirectionWS = viewDirWS;

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    inputData.shadowCoord = input.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    inputData.shadowCoord = TransformWorldToShadowCoord(inputData.positionWS);
#else
    inputData.shadowCoord = float4(0, 0, 0, 0);
#endif
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactorAndVertexLight.x);
    inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
#else
    inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
#endif

    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

    #if defined(DEBUG_DISPLAY)
    #if defined(DYNAMICLIGHTMAP_ON)
    inputData.dynamicLightmapUV = input.dynamicLightmapUV;
    #endif
    #if defined(LIGHTMAP_ON)
    inputData.staticLightmapUV = input.staticLightmapUV;
    #else
    inputData.vertexSH = input.vertexSH;
    #endif
    #if defined(USE_APV_PROBE_OCCLUSION)
    inputData.probeOcclusion = input.probeOcclusion;
    #endif
    #endif
}

void InitializeBakedGIData(Varyings input, inout InputData inputData)
{
    #if defined(_SCREEN_SPACE_IRRADIANCE)
    inputData.bakedGI = SAMPLE_GI(_ScreenSpaceIrradiance, input.positionCS.xy);
    #elif defined(DYNAMICLIGHTMAP_ON)
    inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.dynamicLightmapUV, input.vertexSH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
    #elif !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
    inputData.bakedGI = SAMPLE_GI(input.vertexSH,
        GetAbsolutePositionWS(inputData.positionWS),
        inputData.normalWS,
        inputData.viewDirectionWS,
        input.positionCS.xy,
        input.probeOcclusion,
        inputData.shadowMask);
    #else
    inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
    #endif
}

///////////////////////////////////////////////////////////////////////////////
//                  Vertex and Fragment functions                            //
///////////////////////////////////////////////////////////////////////////////

// Used in Standard (Physically Based) shader
Varyings LitPassVertex(Attributes input)
{
    Varyings output = (Varyings)0;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);

    // normalWS and tangentWS already normalize.
    // this is required to avoid skewing the direction during interpolation
    // also required for per-vertex lighting and SH evaluation
    VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

    half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);

    half fogFactor = 0;
    #if !defined(_FOG_FRAGMENT)
        fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
    #endif

    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);

    // already normalized from normal transform to WS.
    output.normalWS = normalInput.normalWS;
#if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR) || defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    real sign = input.tangentOS.w * GetOddNegativeScale();
    half4 tangentWS = half4(normalInput.tangentWS.xyz, sign);
#endif
#if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR)
    output.tangentWS = tangentWS;
#endif

#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(vertexInput.positionWS);
    half3 viewDirTS = GetViewDirectionTangentSpace(tangentWS, output.normalWS, viewDirWS);
    output.viewDirTS = viewDirTS;
#endif

    OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
#ifdef DYNAMICLIGHTMAP_ON
    output.dynamicLightmapUV = input.dynamicLightmapUV.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
#endif
    OUTPUT_SH4(vertexInput.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vertexInput.positionWS), output.vertexSH, output.probeOcclusion);
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);
#else
    output.fogFactor = fogFactor;
#endif

#if defined(REQUIRES_WORLD_SPACE_POS_INTERPOLATOR)
    output.positionWS = vertexInput.positionWS;
#endif

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(vertexInput);
#endif

    output.positionCS = vertexInput.positionCS;

    // Christmas snow: the rest position and normal when the mesh has them (skinned snow), else the mesh's own.
    // _SnowUseRest 0 (the snow-on-top copies): ignore uv4/uv5. A mesh without them doesn't read zeros there on every
    // GPU: the gate stones read their tangents back (2026-12-08), so the snow followed the UVs.
    bool rest = _SnowUseRest > 0.5 && dot(input.snowRestNormal.xyz, input.snowRestNormal.xyz) > 0.25;
    float3 pOS = rest ? input.snowRestPos : input.positionOS.xyz;
    float3 nOS = rest ? input.snowRestNormal.xyz : input.normalOS;
    bool frame = rest && input.snowRestNormal.w < 0.5;
    float objScale = (length(GetObjectToWorldMatrix()._m00_m10_m20) + length(GetObjectToWorldMatrix()._m01_m11_m21)
                    + length(GetObjectToWorldMatrix()._m02_m12_m22)) / 3.0;
    output.snowPos = pOS * (objScale * _SnowTiling);
    output.snowNormalOS = half4(nOS, frame ? 1.0 : 0.0);
    output.snowTangentRest = frame ? SnowRestTangent(normalize(nOS)) : float3(0, 0, 0);
    output.snowTangentWS = frame ? TransformObjectToWorldDir(input.tangentOS.xyz) : float3(0, 0, 0);

    return output;
}

// Used in Standard (Physically Based) shader
void LitPassFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(_PARALLAXMAP)
#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
#else
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, viewDirWS);
#endif
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    ApplySnow(input, surfaceData, inputData);
    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
