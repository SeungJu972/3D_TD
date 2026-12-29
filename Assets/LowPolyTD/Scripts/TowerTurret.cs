using UnityEngine;

namespace LowPolyTD
{
    /// <summary>
    /// Turns a tower's turret (yaw, around Y) and barrel/launcher (pitch, around local X) toward a target.
    /// Assign <see cref="target"/> from your targeting code; with no target the turret sweeps slowly.
    /// </summary>
    public class TowerTurret : MonoBehaviour
    {
        [Header("Parts (filled in by the generator)")]
        public Transform yawPart;
        public Transform pitchPart;
        public Transform firePoint;

        [Header("Aiming")]
        public Transform target;
        public float turnSpeed = 240f;
        public float minPitch = -10f;
        public float maxPitch = 30f;
        public bool idleSweep = true;

        float idleTime;

        void Update()
        {
            if (yawPart == null) return;
            float step = turnSpeed * Time.deltaTime;

            if (target != null)
            {
                Vector3 up = transform.up;
                Vector3 flat = Vector3.ProjectOnPlane(target.position - yawPart.position, up);
                if (flat.sqrMagnitude > 0.0001f)
                {
                    Quaternion want = Quaternion.LookRotation(flat, up);
                    yawPart.rotation = Quaternion.RotateTowards(yawPart.rotation, want, step);
                }

                if (pitchPart != null)
                {
                    Vector3 local = yawPart.InverseTransformDirection(target.position - pitchPart.position);
                    float pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                    pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                    Quaternion wantPitch = Quaternion.Euler(-pitch, 0f, 0f);
                    pitchPart.localRotation = Quaternion.RotateTowards(pitchPart.localRotation, wantPitch, step);
                }
            }
            else if (idleSweep)
            {
                idleTime += Time.deltaTime;
                Quaternion idle = Quaternion.Euler(0f, Mathf.Sin(idleTime * 0.6f) * 60f, 0f);
                yawPart.localRotation = Quaternion.RotateTowards(yawPart.localRotation, idle, step);
                if (pitchPart != null)
                    pitchPart.localRotation = Quaternion.RotateTowards(pitchPart.localRotation, Quaternion.identity, step);
            }
        }

        /// <summary>True when the fire point is pointing at the target within the given angle.</summary>
        public bool IsAimed(float toleranceDegrees = 5f)
        {
            if (target == null) return false;
            Transform muzzle = firePoint != null ? firePoint : (pitchPart != null ? pitchPart : yawPart);
            if (muzzle == null) return false;
            Vector3 to = target.position - muzzle.position;
            return Vector3.Angle(muzzle.forward, to) <= toleranceDegrees;
        }
    }
}
