using UnityEngine;

namespace HollowLaws.Game.People
{
    /// <summary>
    /// Which prefab presents which story person (built by PeopleSetup from data/people; lives at
    /// Resources/PeopleCatalog). <see cref="Spawn"/> is the one call a presenter needs: the person's body with its
    /// PersonView, or null when the person has no look yet (the caller keeps its stand-in).
    /// </summary>
    [CreateAssetMenu(menuName = "Hollow Laws/People Catalog")]
    public sealed class PeopleCatalog : ScriptableObject
    {
        [System.Serializable]
        public sealed class Entry
        {
            public string person = "";
            public string tag = "";
            public GameObject prefab;
        }

        public Entry[] people = new Entry[0];

        private static PeopleCatalog _loaded;
        private static bool _tried;

        public static PeopleCatalog Load()
        {
            if (!_tried) { _tried = true; _loaded = Resources.Load<PeopleCatalog>("PeopleCatalog"); }
            return _loaded;
        }

        public GameObject PrefabFor(string personId)
        {
            foreach (var e in people) if (e.person == personId) return e.prefab;
            return null;
        }

        /// <summary>The person's body under `parent`, bound and ready, or null (no look, no catalog).</summary>
        public static PersonView Spawn(string personId, Transform parent, int seed)
        {
            var cat = Load();
            var prefab = cat != null ? cat.PrefabFor(personId) : null;
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent, false);
            var view = go.GetComponent<PersonView>();
            if (view == null) view = go.AddComponent<PersonView>();
            view.personId = personId;
            view.Bind(seed);
            return view;
        }
    }
}
