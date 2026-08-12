using UnityEngine;
using UnityEngine.SceneManagement;

public class WinScreen : MonoBehaviour
{
    public GameObject winPanel;

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
    }

    public void Show()
    {
        if (winPanel != null) winPanel.SetActive(true);
    }

    public void Restart()
    {
        GameState.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
