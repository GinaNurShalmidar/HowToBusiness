
using UnityEngine;

public class TestButton : MonoBehaviour
{
    [Header("Canvas")]
    public Canvas kanvas1;
    public Canvas kanvas2;

    void Start()
    {
        // Jangan daftarkan seluruh Canvas sebagai panel UICursor.
        pindahcanvas1();
    }

    public void pindahcanvas1()
    {
        kanvas2.enabled = false;
        kanvas1.enabled = true;
    }

    public void pindahcanvas2()
    {
        kanvas1.enabled = false;
        kanvas2.enabled = true;
    }
}
