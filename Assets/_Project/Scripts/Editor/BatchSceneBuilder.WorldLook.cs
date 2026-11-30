using System;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyss.EditorTools
{
    /// <summary>The Batch 7 world's look: colour grading per layer (exposure, contrast, saturation, white balance, vignette),
    /// sky rim light, height fog, screen-space sun shafts and plants that part around the explorer.</summary>
    public static partial class BatchSceneBuilder
    {
        private const string WorldVolumePath = Constants.ProjectRoot + "/ScriptableObjects/Balance/WorldV2Volume.asset";
        private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";

        /// <summary>Per-layer grading and light: what makes each layer feel like its own place.</summary>
        private static void GradeLooks(AbyssAtmosphere.Profile[] profiles)
        {
            //                 rim   hFog    reach  EV    contrast sat  temp   vignette shafts
            Grade(ref profiles[0], 0.35f, 0.0022f, 220f, 0.05f, 12f, 12f, -4f, 0.18f, 0.6f);  // the village: crisp cold light pouring over the rim
            Grade(ref profiles[1], 0.4f, 0.003f, 170f, 0f, 14f, 10f, -8f, 0.2f, 0.5f); // the gorge: shafts down into the snow
            Grade(ref profiles[2], 0.45f, 0.009f, 120f, 0.25f, 12f, 18f, 4f, 0.22f, 0.2f);  // the jungle: wet, green, heavy
            Grade(ref profiles[3], 0.3f, 0.003f, 150f, 0.05f, 14f, 10f, 16f, 0.22f, 0.3f);  // the basin: warm dusty haze
            Grade(ref profiles[4], 0.6f, 0.006f, 120f, 0.2f, 16f, 18f, -14f, 0.28f, 0f);    // the crystals: cold and vivid
            Grade(ref profiles[5], 0.3f, 0.0016f, 150f, 0.12f, 14f, 22f, 9f, 0.18f, 0.35f);  // the garden: warm, saturated, luminous
            Grade(ref profiles[6], 0.8f, 0.01f, 100f, 0.25f, 18f, -12f, -16f, 0.36f, 0f);  // the dark pulse: shapes only by their rims
        }

        private static void Grade(ref AbyssAtmosphere.Profile p, float rim, float heightFog, float reach, float exposure, float contrast, float saturation, float temperature, float vignette, float shafts)
        {
            p.rim = rim; p.heightFog = heightFog; p.heightReach = reach; p.exposure = exposure; p.contrast = contrast;
            p.saturation = saturation; p.temperature = temperature; p.vignette = vignette; p.shafts = shafts;
        }

        /// <summary>Light per layer: warm sun and cool shadows over the open layers (the sky and its clouds drawn above them),
        /// beams of volumetric light where trees catch the sun, petals in the Garden.</summary>
        private static void LightLooks(AbyssAtmosphere.Profile[] profiles)
        {
            // village and gorge: golden sun, blue shadows, an open sky
            profiles[0].sky = 1f; profiles[0].skyZenith = new Color(0.32f, 0.52f, 0.86f); profiles[0].volumetric = 1f; profiles[0].bloom = 0.35f;
            profiles[0].sunColor = new Color(1f, 0.9f, 0.74f); profiles[0].sunIntensity = 1.4f; profiles[0].fogColor = new Color(0.74f, 0.83f, 0.94f);
            profiles[0].ambientSky = new Color(0.52f, 0.66f, 0.9f); profiles[0].ambientEquator = new Color(0.56f, 0.6f, 0.68f); profiles[0].ambientGround = new Color(0.32f, 0.3f, 0.32f);
            profiles[1].sky = 1f; profiles[1].skyZenith = new Color(0.36f, 0.55f, 0.86f); profiles[1].volumetric = 0.9f; profiles[1].bloom = 0.3f;
            profiles[1].sunColor = new Color(1f, 0.92f, 0.8f); profiles[1].sunIntensity = 1.25f;
            profiles[1].ambientSky = new Color(0.5f, 0.62f, 0.86f);
            profiles[2].volumetric = 0.35f; profiles[3].volumetric = 0.25f;
            // the Garden: a soft, luminous spring that wants you to stay
            // aerial perspective instead of a wall of haze: near groves stay crisp and saturated, the far ones melt into lilac-blue
            profiles[5].fogColor = new Color(0.8f, 0.79f, 0.93f); profiles[5].fogFar = 560f; profiles[5].fogFarBottom = 460f; profiles[5].fogNear = 70f; profiles[5].mist = 0.18f;
            profiles[5].ambientSky = new Color(0.78f, 0.8f, 0.98f); profiles[5].ambientEquator = new Color(0.74f, 0.7f, 0.74f); profiles[5].ambientGround = new Color(0.42f, 0.46f, 0.3f);
            profiles[5].sunColor = new Color(1f, 0.86f, 0.68f); profiles[5].sunIntensity = 1.35f; profiles[5].volumetric = 0.4f; profiles[5].petals = 1f; profiles[5].bloom = 0.35f;
            profiles[5].heightFog = 0.0016f; profiles[5].shafts = 0.3f;
            for (int i = 0; i < profiles.Length; i++) if (profiles[i].skyZenith.maxColorComponent <= 0f) profiles[i].skyZenith = profiles[i].fogColor;
        }

        /// <summary>The gameplay camera renders post-processing (a script-built camera starts with it off) with SMAA.</summary>
        private static void ConfigureCameraLook(Camera view)
        {
            UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            data.requiresDepthOption = CameraOverrideOption.On;
            data.renderShadows = true;
            data.stopNaN = true; // a single NaN pixel must never bloom across the whole screen
            EditorUtility.SetDirty(data);
        }

        /// <summary>Procedural polish on the explorer (Animation Rigging): feet planted on uneven ground, pelvis that reaches the
        /// lower foot, the head following the camera. Also a camera that never sees through walls: a short near plane and a
        /// collision probe wider than it.</summary>
        private static void BuildAnimationFeel(Transform player, Camera view, GameBalanceSO balance)
        {
            view.nearClipPlane = 0.12f;
            foreach (Unity.Cinemachine.CinemachineCamera vcam in player.root.GetComponentsInChildren<Unity.Cinemachine.CinemachineCamera>(true))
            {
                Unity.Cinemachine.LensSettings lens = vcam.Lens; lens.NearClipPlane = 0.12f; vcam.Lens = lens;
                EditorUtility.SetDirty(vcam);
            }
            SerializedObject tuning = new SerializedObject(balance);
            tuning.FindProperty("cameraRadius").floatValue = 0.35f; // wider than the near plane: walls never fall inside it
            tuning.ApplyModifiedPropertiesWithoutUndo();

            PlayerAnimatorDriver driver = player.GetComponentInChildren<PlayerAnimatorDriver>(true);
            Animator animator = driver != null ? new SerializedObject(driver).FindProperty("animator").objectReferenceValue as Animator : null;
            if (animator == null) { Debug.LogWarning("Abyss: no explorer animator, foot planting skipped."); return; }
            Transform body = animator.transform;
            Transform leftUp = FindDeep(body, "LeftUpLeg"), leftLow = FindDeep(body, "LeftLeg"), leftFoot = FindDeep(body, "LeftFoot");
            Transform rightUp = FindDeep(body, "RightUpLeg"), rightLow = FindDeep(body, "RightLeg"), rightFoot = FindDeep(body, "RightFoot"), head = FindDeep(body, "Head");
            if (leftUp == null || leftLow == null || leftFoot == null || rightUp == null || rightLow == null || rightFoot == null || head == null)
            {
                Debug.LogWarning("Abyss: explorer bones not found, foot planting skipped.");
                return;
            }
            Transform old = body.Find("ProceduralRig");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            GameObject rigObject = new GameObject("ProceduralRig"); rigObject.transform.SetParent(body, false);
            UnityEngine.Animations.Rigging.Rig rig = rigObject.AddComponent<UnityEngine.Animations.Rigging.Rig>();
            Transform Child(string name, Vector3 at) { Transform t = new GameObject(name).transform; t.SetParent(rigObject.transform, false); t.position = at; return t; }
            UnityEngine.Animations.Rigging.TwoBoneIKConstraint Leg(string name, Transform up, Transform low, Transform foot, out Transform target, out Transform hint)
            {
                target = Child(name + "Target", foot.position); target.rotation = foot.rotation;
                hint = Child(name + "Hint", low.position + body.forward * 0.6f);
                GameObject holder = new GameObject(name + "IK"); holder.transform.SetParent(rigObject.transform, false);
                UnityEngine.Animations.Rigging.TwoBoneIKConstraint ik = holder.AddComponent<UnityEngine.Animations.Rigging.TwoBoneIKConstraint>();
                ik.data.root = up; ik.data.mid = low; ik.data.tip = foot; ik.data.target = target; ik.data.hint = hint;
                ik.data.targetPositionWeight = 1f; ik.data.targetRotationWeight = 0f; ik.data.hintWeight = 1f;
                ik.weight = 0f;
                return ik;
            }
            UnityEngine.Animations.Rigging.TwoBoneIKConstraint left = Leg("LeftFoot", leftUp, leftLow, leftFoot, out Transform leftTarget, out Transform leftHint);
            UnityEngine.Animations.Rigging.TwoBoneIKConstraint right = Leg("RightFoot", rightUp, rightLow, rightFoot, out Transform rightTarget, out Transform rightHint);
            Transform lookTarget = Child("LookTarget", head.position + body.forward * 12f);
            GameObject lookHolder = new GameObject("HeadLook"); lookHolder.transform.SetParent(rigObject.transform, false);
            UnityEngine.Animations.Rigging.MultiAimConstraint look = lookHolder.AddComponent<UnityEngine.Animations.Rigging.MultiAimConstraint>();
            look.data.constrainedObject = head;
            UnityEngine.Animations.Rigging.WeightedTransformArray sources = new UnityEngine.Animations.Rigging.WeightedTransformArray(1);
            sources[0] = new UnityEngine.Animations.Rigging.WeightedTransform(lookTarget, 1f);
            look.data.sourceObjects = sources;
            look.data.aimAxis = NearestAxis(head.InverseTransformDirection(body.forward)); // the rig's own head axes, read from the bind pose
            look.data.upAxis = NearestAxis(head.InverseTransformDirection(body.up));
            look.data.limits = new Vector2(-45f, 45f);
            look.data.constrainedXAxis = true; look.data.constrainedYAxis = true; look.data.constrainedZAxis = true;
            look.weight = 0f;
            UnityEngine.Animations.Rigging.RigBuilder builder = body.GetComponent<UnityEngine.Animations.Rigging.RigBuilder>();
            if (builder == null) builder = body.gameObject.AddComponent<UnityEngine.Animations.Rigging.RigBuilder>();
            builder.layers.Clear(); builder.layers.Add(new UnityEngine.Animations.Rigging.RigLayer(rig, true));
            FootPlanting planting = player.GetComponent<FootPlanting>();
            if (planting == null) planting = player.gameObject.AddComponent<FootPlanting>();
            planting.Configure(player.GetComponent<ThirdPersonClimbController>(), balance, left, right, leftTarget, rightTarget, leftHint, rightHint, look, lookTarget, view.transform, body);
            driver.ConfigureFootPlanting(planting);
            EditorUtility.SetDirty(driver); EditorUtility.SetDirty(planting);
        }

        private static UnityEngine.Animations.Rigging.MultiAimConstraintData.Axis NearestAxis(Vector3 local)
        {
            Vector3 a = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
            if (a.x >= a.y && a.x >= a.z) return local.x >= 0f ? UnityEngine.Animations.Rigging.MultiAimConstraintData.Axis.X : UnityEngine.Animations.Rigging.MultiAimConstraintData.Axis.X_NEG;
            if (a.y >= a.z) return local.y >= 0f ? UnityEngine.Animations.Rigging.MultiAimConstraintData.Axis.Y : UnityEngine.Animations.Rigging.MultiAimConstraintData.Axis.Y_NEG;
            return local.z >= 0f ? UnityEngine.Animations.Rigging.MultiAimConstraintData.Axis.Z : UnityEngine.Animations.Rigging.MultiAimConstraintData.Axis.Z_NEG;
        }

        /// <summary>Sun shadows long enough for the forests and the pine shafts (PC pipeline).</summary>
        private static void EnsureShadowQuality()
        {
            UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (asset == null) return;
            asset.shadowDistance = 90f;
            asset.mainLightShadowmapResolution = 4096;
            EditorUtility.SetDirty(asset);
        }

        /// <summary>Adds the volumetric sunlight to the PC renderer.</summary>
        /// <summary>Screen-space ambient occlusion tuned to the world's scale: soft contact shade where props meet the ground
        /// and in folds of rock (the stylized depth of Far Far West or Satisfactory).</summary>
        private static void EnsureAmbientOcclusion()
        {
            ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PcRendererPath);
            if (data == null) return;
            ScriptableRendererFeature ssao = data.rendererFeatures.Find(f => f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion");
            if (ssao == null) return;
            SerializedObject s = new SerializedObject(ssao);
            void Set(string path, float value) { SerializedProperty p = s.FindProperty(path); if (p != null) p.floatValue = value; }
            Set("m_Settings.Intensity", 1.1f); Set("m_Settings.Radius", 0.9f); Set("m_Settings.DirectLightingStrength", 0.35f);
            s.ApplyModifiedPropertiesWithoutUndo();
            ssao.SetActive(true);
            EditorUtility.SetDirty(ssao); EditorUtility.SetDirty(data);
        }

        private static void EnsureVolumetricFeature()
        {
            Shader shader = Shader.Find("Hidden/Abyss/VolumetricLight");
            if (shader == null) throw new InvalidOperationException("Missing shader Hidden/Abyss/VolumetricLight");
            ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PcRendererPath);
            if (data == null) return;
            VolumetricLightFeature feature = data.rendererFeatures.Find(f => f is VolumetricLightFeature) as VolumetricLightFeature;
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<VolumetricLightFeature>(); feature.name = "VolumetricLight";
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
                SerializedObject s = new SerializedObject(data);
                SerializedProperty list = s.FindProperty("m_RendererFeatures"), map = s.FindProperty("m_RendererFeatureMap");
                list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                s.ApplyModifiedPropertiesWithoutUndo();
            }
            feature.Configure(shader);
            feature.ConfigureAir(60f, 0.0022f, 0.42f); // thin air: beams, not a white veil
            EditorUtility.SetDirty(feature); EditorUtility.SetDirty(data);
            data.SetDirty();
        }

        /// <summary>The world's own post-processing profile: bloom, neutral tonemapping, grading, white balance, vignette.</summary>
        private static VolumeProfile EnsureWorldVolume(GameBalanceSO balance)
        {
            VolumeProfile profile = SOGenerators.EnsureAsset<VolumeProfile>(WorldVolumePath);
            T Ensure<T>() where T : VolumeComponent
            {
                if (profile.TryGet(out T component)) return component;
                component = profile.Add<T>(false);
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }
            Bloom bloom = Ensure<Bloom>(); bloom.intensity.Override(balance.BiomeBloomIntensity); bloom.threshold.Override(1.1f); bloom.scatter.Override(0.7f); // HDR: only the sun, crystals and glows bloom
            Tonemapping tone = Ensure<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES); // filmic roll-off and depth
            ScreenSpaceLensFlare flare = Ensure<ScreenSpaceLensFlare>(); flare.intensity.Override(0.55f); // a soft glare off the sun and bright glows
            ColorAdjustments grading = Ensure<ColorAdjustments>(); grading.postExposure.Override(0f); grading.contrast.Override(10f); grading.saturation.Override(8f);
            WhiteBalance white = Ensure<WhiteBalance>(); white.temperature.Override(0f);
            Vignette vignette = Ensure<Vignette>(); vignette.intensity.Override(0.2f); vignette.smoothness.Override(0.45f); vignette.color.Override(Color.black);
            foreach (VolumeComponent c in profile.components) EditorUtility.SetDirty(c);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>Adds the screen-space sun shafts to the PC renderer (mobile keeps the cheaper look).</summary>
        private static void EnsureSunShaftsFeature()
        {
            Shader shader = Shader.Find("Hidden/Abyss/SunShafts");
            if (shader == null) throw new InvalidOperationException("Missing shader Hidden/Abyss/SunShafts");
            ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PcRendererPath);
            if (data == null) return;
            SunShaftsFeature feature = data.rendererFeatures.Find(f => f is SunShaftsFeature) as SunShaftsFeature;
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<SunShaftsFeature>(); feature.name = "SunShafts";
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
                SerializedObject s = new SerializedObject(data);
                SerializedProperty list = s.FindProperty("m_RendererFeatures"), map = s.FindProperty("m_RendererFeatureMap");
                list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                s.ApplyModifiedPropertiesWithoutUndo();
            }
            feature.Configure(shader);
            EditorUtility.SetDirty(feature); EditorUtility.SetDirty(data);
            data.SetDirty();
        }

        /// <summary>Grass, ferns and flowers part around the explorer.</summary>
        private static void WireFoliage(GameObject generated, Transform player, GameBalanceSO balance)
        {
            AbyssFoliageInteraction foliage = generated.GetComponent<AbyssFoliageInteraction>();
            if (foliage == null) foliage = generated.AddComponent<AbyssFoliageInteraction>();
            foliage.Configure(player, balance);
        }

        /// <summary>The second tone of a terrain's cover: shadowed blue drifts in snow, sun-dried patches in grass and sand.</summary>
        private static Color CoverVariation(Color top)
        {
            if (top.grayscale > 0.8f) return new Color(top.r * 0.84f, top.g * 0.9f, top.b * 1f, 1f);
            return new Color(Mathf.Min(1f, top.r * 1.35f), Mathf.Min(1f, top.g * 1.1f), top.b * 0.72f, 1f);
        }
    }
}
