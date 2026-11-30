using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UICursor : MonoBehaviour
{
    public RectTransform cursor;
    public Vector2 padding = new Vector2(10f, 10f); // bingkai lebih besar dari tombol
    public float moveSpeed = 15f;

    private GameObject lastSelected;
    private Vector3 smoothPos;
    private Vector2 smoothSize;
    private bool hasPos;
    private readonly Vector3[] corners = new Vector3[4];

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;
        if (es == null || cursor == null) return;

        GameObject sel = es.currentSelectedGameObject;

        // Seleksi tidak valid (kosong / nonaktif / tidak interactable)
        if (!IsValid(sel))
        {
            sel = null;

            // 1) Coba kembali ke tombol terakhir
            if (IsValid(lastSelected))
            {
                sel = lastSelected;
            }
            else
            {
                // 2) Cari tombol aktif pertama
                sel = FindFirstSelectable();
            }

            if (sel != null)
            {
                es.SetSelectedGameObject(sel);
                hasPos = false; // lompat langsung ke tombol baru
            }
        }

        if (sel == null)
        {
            cursor.gameObject.SetActive(false);
            hasPos = false;
            return;
        }

        RectTransform target = sel.GetComponent<RectTransform>();
        if (target == null) return;

        lastSelected = sel;
        cursor.gameObject.SetActive(true);

        // Titik tengah & ukuran tombol dalam world space
        target.GetWorldCorners(corners);
        Vector3 goalPos = (corners[0] + corners[2]) / 2f;

        // Ukuran dalam satuan kursor
        float scale = cursor.lossyScale.x;
        if (scale <= 0f) scale = 1f;
        Vector2 goalSize = new Vector2(
            Vector3.Distance(corners[0], corners[3]) / scale,
            Vector3.Distance(corners[0], corners[1]) / scale) + padding;

        if (!hasPos)
        {
            smoothPos = goalPos;
            smoothSize = goalSize;
            hasPos = true;
        }

        float t = 1f - Mathf.Exp(-moveSpeed * Time.unscaledDeltaTime);
        smoothPos = Vector3.Lerp(smoothPos, goalPos, t);
        smoothSize = Vector2.Lerp(smoothSize, goalSize, t);

        cursor.position = smoothPos;
        cursor.sizeDelta = smoothSize;
    }

    // Tombol dianggap valid jika aktif dan bisa diinteraksi
    private bool IsValid(GameObject go)
    {
        if (go == null || !go.activeInHierarchy) return false;
        Selectable s = go.GetComponent<Selectable>();
        return s != null && s.IsInteractable();
    }

    private GameObject FindFirstSelectable()
    {
        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (s != null && s.isActiveAndEnabled && s.IsInteractable()
                && s.navigation.mode != Navigation.Mode.None)
            {
                return s.gameObject;
            }
        }
        return null;
    }

    // Panggil dari panel saat dibuka untuk memindahkan pilihan ke tombol tertentu
    public void SelectButton(GameObject button)
    {
        if (EventSystem.current == null || button == null) return;
        EventSystem.current.SetSelectedGameObject(button);
        lastSelected = button;
        hasPos = false;
    }
}