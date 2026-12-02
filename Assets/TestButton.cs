
using UnityEngine;

public class TestButton : MonoBehaviour
{
    [Header("Canvas")]
    public Canvas kanvas1;
    public Canvas kanvas2;

    [Header("Cursor")]
    public UICursor uiCursor;

    void Start()
    {
        pindahcanvas1();
    }

    public void buttonKlik(string teks)
    {
        Debug.Log("Tombol " + teks + " ditekan");
    }

    public void buttonselect(string teks)
    {
        Debug.Log("Tombol " + teks + " dipilih");
    }

    public void pindahcanvas1()
    {
        kanvas2.enabled = false;
        kanvas1.enabled = true;

        // Pilih tombol pertama di Canvas 1
        uiCursor.SelectFirstButton(kanvas1.transform);
    }

    public void pindahcanvas2()
    {
        kanvas1.enabled = false;
        kanvas2.enabled = true;

        // Pilih tombol pertama di Canvas 2
        uiCursor.SelectFirstButton(kanvas2.transform);
    }
}
