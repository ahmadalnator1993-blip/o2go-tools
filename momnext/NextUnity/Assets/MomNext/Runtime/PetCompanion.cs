using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The pet bought in the shop (cat 1800, dog 2200): it runs beside the kid in the next lane (EndlessDirector.PetLane),
    /// grabs coins and food there, and hides with the kid.
    public sealed class PetCompanion : MonoBehaviour
    {
        public HaraPalette Art;
        CastActor _pet; PetKind _kind; float _actUntil;

        public void Set(PetKind k)
        {
            if (k == _kind && (_pet != null || k == PetKind.None)) return;
            if (_pet != null) { _pet.Destroy(); _pet = null; }
            _kind = k;
            if (k == PetKind.None) return;
            _pet = CastActor.Make(k == PetKind.Cat ? "pet_cat" : "pet_dog", transform, Art,
                k == PetKind.Cat ? new Color(.95f, .65f, .3f) : new Color(.6f, .45f, .3f), k == PetKind.Cat ? .45f : .6f);
            _pet.Show(false);
        }

        public void Grab() => _actUntil = Time.time + .45f;

        public void Hide() { if (_pet != null) _pet.Show(false); }

        public void Tick(EndlessDirector e, float z, float groundY, float dt)
        {
            if (_pet == null) return;
            bool show = e.Pet != PetKind.None && !e.Hiding && !e.Finished;
            _pet.Show(show);
            if (!show) return;
            var p = _pet.T.position;
            float x = Mathf.Lerp(p.x, RunRules.LaneX(e.PetLane), Mathf.Clamp01(dt * 8));
            float bob = _pet.HasModel ? 0 : Mathf.Abs(Mathf.Sin(Time.time * 14)) * .05f;
            _pet.T.position = new Vector3(x, groundY + bob, z + .45f);
            _pet.T.rotation = Quaternion.identity;
            _pet.Play(Time.time < _actUntil ? (_kind == PetKind.Cat ? "Pounce" : "Bark") : "Run");
            _pet.Tick(dt, e.Speed);
        }
    }
}
