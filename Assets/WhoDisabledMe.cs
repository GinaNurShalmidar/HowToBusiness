using UnityEngine;

// Pasang di Point2 (atau objek lain yang tiba-tiba nonaktif).
// Saat objek dimatikan, Console menampilkan siapa yang memanggilnya.
public class WhoDisabledMe : MonoBehaviour
{
    static bool quitting;

    void OnApplicationQuit() { quitting = true; }

    void OnDisable()
    {
        if (quitting || !gameObject.scene.isLoaded) return;
        Debug.LogWarning("[WhoDisabledMe] '" + name + "' dimatikan oleh:\n" +
                         System.Environment.StackTrace, this);
    }
}