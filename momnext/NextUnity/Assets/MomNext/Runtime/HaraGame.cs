using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MomNext
{
    /// Runs the Hara demo: one HaraDirector owns the rules; this class only shows them and feeds it input.
    public sealed class HaraGame : MonoBehaviour
    {
        public TextAsset HaraJson, VoicesCsv;
        public Transform Kid, Mom, Grandma;
        public CharacterRig KidRig, MomRig;
        public CameraRig CamRig;
        public HaraHud Hud;
        public HaraPalette Art;
        public bool Girl;
        public uint Seed = 2026;

        HaraDirector _d; VoiceTable _voices; readonly SwipeInput _input = new SwipeInput();
        readonly Dictionary<int, GameObject> _views = new Dictionary<int, GameObject>();
        AudioSource _sfx, _music, _voice;
        float _z; bool _running, _shown;

        const string BestKey = "momnext_best", TutorialKey = "momnext_tutorial";

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            _voices = VoiceTable.FromCsv(VoicesCsv.text);
            _sfx = gameObject.AddComponent<AudioSource>();
            _voice = gameObject.AddComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>(); _music.loop = true; _music.volume = .45f;
            _music.clip = Resources.Load<AudioClip>("Audio/menu-music"); _music.Play();
            DecorFade.Runner = Kid; DecorFade.Cam = CamRig.GetComponent<Camera>();
            Hud.ResultPanel.SetActive(false);
            Hud.StartPanel.SetActive(true);
            Hud.SkipButton.SetActive(PlayerPrefs.GetInt(TutorialKey, 0) == 1);
            Hud.Start.onClick.AddListener(() => Begin(false));
            Hud.Skip.onClick.AddListener(() => Begin(true));
            Hud.Retry.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            KidRig.Play("Idle"); MomRig.Play("Idle");
        }

        void Begin(bool skip)
        {
            _d = new HaraDirector(HaraData.FromJson(HaraJson.text), Seed + (uint)Random.Range(0, 100000), skip) { Girl = Girl };
            Hud.StartPanel.SetActive(false);
            _music.clip = Resources.Load<AudioClip>("Audio/run-music"); _music.Play();
            _running = true; _input.Reset();
            KidRig.Play("Run"); MomRig.Play("Run");
            if (skip) Hud.SetCue("٣  ٢  ١  يلا!", 1.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!_running) { CamRig.Follow(0, 100, dt, true); return; }

            var a = _input.Poll();
            if (a != Act.None) { _d.Input(a); Sfx(a == Act.Jump ? "jump" : a == Act.Slide ? "slide" : "swipe", .5f); }
            _d.Update(dt);

            float v = _d.Speed;
            _z += v * dt;
            var r = _d.Runner;
            Kid.position = new Vector3(r.X, r.Y, _z);
            Kid.localScale = r.Sliding && !r.Airborne ? new Vector3(1, .55f, 1) : Vector3.one;
            float momBack = 4f + _d.Gap * .12f;
            Mom.position = new Vector3(Mathf.Lerp(Mom.position.x, r.X * .7f, dt * 3), 0, _z - momBack);

            if (r.Airborne) KidRig.Play("Jump");
            else if (r.Sliding) KidRig.Play("Slide");
            else if (!_d.Finished) KidRig.Play("Run");
            KidRig.Tick(dt, v, r.Y, r.Sliding);
            MomRig.Tick(dt, v, 0, false);

            SyncHazards();
            foreach (var e in _d.Events) OnEvent(e);
            _d.Events.Clear();

            Hud.Tick(dt, _d.Score, _d.Coins, _d.Gap, _d.Anger, _d.AngerBand, _d.Clock);
            CamRig.Follow(v, _d.Gap, dt, _d.Phase == Phase.Training);

            if (_d.Finished && !_shown) Finish();
        }

        void SyncHazards()
        {
            var live = new HashSet<int>();
            foreach (var h in _d.Hazards)
            {
                live.Add(h.Id);
                if (!_views.TryGetValue(h.Id, out var g)) { g = Art.Get(h.Type); _views[h.Id] = g; }
                float x = h.AllLanes ? 0 : RunRules.LaneX(h.Lane);
                g.transform.position = new Vector3(x, 0, _z + h.Dist);
                g.transform.localScale = h.AllLanes ? new Vector3(3.2f, 1, 1) : Vector3.one;
                if (h.Type == HazType.Pickup) { var s = g.transform.Find("spin"); if (s) s.Rotate(0, 0, 360 * Time.deltaTime, Space.Self); if (h.Resolved && h.Dist < 0.5f) g.SetActive(false); }
                if (h.Type == HazType.Melon) { var m = g.transform.Find("melon"); if (m) m.Rotate(-400 * Time.deltaTime, 0, 0, Space.World); }
                if (h.Type == HazType.Throw)
                {
                    var sl = g.transform.Find("slipper");
                    if (sl) { float k = Mathf.Clamp01(1 - h.Dist / Mathf.Max(1, h.Warn * _d.Speed)); sl.localPosition = new Vector3(0, .6f + Mathf.Sin(k * Mathf.PI) * 2.5f, -Mathf.Lerp(-8, 0, k) ); sl.Rotate(0, 720 * Time.deltaTime, 0, Space.World); }
                }
            }
            var dead = new List<int>();
            foreach (var kv in _views) if (!live.Contains(kv.Key)) dead.Add(kv.Key);
            foreach (var id in dead)
            {
                var g = _views[id]; _views.Remove(id);
                var t = (HazType)System.Enum.Parse(typeof(HazType), g.name);
                Art.Release(t, g);
            }
        }

        void OnEvent(string e)
        {
            int c = e.IndexOf(':'); string k = c < 0 ? e : e.Substring(0, c), arg = c < 0 ? "" : e.Substring(c + 1);
            switch (k)
            {
                case "prompt": Hud.SetCue(_d.Data.Get(arg).Cue, 2.2f); Sfx("warn", .4f); break;
                case "success": Sfx("yay", .7f); break;
                case "retry": Sfx("thump", .6f); break;
                case "tutorial_complete": PlayerPrefs.SetInt(TutorialKey, 1); PlayerPrefs.Save(); break;
                case "cue": if (arg.Length > 0) Hud.SetCue(arg, 2.5f); break;
                case "coin": Sfx("pick", .5f); break;
                case "hit": Sfx("hit", .9f); CamRig.Shake(.6f); KidRig.Play("Stumble"); break;
                case "bell": Sfx("ring", .9f); break;
                case "throw_warning": Sfx("warn", .8f); MomRig.Play("Throw"); break;
                case "perfect_dodge": Sfx("near", .7f); break;
                case "voice": Voice(arg); break;
                case "route": Hud.SetCue(arg == "stairs" ? "طلعت عالدرج!" : "دخلت السوق!", 1.6f); break;
                case "route_bonus": Sfx("yay", .8f); break;
                case "beat":
                    if (arg == "merge") { Mom.position = new Vector3(2.2f, 0, _z + 6); }
                    if (arg == "grandma" && Grandma) Grandma.position = new Vector3(0, 0, _z + 18);
                    break;
                case "caught": Sfx("lose", 1f); break;
            }
        }

        void Voice(string ev)
        {
            var line = _voices.ForEvent(ev);
            if (line == null) return;
            var who = line.Speaker == "Mom" ? "الأم" : line.Speaker == "Grandma" ? "الستّ" : Girl ? "البنت" : "الولد";
            Hud.Say(who, line.Ar);
            var clip = Resources.Load<AudioClip>("Voices/" + line.Id);   // recorded with consent; until then the bubble alone
            if (clip) _voice.PlayOneShot(clip);
        }

        void Sfx(string name, float vol)
        {
            var c = Resources.Load<AudioClip>("Audio/sfx/" + name);
            if (c) _sfx.PlayOneShot(c, vol);
        }

        void Finish()
        {
            _shown = true; _running = false;
            int best = Mathf.Max(PlayerPrefs.GetInt(BestKey, 0), _d.Score);
            PlayerPrefs.SetInt(BestKey, best); PlayerPrefs.Save();
            KidRig.Play(_d.Caught ? "Stumble" : "LookBackLaugh"); MomRig.Play("Idle");
            Hud.ShowResult(_d.Caught, _d.Score, best, _d.LossCause, _d.PrankCause);
            Debug.Log("[MomNext] result " + string.Join("\n", _d.Log));
        }

        /// For automated captures: the director and position, read-only.
        public HaraDirector Director => _d;
        public void BeginForCapture(bool skip) => Begin(skip);
    }
}
