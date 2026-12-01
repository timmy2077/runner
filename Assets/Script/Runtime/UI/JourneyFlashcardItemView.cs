using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

[DisallowMultipleComponent]
public sealed class JourneyFlashcardItemView : MonoBehaviour
{
    public Button button;
    public Text caption;
    public GameObject lockedBadge;
    public GameObject selectedMark;
}
