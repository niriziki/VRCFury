using System.Linq;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.preview;
using NUnit.Framework;
using UnityEngine;
using VF.Component;
using VF.Model.Feature;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Tests {
    /// <summary>
    /// The synced bits NDMF's parameter introspection reports for SPS components before the build
    /// must match what the build actually adds to the expression parameters. Each case also pins
    /// the expected count, so the estimate and the build cannot drift together unnoticed.
    /// </summary>
    [Category("VRCFury")]
    public class SpsParameterProviderTest {
        private GameObject avatar;
        private Mesh plugMesh;
        private Material plugMat;
        private float nextZ;

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            plugMesh = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(tmp);
            plugMat = new Material(Shader.Find("Standard"));
            nextZ = 0.1f;
            // The NDMF build emits benign Unity-internal [Assert] logs; the outcome is checked through
            // the build report and the parameters instead.
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
            if (plugMesh != null) Object.DestroyImmediate(plugMesh, true);
            if (plugMat != null) Object.DestroyImmediate(plugMat, true);
        }

        private GameObject NewChild(string name, Transform parent = null) {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent != null ? parent : avatar.transform, false);
            obj.transform.localPosition = new Vector3(0, 1f, nextZ);
            nextZ += 0.1f;
            return obj;
        }

        private VRCFuryHapticSocket AddSocket(string name = "Socket", Transform parent = null) {
            return NewChild(name, parent).AddComponent<VRCFuryHapticSocket>();
        }

        private VRCFuryHapticPlug AddPlug(string name = "Plug", Transform parent = null) {
            var obj = NewChild(name, parent);
            obj.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            var smr = obj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = plugMesh;
            smr.sharedMaterials = new[] { plugMat };
            return obj.AddComponent<VRCFuryHapticPlug>();
        }

        private void AssertEstimateMatchesBuild(int expectedBits, params string[] visible) {
            var provided = nadena.dev.ndmf.ParameterInfo.ForPreview(ComputeContext.NullContext)
                .GetParametersForObject(avatar)
                .ToList();
            var estimated = provided.Sum(p => p.BitUsage);
            var fromSps = provided.Where(p => p.Source is VRCFuryHapticSocket || p.Source is VRCFuryHapticPlug).ToList();
            // Placeholder names must never be offered where a user picks a parameter.
            Assert.That(fromSps.Where(p => !p.IsHidden).Select(p => p.EffectiveName), Is.EquivalentTo(visible),
                "SPS placeholder parameters must be hidden");
            // Modular Avatar's usage window groups the bits by plugin.
            Assert.That(fromSps.Where(p => p.Plugin != VF.Plugin.SpsNdmfPlugin.Instance).Select(p => p.EffectiveName),
                Is.Empty, "SPS parameters must be attributed to SPSNDMF");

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
            Assert.That(errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error), Is.Empty,
                "the build reported an error");

            // With no expression parameters on the descriptor, the build starts from VRChat's
            // defaults (VRCEmote, VRCFaceBlendH/V), which no component supplies.
            var synced = (avatar.GetComponent<VRCAvatarDescriptor>().expressionParameters?.parameters
                    ?? new VRCExpressionParameters.Parameter[0])
                .Where(p => p.networkSynced && !p.name.StartsWith("VRC"))
                .ToArray();
            var builtBits = synced.Sum(p => p.valueType == VRCExpressionParameters.ValueType.Bool ? 1 : 8);
            var dump = "built synced parameters: " + string.Join(", ", synced.Select(p => $"{p.name}:{p.valueType}"));

            Assert.That(builtBits, Is.EqualTo(expectedBits), dump);
            Assert.That(estimated, Is.EqualTo(builtBits), dump);
        }

        [Test]
        public void NoSpsComponents() {
            AssertEstimateMatchesBuild(0);
        }

        private void AddSpsOptions(SpsOptions options) {
            NewChild("Options").AddComponent<VF.Model.VRCFury>().content = options;
        }

        // Its own toggle, plus Legacy Support for the avatar.
        [Test]
        public void DefaultSocket() {
            AddSocket();
            AssertEstimateMatchesBuild(2);
        }

        // Legacy Support exists for any socket, with or without a menu item.
        [Test]
        public void SocketWithoutMenuItem() {
            AddSocket().addMenuItem = false;
            AssertEstimateMatchesBuild(1);
        }

        // Each socket keeps its own toggle; the avatar-wide one is only counted once.
        [Test]
        public void SocketsSharingAName() {
            AddSocket("Socket").name = "Same";
            AddSocket("Socket").name = "Same";
            AssertEstimateMatchesBuild(3);
        }

        [Test]
        public void SocketsSharingAnOscId() {
            AddSocket("SocketA").oscId = "Same";
            AddSocket("SocketB").oscId = "Same";
            AssertEstimateMatchesBuild(3);
        }

        [Test]
        public void SocketWithoutLegacyPlugSupport() {
            AddSpsOptions(new SpsOptions { legacyModeAvailable = false });
            AddSocket();
            AssertEstimateMatchesBuild(1);
        }

        [Test]
        public void DefaultPlug() {
            AddPlug();
            AssertEstimateMatchesBuild(0);
        }

        [Test]
        public void PlugWithoutSps() {
            AddPlug().enableSps = false;
            AssertEstimateMatchesBuild(0);
        }

        // The DPS tip light sits behind Legacy Support, so a plug alone brings the toggle in.
        [Test]
        public void PlugWithDpsTipLight() {
            AddSpsOptions(new SpsOptions { addDpsTipLight = true });
            AddPlug();
            AssertEstimateMatchesBuild(1);
        }

        [Test]
        public void DpsTipLightWithoutLegacySocketSupport() {
            AddSpsOptions(new SpsOptions { addDpsTipLight = true, legacySocketCompatibility = false });
            AddPlug();
            AssertEstimateMatchesBuild(0);
        }

        // The tip light keeps Legacy Support alive when sockets no longer need it.
        [Test]
        public void DpsTipLightWithoutLegacyPlugSupport() {
            AddSpsOptions(new SpsOptions { addDpsTipLight = true, legacyModeAvailable = false });
            AddSocket();
            AddPlug();
            AssertEstimateMatchesBuild(2);
        }

        // The user's own parameters stay separate, whatever they are called.
        [Test]
        public void UserParametersWithSpsLikeNames() {
            var maParams = NewChild("UserParams").AddComponent<ModularAvatarParameters>();
            foreach (var name in new[] { "Legacy", "SPS/Legacy", "Socket" }) {
                maParams.parameters.Add(new ParameterConfig {
                    nameOrPrefix = name,
                    syncType = ParameterSyncType.Bool
                });
            }
            AddSocket();
            AssertEstimateMatchesBuild(5);
        }

        // A global parameter keeps its name, so the user's declaration of it is the same parameter.
        [Test]
        public void SocketWithGlobalParameterDeclaredByTheUser() {
            AddSocket().menuGlobalParameter = "SharedSocket";
            NewChild("UserParams").AddComponent<ModularAvatarParameters>().parameters.Add(new ParameterConfig {
                nameOrPrefix = "SharedSocket",
                syncType = ParameterSyncType.Bool
            });
            AssertEstimateMatchesBuild(2, "SharedSocket");
        }

        [Test]
        public void PlugsShareLegacySupport() {
            AddSpsOptions(new SpsOptions { addDpsTipLight = true });
            AddPlug("PlugA");
            AddPlug("PlugB");
            AssertEstimateMatchesBuild(1);
        }

        [Test]
        public void SocketsAndPlugs() {
            AddSocket("SocketA");
            AddSocket("SocketB");
            AddSocket("SocketNoMenu").addMenuItem = false;
            AddPlug("PlugA");
            AddPlug("PlugB");
            AssertEstimateMatchesBuild(3);
        }

        [Test]
        public void ComponentsOnInactiveObjects() {
            AddSocket().gameObject.SetActive(false);
            AddPlug().gameObject.SetActive(false);
            AssertEstimateMatchesBuild(2);
        }

        [Test]
        public void ComponentsUnderEditorOnly() {
            var editorOnly = NewChild("EditorOnly");
            editorOnly.tag = "EditorOnly";
            AddSocket(parent: editorOnly.transform);
            AddPlug(parent: editorOnly.transform);
            AddSocket();
            AssertEstimateMatchesBuild(2);
        }

        [Test]
        public void NestedComponents() {
            var socket = AddSocket("Outer");
            AddSocket("Inner", socket.transform);
            AddPlug("Plug", socket.transform);
            AssertEstimateMatchesBuild(3);
        }

        // A legacy marker on the avatar adds no synced parameter.
        [Test]
        public void LegacyMarkerNextToASocket() {
            AddSocket();
            NewChild("OGB_Marker_Hole", NewChild("LegacyHole").transform);
            AssertEstimateMatchesBuild(2);
        }

        [Test]
        public void WithSpsOptions() {
            AddSpsOptions(new SpsOptions {
                saveSockets = true,
                legacyModeEnabledOnAvatarLoad = false
            });
            AddSocket();
            AssertEstimateMatchesBuild(2);
        }

        [Test]
        public void WithSpsMenus() {
            NewChild("SPS").AddComponent<VRCFurySpsMenus>();
            AddSocket();
            AddPlug();
            AssertEstimateMatchesBuild(2);
        }

        // SPS Menus only says where the menu goes; the settings stay with SPS Options.
        [Test]
        public void WithSpsMenusAndSpsOptions() {
            NewChild("SPS").AddComponent<VRCFurySpsMenus>();
            AddSpsOptions(new SpsOptions { legacyModeAvailable = false });
            AddSocket();
            AssertEstimateMatchesBuild(1);
        }

        // SPS-NDMF only runs the SPS part of the build, so other VRCFury features add nothing.
        [Test]
        public void WithNonSpsVrcFuryFeature() {
            NewChild("Toggle").AddComponent<VF.Model.VRCFury>().content = new Toggle { name = "Test" };
            AddSocket();
            AssertEstimateMatchesBuild(2);
        }
    }
}
