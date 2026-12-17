using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Nrzk.ContactsPlayModeFixes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VF.Utils;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase;
using AdvancedParameter = VRC.Dynamics.ContactReceiver.AdvancedParameter;

namespace VF.Tests {
    [Category("VRCFury")]
    public class ContactsPlayModeFixesTest {
        private readonly List<GameObject> objects = new List<GameObject>();
        private bool hadPref;
        private bool previous;

        [SetUp]
        public void SetUp() {
            hadPref = EditorPrefs.HasKey(Fixes.EnabledPref);
            previous = EditorPrefs.GetBool(Fixes.EnabledPref, true);
        }

        [TearDown]
        public void TearDown() {
            if (hadPref) EditorPrefs.SetBool(Fixes.EnabledPref, previous);
            else EditorPrefs.DeleteKey(Fixes.EnabledPref);
            foreach (var go in objects) Object.DestroyImmediate(go);
            objects.Clear();
        }

        private T New<T>() where T : UnityEngine.Component {
            var go = new GameObject("Contacts test");
            objects.Add(go);
            return go.AddComponent<T>();
        }

        private VRCContactReceiver NewReceiver(string parameter) {
            var receiver = New<VRCContactReceiver>();
            receiver.parameter = parameter;
            receiver.advancedParameters = AdvancedParameter.SenderVelocity | AdvancedParameter.PointSeparation;
            return receiver;
        }

        private class Access : IAnimParameterAccess {
            public float floatVal { get; set; }
            public int intVal { get; set; }
            public bool boolVal { get; set; }
        }

        private class ModuleAccess : Access {
            public readonly object module;
            public readonly string name;
            public ModuleAccess(object module, string name) {
                this.module = module;
                this.name = name;
            }
        }

        private class RuntimeAccess : Access {
            public object runtime;
            public string paramName;
        }

