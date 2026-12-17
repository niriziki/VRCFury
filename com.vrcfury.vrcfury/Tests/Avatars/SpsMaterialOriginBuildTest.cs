using System.Linq;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VF.Component;
using VF.Model;
using VF.Model.StateAction;
using VF.Plugin;
using VF.Utils;
using VRC.SDK3.Avatars.Components;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) of a plug whose materials other NDMF plugins
    /// refer to by the original asset. SPS puts patched copies on the renderer, so the copies
    /// have to stay traceable to their originals, and a material that Modular Avatar puts on
    /// the plug without an animation has to end up patched as well.
    /// </summary>
    [Category("VRCFury")]
    public class SpsMaterialOriginBuildTest {
        private GameObject avatar;
        private Mesh plugMesh;
        private Material plugMat;
        private Material otherMat;
        private SkinnedMeshRenderer plugRenderer;

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            plugMesh = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(tmp);
            plugMat = new Material(Shader.Find("Standard")) { name = "PlugMaterial" };
            otherMat = new Material(Shader.Find("Standard")) { name = "OtherMaterial" };

            var plugObj = NewChild("TestPlug");
            plugObj.transform.localPosition = new Vector3(0, 1f, 0.2f);
            plugObj.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            plugRenderer = plugObj.AddComponent<SkinnedMeshRenderer>();
            plugRenderer.sharedMesh = plugMesh;
            plugRenderer.sharedMaterials = new[] { plugMat };
            plugObj.AddComponent<VRCFuryHapticPlug>();
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
            if (plugMesh != null) Object.DestroyImmediate(plugMesh, true);
            if (plugMat != null) Object.DestroyImmediate(plugMat, true);
            if (otherMat != null) Object.DestroyImmediate(otherMat, true);
        }

        private GameObject NewChild(string name) {
            var obj = new GameObject(name);
            obj.transform.SetParent(avatar.transform, false);
            return obj;
        }

        private BuildContext Build() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            var processorType = typeof(BuildContext).Assembly.GetType("nadena.dev.ndmf.AvatarProcessor");
            var process = processorType
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .First(m => {
                    var ps = m.GetParameters();
                    return m.Name == "ProcessAvatar" && ps.Length == 2
                        && ps[0].ParameterType == typeof(GameObject) && ps[1].ParameterType == typeof(BuildPhase);
                });
            BuildContext context = null;
            var errors = ErrorReport.CaptureErrors(
                () => context = (BuildContext)process.Invoke(null, new object[] { avatar, BuildPhase.Transforming }));
            Assert.That(errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error), Is.Empty,
                "the build reported an error");
            return context;
        }

        private static void AssertTracedTo(BuildContext context, Material copy, Material original) {
            Assert.That(copy, Is.Not.Null);
            Assert.That(copy, Is.Not.EqualTo(original), "the material was not replaced by an SPS copy");
            using (new ObjectRegistryScope(context.ObjectRegistry)) {
                Assert.That(ObjectRegistry.GetReference(copy), Is.SameAs(ObjectRegistry.GetReference(original)),
                    $"other NDMF plugins cannot tell that {copy.name} came from {original.name}");
            }
        }

        private static void AssertSpsPatched(Material mat) {
            Assert.That(mat, Is.Not.Null);
            Assert.That(mat.shader.name, Does.Contain("SPSPatched"), $"{mat.name} would not deform");
        }

        [Test]
        public void PlugMaterialIsTracedToTheMaterialItWasCopiedFrom() {
            var context = Build();

            AssertTracedTo(context, plugRenderer.sharedMaterials[0], plugMat);
        }

        [Test]
        public void MaterialCopiedOnAnotherRendererIsTracedToItsOriginal() {
            var otherRenderer = NewChild("OtherMesh").AddComponent<SkinnedMeshRenderer>();
            otherRenderer.sharedMesh = plugMesh;
            otherRenderer.sharedMaterials = new[] { otherMat };
            // A post-bake action changes the resting value of a material property, which
            // makes SPS put a changed copy of the material on that renderer.
            plugRenderer.GetComponent<VRCFuryHapticPlug>().postBakeActions = new State { actions = {
                new MaterialPropertyAction {
                    renderer2 = otherRenderer.gameObject,
                    propertyName = "_Glossiness",
                    propertyType = MaterialPropertyAction.Type.Float,
                    value = 0.9f,
                }
            } };

            var context = Build();

            var result = otherRenderer.sharedMaterials[0];
            Assert.That(result.GetFloat("_Glossiness"), Is.EqualTo(0.9f).Within(0.001f),
                "the post-bake action did not change the material");
            AssertTracedTo(context, result, otherMat);
        }

        [Test]
        public void MaterialSwappedInAndThenChangedIsTracedToTheSwappedInMaterial() {
            if (!BuildTargetUtils.IsDesktop()) Assert.Ignore("Requires desktop SPS baking");
            var otherRenderer = NewChild("OtherMesh").AddComponent<SkinnedMeshRenderer>();
            otherRenderer.sharedMesh = plugMesh;
            otherRenderer.sharedMaterials = new[] { plugMat };
            plugRenderer.GetComponent<VRCFuryHapticPlug>().postBakeActions = new State { actions = {
                new MaterialAction {
                    renderer = otherRenderer,
                    materialIndex = 0,
                    mat = otherMat,
                },
                new MaterialPropertyAction {
                    renderer2 = otherRenderer.gameObject,
                    propertyName = "_Glossiness",
                    propertyType = MaterialPropertyAction.Type.Float,
                    value = 0.9f,
                }
            } };

            var context = Build();

            var result = otherRenderer.sharedMaterials[0];
            Assert.That(result.GetFloat("_Glossiness"), Is.EqualTo(0.9f).Within(0.001f),
                "the post-bake action did not change the material");
            AssertTracedTo(context, result, otherMat);
        }

        [Test]
        public void MaterialSwappedInByAnAnimationIsTracedToItsOriginal() {
            var clip = new AnimationClip { name = "PlugMaterialSwap" };
            AnimationUtility.SetObjectReferenceCurve(
                clip,
                EditorCurveBinding.PPtrCurve("TestPlug", typeof(SkinnedMeshRenderer), "m_Materials.Array.data[0]"),
                new[] { new ObjectReferenceKeyframe { time = 0, value = otherMat } });
            var controller = new AnimatorController { name = "ExternalSwapController" };
            controller.AddLayer("Swap");
            controller.layers[0].stateMachine.AddState("Swap").motion = clip;
            var merge = NewChild("TestSwapMA").AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = controller;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;

            var context = Build();

            var fx = avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers
                .Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX)
                .Select(l => l.animatorController)
                .FirstOrDefault(c => c != null);
            Assert.That(fx, Is.Not.Null, "no FX controller after build");
            var builtClip = fx.animationClips.Where(c => c != null)
                .FirstOrDefault(c => c.name.Contains("PlugMaterialSwap"));
            Assert.That(builtClip, Is.Not.Null, "the swap clip is missing from the merged FX");
            var binding = AnimationUtility.GetObjectReferenceCurveBindings(builtClip)
                .First(b => b.propertyName == "m_Materials.Array.data[0]");
            var swapped = AnimationUtility.GetObjectReferenceCurve(builtClip, binding)[0].value as Material;
            AssertSpsPatched(swapped);
            AssertTracedTo(context, swapped, otherMat);
        }

        [Test]
        public void OnlyCopiesOfThisPlugsOwnMaterialsSkipPatching() {
            var shader = ShaderUtil.CreateShaderAsset(
                "Shader \"Hidden/SPSPatched/Test\" { Properties { _SPS_Bake (\"Bake\", 2D) = \"white\" {} } SubShader { Pass { } } }");
            var bake = new Texture2D(1, 1);
            var otherBake = new Texture2D(1, 1);
            var spsCopy = new Material(shader);
            spsCopy.SetTexture("_SPS_Bake", bake);
            var copiedByAnotherPlugin = Object.Instantiate(spsCopy);
            var bakedForAnotherPlug = new Material(shader);
            bakedForAnotherPlug.SetTexture("_SPS_Bake", otherBake);
            try {
                var configured = 0;
                var configureMaterial = SpsMaterialOriginService.Wrap((slotNum, mat) => {
                    configured++;
                    return mat == plugMat ? spsCopy : mat;
                });

                Assert.That(configureMaterial(0, plugMat), Is.SameAs(spsCopy));
                Assert.That(configured, Is.EqualTo(1));

                Assert.That(configureMaterial(0, copiedByAnotherPlugin), Is.SameAs(copiedByAnotherPlugin));
                Assert.That(configured, Is.EqualTo(1), "a copy of a material patched for this plug was patched again");

                configureMaterial(0, bakedForAnotherPlug);
                Assert.That(configured, Is.EqualTo(2),
                    "a material baked for something else was accepted as if it were this plug's");
            } finally {
                foreach (var obj in new Object[] { spsCopy, copiedByAnotherPlugin, bakedForAnotherPlug, bake, otherBake, shader }) {
                    Object.DestroyImmediate(obj);
                }
            }
        }

        [Test]
        public void MaterialSwapWithoutAConditionFindsThePlugAndStillDeforms() {
            var swap = NewChild("TestMaterialSwap").AddComponent<ModularAvatarMaterialSwap>();
            swap.Swaps.Add(new MatSwap { From = plugMat, To = otherMat });

            var context = Build();

            var result = plugRenderer.sharedMaterials[0];
            AssertSpsPatched(result);
            AssertTracedTo(context, result, otherMat);
        }

        [Test]
        public void MaterialSetterWithoutAConditionStillDeforms() {
            var setter = NewChild("TestMaterialSetter").AddComponent<ModularAvatarMaterialSetter>();
            setter.Objects.Add(new MaterialSwitchObject {
                Object = new AvatarObjectReference(plugRenderer.gameObject),
                Material = otherMat,
                MaterialIndex = 0,
            });

            var context = Build();

            var result = plugRenderer.sharedMaterials[0];
            AssertSpsPatched(result);
            AssertTracedTo(context, result, otherMat);
        }
    }
}
