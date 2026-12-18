using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Game feel on top of the run: every fifth clean dodge in a row raises the score multiplier
    /// (EndlessDirector.Multiplier), so it gets a big comic "Combo xN!" pop, a ring and a small buzz.
    public sealed partial class HaraGame
    {
        Text _comboPop; CanvasGroup _comboGroup; int _comboSeen;

        void ComboTick()
        {
            if (_e == null || _chase != null || _replaying) { _comboSeen = 0; return; }
            int c = _e.Combo;
            if (c < _comboSeen) { _comboSeen = c; return; }
            if (c == _comboSeen) return;
            _comboSeen = c;
            if (!ComboTiers.NewTier(c)) return;   // Good, Great, Amazing, Incredible, Unstoppable, Legendary
            int mul = Mathf.RoundToInt(_e.Multiplier);
            if (_comboPop == null)
            {
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _comboPop = UiKit.Title(safe, "ComboPop", new Vector2(.1f, .47f), new Vector2(.9f, .55f), 78, UiKit.Sun);
                _comboPop.raycastTarget = false;
                _comboGroup = _comboPop.gameObject.AddComponent<CanvasGroup>(); _comboGroup.blocksRaycasts = false;
            }
            _comboPop.transform.SetAsLastSibling();
            ArabicLabel.Set(_comboPop, UiText.Get(ComboTiers.Key(c), _lang) + "  " + UiText.Format("combo_x", _lang, mul));
            _comboPop.gameObject.SetActive(true); _comboGroup.alpha = 1;
            _comboPop.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-6f, 6f));
            UiTween.Pop(_comboPop.transform, 0, .3f);
            UiTween.Fade(_comboGroup, 1, 0, .5f, .9f, () => { if (_comboPop) _comboPop.gameObject.SetActive(false); });
            Sfx("ring", .8f); Haptics.Buzz();
            if (CamRig) CamRig.Shake(.08f);
        }
    }
}
