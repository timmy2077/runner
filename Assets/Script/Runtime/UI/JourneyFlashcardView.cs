using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

[DisallowMultipleComponent]
public sealed class JourneyFlashcardView : MonoBehaviour
{
    [Header("可选书本图鉴视图，配置后使用双页签书本")]
    public JourneyCollectionBookView book;
    public JourneyScreenView screen;
    public Text collectionCount;
    public RectTransform list;
    public ScrollRect listScroll;
    public GameObject detailContent;
    public GameObject emptyState;
    public Text detailTitle;
    public Text description;
    public ScrollRect descriptionScroll;
    public Image artwork;
    public Image lockedArtwork;
}
