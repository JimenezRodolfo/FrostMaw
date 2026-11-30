using System;
using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const string RagdollShapeName = "RagdollShape";
        /// <summary>Explorer ragdoll bodies (first found per entry; missing bones are skipped).</summary>
        private static readonly string[][] ExplorerRagdollBones =
        {
            new[] { "Hips" }, new[] { "Spine01", "Spine02", "Spine" }, new[] { "Head" },
            new[] { "LeftArm" }, new[] { "LeftForeArm" }, new[] { "RightArm" }, new[] { "RightForeArm" },
            new[] { "LeftUpLeg" }, new[] { "LeftLeg" }, new[] { "RightUpLeg" }, new[] { "RightLeg" },
        };
        private static readonly string[] CreatureRagdollSkip = { "Foot", "Hand", "Jaw", "Fingers" };
        private static readonly string[] ChainPrefixes = { "Spine", "Neck", "Tail", "Trunk", "Seg", "Coil", "Body", "Front", "Back" };

        /// <summary>Bakes a ragdoll on the explorer rig and wires it to the animator driver.</summary>
        private static RagdollRig BuildExplorerRagdoll(GameObject model, Animator animator, GameBalanceSO balance)
        {
            Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
            CollectBones(model.transform, bones);
            List<Transform> chosen = new List<Transform>();
            foreach (string[] options in ExplorerRagdollBones)
                foreach (string option in options)
                    if (bones.TryGetValue(option, out Transform bone)) { chosen.Add(bone); break; }
            return BuildRagdoll(model, animator, balance, chosen, 70f);
        }

        /// <summary>Bakes a ragdoll on a generated creature rig: every structural bone (no feet, hands, jaw), thinned to
        /// at most <paramref name="maxBodies"/> by merging the shortest bones into their parents.</summary>
        private static RagdollRig BuildCreatureRagdoll(GameObject model, Animator animator, GameBalanceSO balance, int maxBodies)
        {
            HashSet<Transform> skinBones = SkinBones(model);
            List<Transform> chosen = new List<Transform>();
            foreach (Transform bone in skinBones)
            {
                bool skip = false;
                foreach (string suffix in CreatureRagdollSkip) if (bone.name.EndsWith(suffix, StringComparison.Ordinal)) skip = true;
                if (!skip) chosen.Add(bone);
            }
            Transform root = RootBone(chosen);
            while (chosen.Count > maxBodies)
            {
                Transform shortest = null; float best = float.MaxValue;
                foreach (Transform bone in chosen)
                {
                    if (bone == root) continue;
                    float length = SegmentOf(bone, skinBones, out _).magnitude;
                    if (length < best) { best = length; shortest = bone; }
                }
                chosen.Remove(shortest);
            }
            return BuildRagdoll(model, animator, balance, chosen, 0f);
        }

        private static HashSet<Transform> SkinBones(GameObject model)
        {
            HashSet<Transform> set = new HashSet<Transform>();
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (Transform bone in skin.bones) if (bone != null) set.Add(bone);
            return set;
        }

        private static Transform RootBone(List<Transform> bones)
        {
            foreach (Transform bone in bones)
            {
                bool hasAncestor = false;
                for (Transform p = bone.parent; p != null; p = p.parent) if (bones.Contains(p)) { hasAncestor = true; break; }
                if (!hasAncestor) return bone;
            }
            return bones[0];
        }

        /// <summary>World segment of a bone: to its farthest direct child bone, or continuing its parent's direction for leaves.</summary>
        private static Vector3 SegmentOf(Transform bone, HashSet<Transform> skinBones, out bool leaf)
        {
            Vector3 best = Vector3.zero;
            foreach (Transform child in bone)
            {
                if (!skinBones.Contains(child)) continue;
                Vector3 d = child.position - bone.position;
                if (d.sqrMagnitude > best.sqrMagnitude) best = d;
            }
            leaf = best.sqrMagnitude < 1e-6f;
            if (!leaf) return best;
            Vector3 up = bone.parent != null ? bone.position - bone.parent.position : Vector3.up * 0.2f;
            return up.sqrMagnitude > 1e-6f ? up * 0.6f : Vector3.up * 0.2f;
        }

        private static Transform BodyAncestor(Transform bone, HashSet<Transform> bodies)
        {
            for (Transform p = bone; p != null; p = p.parent) if (bodies.Contains(p)) return p;
            return null;
        }

        private static RagdollRig BuildRagdoll(GameObject model, Animator animator, GameBalanceSO balance, List<Transform> chosen, float totalMass)
        {
            RemoveRagdoll(model);
            if (chosen.Count == 0) return null;
            HashSet<Transform> skinBones = SkinBones(model);
            HashSet<Transform> bodySet = new HashSet<Transform>(chosen);
            Transform root = RootBone(chosen);
            chosen.Remove(root); chosen.Insert(0, root);
            // vertex clusters: each skinned vertex belongs to the body that owns its dominant bone
            Dictionary<Transform, List<Vector3>> clusters = new Dictionary<Transform, List<Vector3>>();
            foreach (Transform bone in chosen) clusters[bone] = new List<Vector3>();
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = skin.sharedMesh;
                if (mesh == null || !skin.gameObject.activeSelf) continue;
                Vector3[] vertices = mesh.vertices; BoneWeight[] weights = mesh.boneWeights; Matrix4x4[] binds = mesh.bindposes; Transform[] bones = skin.bones;
                if (weights.Length != vertices.Length) continue;
                for (int v = 0; v < vertices.Length; v++)
                {
                    int index = weights[v].boneIndex0;
                    if (index < 0 || index >= bones.Length || bones[index] == null) continue;
                    Transform owner = BodyAncestor(bones[index], bodySet);
                    if (owner == null) owner = root;
                    clusters[owner].Add(bones[index].localToWorldMatrix.MultiplyPoint3x4(binds[index].MultiplyPoint3x4(vertices[v])));
                }
            }
            List<Rigidbody> bodies = new List<Rigidbody>(); List<Collider> colliders = new List<Collider>(); List<float> volumes = new List<float>();
            foreach (Transform bone in chosen)
            {
                Vector3 segment = SegmentOf(bone, skinBones, out _);
                Vector3 axis = segment.normalized; float length = segment.magnitude;
                List<Vector3> points = clusters[bone];
                float lo = 0f, hi = length, radius = Mathf.Max(0.04f, length * 0.25f);
                if (points.Count >= 8)
                {
                    float[] along = new float[points.Count], across = new float[points.Count];
                    for (int i = 0; i < points.Count; i++)
                    {
                        Vector3 rel = points[i] - bone.position; along[i] = Vector3.Dot(rel, axis);
                        across[i] = (rel - axis * along[i]).magnitude;
                    }
                    Array.Sort(along); Array.Sort(across);
                    lo = Mathf.Min(0f, along[(int)(along.Length * 0.05f)]); hi = Mathf.Max(length * 0.5f, along[(int)(along.Length * 0.95f)]);
                    radius = Mathf.Clamp(across[(int)(across.Length * 0.6f)], 0.03f, Mathf.Max(0.05f, (hi - lo) * 0.5f));
                }
                GameObject shape = new GameObject(RagdollShapeName);
                shape.layer = Constants.RagdollLayer;
                shape.transform.SetParent(bone, false);
                shape.transform.position = bone.position + axis * ((lo + hi) * 0.5f);
                shape.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis);
                CapsuleCollider capsule = shape.AddComponent<CapsuleCollider>();
                capsule.direction = 1; capsule.radius = radius / Mathf.Max(1e-4f, shape.transform.lossyScale.x);
                capsule.height = Mathf.Max(hi - lo, radius * 2f) / Mathf.Max(1e-4f, shape.transform.lossyScale.y);
                capsule.enabled = false;
                bone.gameObject.layer = Constants.RagdollLayer;
                Rigidbody body = bone.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true; body.detectCollisions = false; body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.solverIterations = 12; body.solverVelocityIterations = 4; body.maxDepenetrationVelocity = 3f;
                bodies.Add(body); colliders.Add(capsule);
                volumes.Add(Mathf.PI * radius * radius * Mathf.Max(hi - lo, radius * 2f));
            }
            float total = 0f; foreach (float v in volumes) total += v;
            float mass = totalMass > 0f ? totalMass : Mathf.Max(5f, total * balance.RagdollDensity);
            float[] share = new float[volumes.Count]; float mean = 1f / volumes.Count;
            for (int i = 0; i < volumes.Count; i++) share[i] = Mathf.Clamp(volumes[i] / Mathf.Max(1e-6f, total), mean * 0.25f, mean * 4f); // keep neighbour mass ratios solvable
            float shareSum = 0f; foreach (float s in share) shareSum += s;
            for (int i = 0; i < bodies.Count; i++) bodies[i].mass = mass * share[i] / shareSum;
            for (int i = 1; i < chosen.Count; i++)
            {
                Transform parent = BodyAncestor(chosen[i].parent, bodySet);
                if (parent == null) parent = root;
                CharacterJoint joint = chosen[i].gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = parent.GetComponent<Rigidbody>();
                Vector3 axis = SegmentOf(chosen[i], skinBones, out _).normalized;
                joint.axis = chosen[i].InverseTransformDirection(axis);
                joint.swingAxis = chosen[i].InverseTransformDirection(Vector3.Cross(axis, Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up).normalized);
                bool chain = false;
                foreach (string prefix in ChainPrefixes) if (chosen[i].name.StartsWith(prefix, StringComparison.Ordinal)) chain = true;
                float swing = chain ? balance.RagdollChainLimit : balance.RagdollSwingLimit;
                joint.lowTwistLimit = new SoftJointLimit { limit = -balance.RagdollTwistLimit };
                joint.highTwistLimit = new SoftJointLimit { limit = balance.RagdollTwistLimit };
                joint.swing1Limit = new SoftJointLimit { limit = swing };
                joint.swing2Limit = new SoftJointLimit { limit = swing };
                joint.enableProjection = true; joint.enablePreprocessing = false;
            }
            RagdollRig rig = model.AddComponent<RagdollRig>();
            rig.Configure(animator, bodies.ToArray(), colliders.ToArray(), balance);
            return rig;
        }

        /// <summary>Removes a previously baked ragdoll so rebuilding is idempotent.</summary>
        private static void RemoveRagdoll(GameObject model)
        {
            foreach (CharacterJoint joint in model.GetComponentsInChildren<CharacterJoint>(true))
                if (joint.gameObject.layer == Constants.RagdollLayer) Object.DestroyImmediate(joint);
            foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true))
                if (body.gameObject.layer == Constants.RagdollLayer) Object.DestroyImmediate(body);
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == RagdollShapeName) Object.DestroyImmediate(t.gameObject);
            RagdollRig old = model.GetComponent<RagdollRig>();
            if (old != null) Object.DestroyImmediate(old);
        }
    }
}
