using UnityEngine;

// Pasang di ROOT tiap panel (PanelJualBeli, PanelEmail, dst).
// Saat panel dibuka (SetActive true) otomatis menjadi panel aktif untuk UICursor,
// dan saat ditutup kursor kembali ke panel di bawahnya.
public class UIPanelScope : MonoBehaviour
{
    [Tooltip("Opsional: tombol yang dipilih pertama kali saat panel dibuka. Kosong = tombol pertama di Hierarchy.")]
    public GameObject firstSelected;

    void OnEnable()
    {
        if (UICursor.Instance != null)
            UICursor.Instance.OpenPanel(transform, firstSelected);
    }

    void OnDisable()
    {
        if (UICursor.Instance != null)
            UICursor.Instance.ClosePanel(transform);
    }
}