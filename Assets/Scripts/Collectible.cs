using UnityEngine;
public class Collectible : MonoBehaviour {
 bool done;
 void OnTriggerEnter2D(Collider2D c){if(done||!c.CompareTag("Player"))return;done=true;GameBootstrap.Instance.Collect();Destroy(gameObject);}
}
