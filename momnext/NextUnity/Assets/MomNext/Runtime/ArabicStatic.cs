using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Fixed Arabic text on a UI element (buttons, titles), joined and ordered at start.
    [RequireComponent(typeof(Text))]
    public sealed class ArabicStatic : MonoBehaviour
    {
        [TextArea] public string Logical;
        void Awake() { ArabicLabel.Set(GetComponent<Text>(), Logical); }
    }
}
