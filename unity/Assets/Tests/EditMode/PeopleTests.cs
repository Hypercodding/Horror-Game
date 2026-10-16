using System.Linq;
using HollowLaws.EditorTools;
using HollowLaws.Game.People;
using HollowLaws.Game.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>
    /// Tomorrow's Files people (PeopleSetup prefabs from blender/scripts/people): every look is a complete body (LODs, the
    /// face's blend shapes, the clips TeammateLocomotion plays at rising measured speeds, PersonView), the catalog finds
    /// them by person id, and PersonView blinks like a person, makes the faces asked for, faces whoever it talks to and
    /// allocates nothing per frame.
    /// </summary>
    public class PeopleTests
    {
        private const float Dt = 1f / 30f;
        private GameObject _go;

        [TearDown]
        public void TearDown() { if (_go != null) Object.DestroyImmediate(_go); }

        private static PeopleCatalog Catalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<PeopleCatalog>(PeopleSetup.CatalogPath);
            if (cat == null || cat.people.Length == 0) Assert.Ignore("no people built yet (scripts/people_game.sh, then PeopleSetup)");
            return cat;
        }

        [Test]
        public void EveryPersonIsACompleteBody()
        {
            foreach (var e in Catalog().people)
            {
                Assert.That(e.prefab, Is.Not.Null, e.tag);
                Assert.That(e.person, Does.StartWith("person."), e.tag);
                var view = e.prefab.GetComponent<PersonView>();
                Assert.That(view, Is.Not.Null, e.tag + ": PersonView");
                var gait = e.prefab.GetComponent<WardenGait>();
                Assert.That(gait, Is.Not.Null, e.tag + ": WardenGait");
                Assert.That(gait.moveSpeeds.Length, Is.GreaterThanOrEqualTo(2), e.tag + ": at least a slow and a normal walk");
                for (int i = 1; i < gait.moveSpeeds.Length; i++)
                    Assert.That(gait.moveSpeeds[i], Is.GreaterThan(gait.moveSpeeds[i - 1]), e.tag + ": move speeds rise");
                Assert.That(gait.moveSpeeds[0], Is.InRange(0.15f, 1.0f), e.tag + ": the slow walk");
                Assert.That(gait.turnLeft.profile.Length, Is.GreaterThan(5), e.tag + ": a captured turn");
                var smrs = e.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int lod = 0; lod < 3; lod++)
                    Assert.That(smrs.Any(s => s.name == $"SK_{e.tag}_LOD{lod}"), e.tag + " LOD" + lod);
                var lod0 = smrs.First(s => s.name == $"SK_{e.tag}_LOD0");
                foreach (var shape in new[] { "Blink", "Worried", "Afraid" })
                    Assert.That(lod0.sharedMesh.GetBlendShapeIndex(shape), Is.GreaterThanOrEqualTo(0), $"{e.tag}: {shape}");
                int tris = smrs.Where(s => s.name.EndsWith("_LOD0")).Sum(s => s.sharedMesh.triangles.Length / 3);
                Assert.That(tris, Is.InRange(8000, 27000), e.tag + ": LOD0 incl. hair, people seen up close");
                int tris2 = smrs.Where(s => s.name.EndsWith("_LOD2")).Sum(s => s.sharedMesh.triangles.Length / 3);
                Assert.That(tris2, Is.LessThan(tris / 3), e.tag + ": LOD2 for the far end of a corridor");
                var anim = e.prefab.GetComponentInChildren<Animator>();
                Assert.That(anim.runtimeAnimatorController, Is.Not.Null, e.tag);
                var states = ((UnityEditor.Animations.AnimatorController)anim.runtimeAnimatorController).layers[0].stateMachine.states.Select(s => s.state.name).ToList();
                foreach (var st in new[] { "Idle", "Idle2", "LookAround", "Talk", "Move", "WalkStop", "TurnL", "TurnR", "Turn180L", "Turn180R" })
                    Assert.That(states, Does.Contain(st), $"{e.tag}: state {st}");
            }
        }

        [Test]
        public void TheCatalogFindsPeopleByTheirStoryId()
        {
            var cat = Catalog();
            var ids = cat.people.Select(e => e.person).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count), "one look per person");
            Assert.That(cat.PrefabFor(cat.people[0].person), Is.SameAs(cat.people[0].prefab));
            Assert.That(cat.PrefabFor("person.nobody"), Is.Null, "no look: the caller keeps its stand-in");
        }

        private PersonView Spawn()
        {
            var e = Catalog().people[0];
            _go = (GameObject)PrefabUtility.InstantiatePrefab(e.prefab);
            var view = _go.GetComponent<PersonView>();
            view.Bind(11);
            view.Place(Vector3.zero, 0f);
            return view;
        }

        [Test]
        public void BlinksLikeAPersonAndMakesTheFaceAskedFor()
        {
            var v = Spawn();
            Assert.That(v.HasFace, "the body carries the blend shapes");
            int closed = 0;
            float maxBlink = 0f;
            for (int i = 0; i < 10 * 30; i++)
            {
                v.Drive(Vector3.zero, 0f, -1, null, Dt);
                v.Tick(Dt);
                maxBlink = Mathf.Max(maxBlink, v.BlinkWeight);
                if (v.BlinkWeight > 95f) closed++;
            }
            Assert.That(maxBlink, Is.GreaterThan(95f), "the lids close fully in a blink");
            Assert.That(closed, Is.InRange(1, 40), "blinks are quick (a few frames closed, not a stare)");
            v.SetFace(PersonFace.Afraid);
            for (int i = 0; i < 30; i++) v.Tick(Dt);
            Assert.That(v.AfraidWeight, Is.GreaterThan(90f));
            Assert.That(v.WorriedWeight, Is.LessThan(10f));
            v.SetFace(PersonFace.Worried);
            for (int i = 0; i < 30; i++) v.Tick(Dt);
            Assert.That(v.WorriedWeight, Is.GreaterThan(90f));
            Assert.That(v.AfraidWeight, Is.LessThan(10f));
        }

        [Test]
        public void TurnsToFaceWhoeverTheyTalkTo()
        {
            var v = Spawn();
            var me = new Vector3(2f, 1.6f, 0f);                         // to their right (they face +Z)
            for (int i = 0; i < 30; i++) v.Drive(Vector3.zero, 0f, -1, null, Dt);
            v.Focus(me, PersonFace.Neutral);
            for (int i = 0; i < 6 * 30; i++) v.Drive(Vector3.zero, 0f, -1, me, Dt);
            float yaw = v.transform.eulerAngles.y;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)), Is.LessThan(40f), "turned to the player (body; the head does the rest)");
            Assert.That(v.transform.position.magnitude, Is.LessThan(0.6f), "turned on the spot");
            v.Unfocus();
            Assert.That(v.Focused, Is.False);
        }

        [Test]
        public void AllocatesNothingPerFrame()
        {
            var v = Spawn();
            var target = Vector3.zero;
            for (int i = 0; i < 60; i++) { target += Vector3.forward * 1.2f * Dt; v.Drive(target, 0f, -1, null, Dt); v.Tick(Dt); }
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++)
            {
                target += Vector3.forward * 1.2f * Dt;
                v.Drive(target, 0f, -1, new Vector3(0f, 1.6f, -2f), Dt);
                v.Tick(Dt);
            }
            long used = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(used, Is.LessThan(1024), "zero managed allocations per frame (CLAUDE.md budgets)");
        }
    }
}
