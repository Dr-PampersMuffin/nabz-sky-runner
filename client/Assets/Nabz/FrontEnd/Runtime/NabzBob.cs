using UnityEngine;

namespace Nabz.FrontEnd
{
    public class NabzBob : MonoBehaviour
    {
        Vector3 o; float t;
        void Start() { o = transform.localPosition; t = Random.value * 10f; }
        void Update() { t += Time.deltaTime; transform.localPosition = o + Vector3.up * Mathf.Sin(t * 0.35f) * 1.2f; }
    }
}
