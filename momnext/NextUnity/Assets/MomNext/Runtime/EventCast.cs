using System.Collections.Generic;
using UnityEngine;

namespace MomNext
{
    /// The neighbourhood on the pavement: when a street event starts (Dad, the wedding, the aunt, the school run...) the
    /// people in it step out on the side of the street and play their role; between events the grandpa, the kaak seller, the
    /// taxi driver, the little sister and the pets show up now and then. They stand on the pavement only: never in a lane,
    /// never an obstacle. Each one is pooled and goes back once it is behind the camera.
    public sealed class EventCast : MonoBehaviour
    {
        public const float Pavement = 4.1f, Kerb = .16f;   // the pavement slab of the street chunks (HaraSceneBuilder: side * 4.3, .16 high)
        readonly Dictionary<string, Stack<GameObject>> _pool = new Dictionary<string, Stack<GameObject>>();
        readonly List<GameObject> _live = new List<GameObject>();
        float _nextAmbient = 60;
        static readonly string[] Ambient = { "grandpa", "kaak_seller", "taxi_driver", "little_sister", "pet_cat", "pet_dog", "neighbor", "shopkeeper" };

        /// The people on the pavement for an event. The aunt and the uncle follow Mom (Chasers), Dad waits in his lane and the
        /// first dabke pair dances in the lanes (HaraPalette.Cast.cs), so they are not here.
        public static string[] ForEvent(string arg)
        {
            switch (arg)
            {
                case "wedding": return new[] { "guest_man2", "guest_woman2" };
                case "school": return new[] { "football_kid2", "kaak_seller" };   // football_kid1 was declined by the 3D service's check, so it stays out of the street
                case "football": return new[] { "shopkeeper", "football_kid2" };
                case "fruit": return new[] { "shopkeeper" };
                case "chips": return new[] { "shopkeeper" };
                case "blackout": return new[] { "neighbor" };
                case "teta": return new[] { "grandma" };
            }
            return new string[0];
        }

        /// The event's people appear ahead of the runner, alternating sides of the street (Teta at her door on the left).
        public void Event(string arg, float runnerZ, float groundY)
        {
            var ids = ForEvent(arg);
            for (int i = 0; i < ids.Length; i++)
                Place(ids[i], new Vector3((i % 2 == 0 ? -1 : 1) * (Pavement + (i / 2) * .6f), groundY + Kerb, runnerZ + 26 + i * 2.2f), arg == "teta" ? "Throw" : "Role");
        }

        public void Tick(float runnerZ, float metres, float groundY)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var g = _live[i];
                if (g.transform.position.z < runnerZ - 12) { _live.RemoveAt(i); Release(g); continue; }
                // face the runner as it goes by
                var to = new Vector3(0, 0, runnerZ - g.transform.position.z);
                if (to.sqrMagnitude > .01f) g.transform.rotation = Quaternion.Slerp(g.transform.rotation, Quaternion.LookRotation(new Vector3(-g.transform.position.x * .3f, 0, to.z)), Time.deltaTime * 2f);
            }
            if (metres > _nextAmbient)
            {
                _nextAmbient = metres + Random.Range(110f, 190f);
                var id = Ambient[Random.Range(0, Ambient.Length)];
                Place(id, new Vector3((Random.value < .5f ? -1 : 1) * (Pavement + .3f), groundY + Kerb, runnerZ + 34), id.StartsWith("pet_") ? "Sit" : "Role");
            }
        }

        public void Clear()
        {
            foreach (var g in _live) Release(g);
            _live.Clear(); _nextAmbient = 60;
        }

        void Place(string id, Vector3 at, string state)
        {
            var g = Get(id); if (g == null) return;
            g.transform.position = at; g.transform.rotation = Quaternion.Euler(0, 180, 0);
            var a = g.GetComponentInChildren<Animator>();
            if (a && a.runtimeAnimatorController != null)
            {
                var s = a.HasState(0, Animator.StringToHash(state)) ? state : "Idle";
                if (a.HasState(0, Animator.StringToHash(s))) a.Play(s, 0, Random.value);
            }
            _live.Add(g);
        }

        GameObject Get(string id)
        {
            if (_pool.TryGetValue(id, out var s) && s.Count > 0) { var p = s.Pop(); p.SetActive(true); return p; }
            var g = HeroModels.Spawn(id, transform, Vector3.zero);
            if (g != null) g.name = id;
            return g;
        }

        void Release(GameObject g)
        {
            g.SetActive(false);
            if (!_pool.TryGetValue(g.name, out var s)) _pool[g.name] = s = new Stack<GameObject>();
            s.Push(g);
        }
    }
}
