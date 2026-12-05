using UnityEngine;

public class HistoricalClue : MonoBehaviour
{
    public int clueIndex;

    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player"))
            return;

        collected = true;

        if (GameBootstrap.Instance != null)
        {
            GameBootstrap.Instance.CollectClue(clueIndex);
        }

        gameObject.SetActive(false);
    }
}