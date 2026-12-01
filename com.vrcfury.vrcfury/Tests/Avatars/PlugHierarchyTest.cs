using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using VF.Builder.Haptics;
using VF.Component;
using VF.Utils;
using VRC.SDK3.Dynamics.Contact.Components;

namespace VF.Tests {
    /// <summary>
    /// A plug that Modular Avatar moves onto a bone of another mesh finds that mesh, and masks it
    /// to that bone, by where it ends up rather than where it sits when SPS runs.
    /// </summary>
    [Category("VRCFury")]
    public class PlugHierarchyTest {
        private GameObject avatar;
        private Transform boneA;
        private Transform boneB;
        private readonly List<Object> assets = new List<Object>();

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
            var hips = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            boneA = NewChild(hips, "BoneA", new Vector3(-0.3f, 0, 0));
            boneB = NewChild(hips, "BoneB", new Vector3(0.3f, 0, 0));
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
            foreach (var asset in assets) {
                if (asset != null) Object.DestroyImmediate(asset, true);
            }
            assets.Clear();
        }

        private static Transform NewChild(Transform parent, string name, Vector3 localPosition = default) {
            var obj = new GameObject(name).transform;
            obj.SetParent(parent, false);
            obj.localPosition = localPosition;
            return obj;
        }

        // Each bone gets a quad of 4 vertices in front of it (+Z), weighted only to that bone
        private SkinnedMeshRenderer AddSkinnedMesh(string name, params Transform[] bones) {
            var obj = NewChild(avatar.transform, name);
            var vertices = new List<Vector3>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();
            for (var i = 0; i < bones.Length; i++) {
                var center = obj.InverseTransformPoint(bones[i].position);
                var start = vertices.Count;
                foreach (var z in new[] { 0.05f, 0.15f }) {
                    foreach (var x in new[] { -0.02f, 0.02f }) {
                        vertices.Add(center + new Vector3(x, 0, z));
                        weights.Add(new BoneWeight { boneIndex0 = i, weight0 = 1 });
                    }
                }
                triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = vertices.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * obj.localToWorldMatrix).ToArray();
            mesh.RecalculateBounds();
            var mat = new Material(Shader.Find("Standard")) { name = name };
            assets.Add(mesh);
            assets.Add(mat);

            var renderer = obj.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.sharedMaterials = new[] { mat };
            return renderer;
        }

        private VRCFuryHapticPlug AddProxiedPlug(Transform target) {
            var obj = NewChild(avatar.transform, "TestPlug");
            obj.position = target.position;
            var plug = obj.gameObject.AddComponent<VRCFuryHapticPlug>();
            var proxy = obj.gameObject.AddComponent<ModularAvatarBoneProxy>();
            proxy.target = target;
            proxy.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose;
            return plug;
        }

        [Test]
        public void PlugMovedByBoneProxyFindsTheMeshOfItsTargetBone() {
            var body = AddSkinnedMesh("Body", boneA, boneB);
            var plug = AddProxiedPlug(boneB);

            Assert.That(PlugRendererFinder.GetAutoRenderer(plug.gameObject, true), Is.EqualTo(new[] { body }));
        }

        [Test]
        public void PlugMovedByBoneProxyMasksTheMeshToItsTargetBone() {
            var body = AddSkinnedMesh("Body", boneA, boneB);
            var plug = AddProxiedPlug(boneB);
            Assert.That(plug.useBoneMask, Is.True);

            Assert.That(PlugMaskGenerator.GetMask(body, plug), Is.EqualTo(new[] { 0f, 0, 0, 0, 1, 1, 1, 1 }));
        }

        [Test]
        public void PlugMovedByReplaceObjectFindsTheMeshOfTheReplacedBone() {
            var body = AddSkinnedMesh("Body", boneA, boneB);
            var obj = NewChild(avatar.transform, "TestPlug", boneB.position);
            obj.gameObject.AddComponent<VRCFuryHapticPlug>();
            obj.gameObject.AddComponent<ModularAvatarReplaceObject>().targetObject.Set(boneB.gameObject);

            Assert.That(PlugRendererFinder.GetAutoRenderer(obj.gameObject, true), Is.EqualTo(new[] { body }));
        }

        [Test]
        public void CircularBoneProxiesDoNotHang() {
            AddSkinnedMesh("Body", boneA, boneB);
            var plug = AddProxiedPlug(boneB);
            var other = NewChild(avatar.transform, "Other");
            plug.GetComponent<ModularAvatarBoneProxy>().target = other;
            other.gameObject.AddComponent<ModularAvatarBoneProxy>().target = plug.transform;

            Assert.That(PlugRendererFinder.GetAutoRenderer(plug.gameObject, true), Is.Empty);
        }

