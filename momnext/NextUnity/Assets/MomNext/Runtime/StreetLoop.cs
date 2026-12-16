using UnityEngine;

namespace MomNext
{
    /// Street chunks leapfrog ahead of the runner, so a 90 s run never needs 1.5 km of scene in memory.
    public sealed class StreetLoop : MonoBehaviour
    {
        public Transform Runner;
        public float ChunkLength = 30f;
        void LateUpdate()
        {
            if (Runner == null) return;
            int n = transform.childCount;
            for (int i = 0; i < n; i++)
            {
                var c = transform.GetChild(i);
                if (c.position.z + ChunkLength < Runner.position.z - 14f)
                    c.position += new Vector3(0, 0, n * ChunkLength);
            }
        }
    }
}
