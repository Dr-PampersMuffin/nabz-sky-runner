using UnityEngine;

namespace Nabz.FrontEnd
{
    public class NabzBillboard : MonoBehaviour
    {
        public bool yOnly;
        void LateUpdate()
        {
            var c = Camera.main; if (!c) return;
            Vector3 d = transform.position - c.transform.position;
            if (yOnly) d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
