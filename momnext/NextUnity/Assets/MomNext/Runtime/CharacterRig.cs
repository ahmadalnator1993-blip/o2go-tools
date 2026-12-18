using UnityEngine;

namespace MomNext
{
    /// Plays the Blender clips (Run, Jump, Slide, Stumble, LookBackLaugh, Throw, Idle) through an Animator when one is set up,
    /// or moves a placeholder procedurally so the scene still reads before the characters are imported.
    public sealed class CharacterRig : MonoBehaviour
    {
        public Animator Anim;
        string _state = ""; float _t;Animator lastModel;
        Transform _body;

        void Awake() { if (Anim == null) Anim = GetComponentInChildren<Animator>(); _body = transform.childCount > 0 ? transform.GetChild(0) : transform; }

        public bool HasClips => Anim != null && Anim.runtimeAnimatorController != null;

        public void Play(string state, float fade = .08f)
        {
            if (lastModel==Anim && (state == _state || (_state=="Stumble"&&state=="Run"&&_t<.235f))) return;
            lastModel=Anim;
            _state = state; _t = 0;
            if (HasClips && Anim.HasState(0, Animator.StringToHash(state))) Anim.CrossFadeInFixedTime(state, fade);
        }

        public void Tick(float dt, float speed, float y, bool sliding)
        {
            _t += dt;
            if (HasClips) { Anim.speed = _state == "Run" ? Mathf.Clamp(speed / 11f, .9f, 1.6f) : 1f; return; }
            // placeholder motion
            float bob = _state == "Run" ? Mathf.Abs(Mathf.Sin(_t * speed * .9f)) * .08f : 0;
            _body.localPosition = new Vector3(0, bob, 0);
            _body.localRotation = Quaternion.Euler(sliding ? -70 : _state == "Stumble" ? 20 * Mathf.Sin(_t * 20) : 0, _state == "LookBackLaugh" ? 150 * Mathf.Sin(Mathf.Min(1, _t) * Mathf.PI) : 0, 0);
        }
    }
}
