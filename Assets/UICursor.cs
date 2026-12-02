
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class UICursor : MonoBehaviour
{
    [Header("Cursor Settings")]
    public RectTransform cursor;
    public Image cursorImage;
    public Vector2 padding = new Vector2(10f, 10f);
    public float moveSpeed = 25f;
    public Color warnaKursor = new Color(1f, 0.8f, 0f, 1f);

    private GameObject lastSelected;
    private Vector3 smoothPos;
    private Vector2 smoothSize;
    private bool hasPos;

    private readonly Vector3[] corners = new Vector3[4];

    void Awake()
    {
        if (cursorImage != null)
        {
            cursorImage.raycastTarget = false;
        }
    }

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;

        if (es == null || cursor == null)
            return;

        GameObject sel = es.currentSelectedGameObject;

        if (!IsValid(sel))
        {
            sel = null;

            if (IsValid(lastSelected))
            {
                sel = lastSelected;
            }
            else
            {
                sel = FindFirstSelectable();
            }

            if (sel != null)
            {
                es.SetSelectedGameObject(sel);
                hasPos = false;
            }
        }

        if (sel == null)
        {
            cursor.gameObject.SetActive(false);
            hasPos = false;
            return;
        }

        RectTransform target = sel.GetComponent<RectTransform>();

        if (target == null)
            return;

        lastSelected = sel;

        cursor.gameObject.SetActive(true);

        if (cursorImage != null)
            cursorImage.color = warnaKursor;

        // Mengambil posisi sudut tombol dalam World Space
        target.GetWorldCorners(corners);

        Vector3 goalPos = (corners[0] + corners[2]) * 0.5f;

        // Menghitung ukuran tombol berdasarkan World Space
        Vector2 goalSize = new Vector2(
            Vector3.Distance(corners[0], corners[3]),
            Vector3.Distance(corners[0], corners[1])
        );

        // Konversi ukuran ke local scale cursor
        Vector3 scale = cursor.lossyScale;

        goalSize = new Vector2(
            goalSize.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
            goalSize.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f)
        );

        goalSize += padding;

        // Jika pertama kali muncul atau berpindah panel
        if (!hasPos)
        {
            smoothPos = goalPos;
            smoothSize = goalSize;
            hasPos = true;
        }

        float t = 1f - Mathf.Exp(
            -moveSpeed * Time.unscaledDeltaTime
        );

        smoothPos = Vector3.Lerp(smoothPos, goalPos, t);
        smoothSize = Vector2.Lerp(smoothSize, goalSize, t);

        cursor.position = smoothPos;
        cursor.sizeDelta = smoothSize;
    }

    private bool IsValid(GameObject go)
    {
        if (go == null || !go.activeInHierarchy)
            return false;

        Selectable s = go.GetComponent<Selectable>();

        if (s == null || !s.enabled || !s.IsInteractable())
            return false;

        foreach (Canvas c in go.GetComponentsInParent<Canvas>())
        {
            if (!c.enabled)
                return false;
        }

        foreach (CanvasGroup g in go.GetComponentsInParent<CanvasGroup>())
        {
            if (g.alpha <= 0f || !g.interactable)
                return false;
        }

        return true;
    }

    private GameObject FindFirstSelectable()
    {
        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (s != null &&
                s.navigation.mode != Navigation.Mode.None &&
                IsValid(s.gameObject))
            {
                return s.gameObject;
            }
        }

        return null;
    }

    // Otomatis memilih tombol pertama dalam panel
    public void SelectFirstButton(Transform panel)
    {
        if (panel == null)
            return;

        StopAllCoroutines();
        StartCoroutine(SelectFirstButtonCoroutine(panel));
    }

    private IEnumerator SelectFirstButtonCoroutine(Transform panel)
    {
        // Menunggu panel selesai diaktifkan
        yield return null;
        yield return new WaitForEndOfFrame();

        EventSystem es = EventSystem.current;

        if (es == null || panel == null || !panel.gameObject.activeInHierarchy)
            yield break;

        Selectable[] buttons =
            panel.GetComponentsInChildren<Selectable>(true);

        GameObject firstButton = null;

        // Mencari tombol aktif pertama berdasarkan urutan Hierarchy
        foreach (Selectable s in buttons)
        {
            if (s != null &&
                s.navigation.mode != Navigation.Mode.None &&
                IsValid(s.gameObject))
            {
                firstButton = s.gameObject;
                break;
            }
        }

        if (firstButton != null)
        {
            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(firstButton);

            lastSelected = firstButton;
            hasPos = false;
        }
    }

    public void SelectButton(GameObject button)
    {
        if (!IsValid(button) || EventSystem.current == null)
            return;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button);

        lastSelected = button;
        hasPos = false;
    }
}