        [Test]
        public void PlugUnderMergedOutfitBoneFindsTheOutfitMesh() {
            var hips = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            AddSkinnedMesh("Body", hips);
            var ofArmature = NewChild(NewChild(avatar.transform, "Outfit"), "OF_Armature");
            var ofHips = NewChild(ofArmature, "OF_Hips", hips.localPosition);
            var ofTail = NewChild(ofHips, "OF_Tail", new Vector3(0, 0, -0.1f));
            var merge = ofArmature.gameObject.AddComponent<ModularAvatarMergeArmature>();
            merge.mergeTarget.Set(hips.parent.gameObject);
            merge.prefix = "OF_";
            merge.suffix = "";
            var outfit = AddSkinnedMesh("OutfitMesh", ofTail);
            var plug = NewChild(ofTail, "TestPlug");
            plug.gameObject.AddComponent<VRCFuryHapticPlug>();

            Assert.That(PlugRendererFinder.GetAutoRenderer(plug.gameObject, true), Is.EqualTo(new[] { outfit }));
        }

        [Test]
        public void PlugMovedByBoneProxyDeformsTheMeshOfItsTargetBone() {
            var body = AddSkinnedMesh("Body", boneA, boneB);
            AddProxiedPlug(boneB);

            BuildWithoutErrors();

            Assert.That(body.sharedMaterials[0].shader.name, Does.Contain("SPSPatched"), "the body would not deform");
        }

        [Test]
        public void PlugMovedOntoItsBoneFromElsewhereIsMeasuredAtTheBone() {
            AddSkinnedMesh("Body", boneA, boneB);
            var plug = AddProxiedPlug(boneB).transform;
            plug.GetComponent<ModularAvatarBoneProxy>().attachmentMode = BoneProxyAttachmentMode.AsChildAtRoot;
            plug.position = boneB.position + new Vector3(0, 0, -0.1f);

            BuildWithoutErrors();

            var length = plug.GetComponentsInChildren<VRCContactSender>(true).Single(sender => sender.name == "Length");
            Assert.That(length.radius, Is.EqualTo(0.15f).Within(0.001f));
        }

        [Test]
        public void PlugWhoseBonesAreMergedIntoAnArmatureIsNotMovedAhead() {
            var plug = AddProxiedPlug(boneB);
            plug.GetComponent<ModularAvatarBoneProxy>().attachmentMode = BoneProxyAttachmentMode.AsChildAtRoot;
            plug.transform.position = new Vector3(1, 2, 3);
            var hips = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            NewChild(plug.transform, "Armature").gameObject.AddComponent<ModularAvatarMergeArmature>()
                .mergeTarget.Set(hips.parent.gameObject);

            MaHierarchyResolver.AlignToBoneProxyTargets(avatar, new VFGameObject[] { plug.gameObject });

            Assert.That(plug.transform.position, Is.EqualTo(new Vector3(1, 2, 3)));
        }

        [Test]
        public void AligningAPlugMovesOnlyWhatItsBoneProxyWillMove() {
            var plug = AddProxiedPlug(boneB);
            plug.GetComponent<ModularAvatarBoneProxy>().attachmentMode = BoneProxyAttachmentMode.AsChildAtRoot;
            plug.transform.SetPositionAndRotation(new Vector3(1, 2, 3), Quaternion.Euler(0, 90, 0));
            var plugParent = plug.transform.parent;

            var kept = NewChild(plug.transform, "Kept", new Vector3(0, 0.5f, 0));
            var keptProxy = kept.gameObject.AddComponent<ModularAvatarBoneProxy>();
            keptProxy.target = boneA;
            keptProxy.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose;
            var keptPosition = kept.position;
            var keptRotation = kept.rotation;

            var loose = NewChild(plug.transform, "Loose", new Vector3(0.5f, 0, 0));
            loose.gameObject.AddComponent<ModularAvatarBoneProxy>().target = boneA;
            var loosePosition = loose.position;
            var looseRotation = loose.rotation;

            var unrelated = NewChild(avatar.transform, "Unrelated", new Vector3(5, 5, 5));
            unrelated.gameObject.AddComponent<ModularAvatarBoneProxy>().target = boneA;

            MaHierarchyResolver.AlignToBoneProxyTargets(avatar, new VFGameObject[] { plug.gameObject });

            Assert.That(plug.transform.parent, Is.EqualTo(plugParent));
            Assert.That(Vector3.Distance(plug.transform.position, boneB.position), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(plug.transform.rotation, boneB.rotation), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(kept.position, keptPosition), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(kept.rotation, keptRotation), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(loose.position, loosePosition), Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(loose.rotation, looseRotation), Is.LessThan(0.01f));
            Assert.That(unrelated.localPosition, Is.EqualTo(new Vector3(5, 5, 5)));
        }

        private void BuildWithoutErrors() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var processorType = typeof(BuildContext).Assembly.GetType("nadena.dev.ndmf.AvatarProcessor");
            var process = processorType
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .First(m => {
                    var ps = m.GetParameters();
                    return m.Name == "ProcessAvatar" && ps.Length == 2
                        && ps[0].ParameterType == typeof(GameObject) && ps[1].ParameterType == typeof(BuildPhase);
                });
            var errors = ErrorReport.CaptureErrors(
                () => process.Invoke(null, new object[] { avatar, BuildPhase.Transforming }));

            var bad = errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error).ToArray();
            Assert.That(bad, Is.Empty, "the build reported an error: "
                + string.Join("; ", bad.Select(e => e.TheError.ToMessage())));
        }
    }
}
