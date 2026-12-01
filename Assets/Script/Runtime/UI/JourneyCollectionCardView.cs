using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Editable card layers shared by the book thumbnails and the enlarged card.
[DisallowMultipleComponent]
public sealed class JourneyCollectionCardView : MonoBehaviour
{
    public Image portrait;
    public Text cardTitle;
    public Text stage;
    public Text quote;
}
