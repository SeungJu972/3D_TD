using System.Collections.Generic;
using UnityEngine;

namespace LowPolyTD
{
    /// <summary>
    /// Simple procedural idle animations for the low-poly models (no Animator / bones needed).
    /// Each entry moves one child transform relative to its rest pose.
    /// </summary>
    public class LowPolyAnimator : MonoBehaviour
    {
        public enum Kind
        {
            Spin,   // continuous rotation: angle = (time * speed + phase) * amount  (speed in deg/s)
            Swing,  // back-and-forth rotation: sin(time * speed + phase) * amount  (amount in degrees)
            Bob,    // up/down offset: sin(...) * amount  (metres, along axis)
            Hop,    // bounce offset: |sin(...)| * amount
            Squash  // squash and stretch scale, synced with Hop when speed/phase match
        }

        [System.Serializable]
        public class Entry
        {
            public Kind kind;
            public Transform target;
            public Vector3 axis = Vector3.up;
            public float amount = 1f;
            public float speed = 1f;
            public float phase;
        }

        public List<Entry> entries = new List<Entry>();
        [Tooltip("Start each instance at a random point so a crowd of enemies does not move in lockstep.")]
        public bool randomizeStart = true;
        [Tooltip("Multiplies every entry's speed. Set it from your movement code (e.g. 0 while idle).")]
        public float speedMultiplier = 1f;

        Vector3[] restPos;
        Quaternion[] restRot;
        Vector3[] restScale;
        float time;

        void Awake()
        {
            int n = entries.Count;
            restPos = new Vector3[n];
            restRot = new Quaternion[n];
            restScale = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var t = entries[i].target;
                if (t == null) continue;
                restPos[i] = t.localPosition;
                restRot[i] = t.localRotation;
                restScale[i] = t.localScale;
            }
            time = randomizeStart ? Random.Range(0f, 10f) : 0f;
        }

        void Update()
        {
            time += Time.deltaTime * speedMultiplier;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.target == null) continue;
                float w = time * e.speed + e.phase;
                switch (e.kind)
                {
                    case Kind.Spin:
                        e.target.localRotation = restRot[i] * Quaternion.AngleAxis(w * e.amount, e.axis);
                        break;
                    case Kind.Swing:
                        e.target.localRotation = restRot[i] * Quaternion.AngleAxis(Mathf.Sin(w) * e.amount, e.axis);
                        break;
                    case Kind.Bob:
                        e.target.localPosition = restPos[i] + e.axis * (Mathf.Sin(w) * e.amount);
                        break;
                    case Kind.Hop:
                        e.target.localPosition = restPos[i] + e.axis * (Mathf.Abs(Mathf.Sin(w)) * e.amount);
                        break;
                    case Kind.Squash:
                    {
                        float s = Mathf.Abs(Mathf.Sin(w));
                        float xz = 1f + e.amount * (1f - s);
                        float y = 1f + e.amount * (2f * s - 1f);
                        e.target.localScale = Vector3.Scale(restScale[i], new Vector3(xz, y, xz));
                        break;
                    }
                }
            }
        }
    }
}
