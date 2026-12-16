using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Screen text and meters. Everything sits inside the SafeArea panel; only the result panel's buttons take touches.
    public sealed class HaraHud : MonoBehaviour
    {
        public Text Cue, Score, Coins, Bubble, Band, ResultTitle, ResultBody, Clock;
        public Image GapFill, AngerFill;
        public GameObject ResultPanel, StartPanel, SkipButton;
        public Button Retry, Start, Skip;
        float _bubbleT, _cueT;

        static readonly string[] Bands = { "رايقة", "شاكّة", "معصّبة", "غضبانة", "فاضت" };

        public void SetCue(string s, float hold = 2.5f) { ArabicLabel.Set(Cue, s); _cueT = hold; }
        public void Say(string who, string s) { ArabicLabel.Set(Bubble, who + ": " + s); _bubbleT = 2.8f; }

        public void Tick(float dt, int score, int coins, float gap, float anger, int band, float clock)
        {
            ArabicLabel.Set(Score, "النقاط " + score);
            ArabicLabel.Set(Coins, "القطع " + coins);
            ArabicLabel.Set(Band, "مزاج الأم: " + Bands[Mathf.Clamp(band, 0, 4)]);
            if (Clock) Clock.text = Mathf.FloorToInt(clock) + "s";
            Fill(GapFill, gap / 100f);
            Fill(AngerFill, anger / 100f);
            _bubbleT -= dt; _cueT -= dt;
            if (Bubble) Bubble.enabled = _bubbleT > 0;
            if (Cue) Cue.enabled = _cueT > 0;
        }

        static void Fill(Image i, float k)
        {
            if (i == null) return;
            var rt = i.rectTransform; rt.anchorMax = new Vector2(Mathf.Clamp01(k), rt.anchorMax.y);
        }

        public void ShowResult(bool caught, int score, int best, string cause, string prank)
        {
            ResultPanel.SetActive(true);
            ArabicLabel.Set(ResultTitle, caught ? "مسكتك!" : "وصلت لدار ستّك!");
            var body = "النقاط " + score + "\nأفضل نتيجة " + best;
            if (caught && cause.Length > 0) body += "\nآخر خبطة: " + CauseAr(cause);
            if (prank.Length > 0) body += "\nالمقلب: رنّيت الجرس";
            ArabicLabel.Set(ResultBody, body);
        }

        static string CauseAr(string c)
        {
            switch (c) { case "Box": return "صندوق"; case "Rug": return "سجادة"; case "Wall": return "عربة"; case "Throw": return "الشبشب"; case "Melon": return "بطيخة"; }
            return c;
        }
    }
}