        [Test]
        public void SettingDefaultsToOnAndCanBeTurnedOff() {
            EditorPrefs.DeleteKey(Fixes.EnabledPref);
            Assert.That(Fixes.Enabled, Is.True);

            EditorPrefs.SetBool(Fixes.EnabledPref, false);
            Assert.That(Fixes.Enabled, Is.False);

            EditorPrefs.SetBool(Fixes.EnabledPref, true);
            Assert.That(Fixes.Enabled, Is.True);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void WritePlayerIdAndRadius(VRCContactSender sender) {
            sender.playerId = 5;
            sender.radius = 2;
        }

        [Test]
        public void PlayerIdWritesAreStripped() {
            GestureManagerFixes.StripPlayerIdWrites(typeof(ContactsPlayModeFixesTest).GetMethod(
                nameof(WritePlayerIdAndRadius), BindingFlags.Static | BindingFlags.NonPublic));
            var sender = New<VRCContactSender>();
            sender.playerId = 3;

            WritePlayerIdAndRadius(sender);

            Assert.That(sender.playerId, Is.EqualTo(3));
            Assert.That(sender.radius, Is.EqualTo(2));
        }

        [Test]
        public void GestureManagerBridgeUsesTheMainAccessType() {
            var module = new object();
            var receiver = NewReceiver("p");
            receiver.advancedParameters |= AdvancedParameter.CollisionTags;
            receiver.collisionTags = new List<string> { "a", "" };
            receiver.paramAccess = new ModuleAccess(module, "p");

            GestureManagerFixes.BridgeAdvancedParameters(module, receiver);

            var velocity = receiver.param_SenderVelocityX as ModuleAccess;
            Assert.That(velocity, Is.Not.Null);
            Assert.That(velocity.name, Is.EqualTo("p_SenderVelocityX"));
            Assert.That(velocity.module, Is.SameAs(module));
            Assert.That((receiver.param_PointSeparation as ModuleAccess)?.name, Is.EqualTo("p_PointSeparation"));
            Assert.That(receiver.param_SenderLossyScaleX, Is.Not.InstanceOf<ModuleAccess>());
            Assert.That(receiver.param_CollisionTags.Keys, Is.EquivalentTo(new[] { "a" }));
            Assert.That((receiver.param_CollisionTags["a"] as ModuleAccess)?.name, Is.EqualTo("p_CollisionTag_a"));
        }

        [Test]
        public void Av3EmulatorBridgeSkipsReceiversOfAnotherRuntime() {
            var runtime = new object();
            var receiver = NewReceiver("p");
            receiver.paramAccess = new RuntimeAccess { runtime = runtime, paramName = "p" };
            var before = new RuntimeAccess();
            receiver.param_PointSeparation = before;

            Av3EmulatorFixes.BridgeAdvancedParameters(new object(), new[] { receiver });
            Assert.That(receiver.param_PointSeparation, Is.SameAs(before));

            Av3EmulatorFixes.BridgeAdvancedParameters(runtime, new[] { receiver, null });
            var after = receiver.param_PointSeparation as RuntimeAccess;
            Assert.That(after, Is.Not.Null.And.Not.SameAs(before));
            Assert.That(after.runtime, Is.SameAs(runtime));
            Assert.That(after.paramName, Is.EqualTo("p_PointSeparation"));
        }

        [Test]
        public void BridgeIgnoresReceiversWithoutAParameter() {
            var module = new object();
            var receiver = NewReceiver("");
            var before = new Access();
            receiver.param_PointSeparation = before;

            receiver.paramAccess = new ModuleAccess(module, "");
            GestureManagerFixes.BridgeAdvancedParameters(module, receiver);
            receiver.paramAccess = new RuntimeAccess { runtime = module };
            Av3EmulatorFixes.BridgeAdvancedParameters(module, new[] { receiver });

            Assert.That(receiver.param_PointSeparation, Is.SameAs(before));
        }

#if VRCSDK_HAS_MATERIAL_CONTACTS
        [Test]
        public void DynamicsGetAStablePositivePlayerIdPerAvatar() {
#if !VRCSDK_HAS_UNIQUE_EDITOR_PLAYER_IDS
            if (HarmonyTest.PatchingError != null) Assert.Ignore(HarmonyTest.PatchingError);
            if (!Fixes.Enabled) Assert.Ignore("Contacts Play Mode Fixes is turned off");
            PlayerIdFix.Apply();
#endif
            var root = new GameObject("Player ID test");
            objects.Add(root);
            var setup = ReflectionUtils.GetTypeFromAnyAssembly("VRC.SDK3.Avatars.AvatarDynamicsSetup");
            var contacts = setup.VFStaticMethod("Contact_OnInitialize");
            var physBones = setup.VFStaticMethod("PhysBone_OnInitialize");
            var colliders = setup.VFStaticMethod("PhysBoneCollider_OnPreShapeInitialize");
            var ids = new HashSet<int>();
            for (var i = 0; i < 32; i++) {
                var avatar = new GameObject("Avatar " + i);
                avatar.transform.SetParent(root.transform, false);
                avatar.AddComponent<VRCAvatarDescriptor>();
                var child = new GameObject("Dynamics");
                child.transform.SetParent(avatar.transform, false);
                var sender = child.AddComponent<VRCContactSender>();
                var receiver = child.AddComponent<VRCContactReceiver>();
                var physBone = child.AddComponent<VRCPhysBone>();
                var collider = child.AddComponent<VRCPhysBoneCollider>();
                contacts.Invoke(null, new object[] { sender });
                contacts.Invoke(null, new object[] { receiver });
                physBones.Invoke(null, new object[] { physBone });
                colliders.Invoke(null, new object[] { collider });
                var id = sender.playerId;
                Assert.That(id, Is.GreaterThan(0));
                Assert.That(ids.Add(id), Is.True, "Each avatar must have its own material player ID");
                Assert.That(receiver.playerId, Is.EqualTo(id));
#if VRCSDK_HAS_UNIQUE_EDITOR_PLAYER_IDS
                var expectedPhysBoneId = id;
#else
                var expectedPhysBoneId = avatar.GetComponent<VRCAvatarDescriptor>().GetHashCode();
#endif
                Assert.That(physBone.playerId, Is.EqualTo(expectedPhysBoneId));
                Assert.That(collider.playerId, Is.EqualTo(expectedPhysBoneId));
                sender.playerId = -1;
                contacts.Invoke(null, new object[] { sender });
                Assert.That(sender.playerId, Is.EqualTo(id), "Reinitializing must keep the avatar's ID");
            }
            var detached = root.AddComponent<VRCContactSender>();
            contacts.Invoke(null, new object[] { detached });
            Assert.That(detached.playerId, Is.EqualTo(-1));
            Assert.That(ids.Contains(System.Math.Max(detached.playerId, 0)), Is.False);
        }
#endif
    }
}
