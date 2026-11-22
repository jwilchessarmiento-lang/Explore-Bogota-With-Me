
using UnityEngine;

public class Landmark : MonoBehaviour
{
    public int questionIndex;
    public string displayName;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        GameBootstrap.Instance.SetInteractionPrompt(
            displayName, true
        );
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        GameBootstrap.Instance.SetInteractionPrompt(
            displayName, false
        );
    }

    public void Interact()
    {
        GameBootstrap.Instance.Question(
            questionIndex, displayName
        );
    }
}
