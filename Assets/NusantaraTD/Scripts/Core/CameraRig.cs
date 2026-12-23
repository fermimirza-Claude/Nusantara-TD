using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Kamera miring khas tower defense: geser (drag), zoom (cubit / scroll), getar.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        public Vector3 focus;
        public float pitch = 55f, yaw = 0f, dist = 18f;
        public float minDist = 8f, maxDist = 22f;
        public Vector2 bounds = new Vector2(11, 6.5f);
        float shake;
        public bool orbit;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        public void Fit(float mapW, float mapH)
        {
            bounds = new Vector2(mapW * 0.5f, mapH * 0.5f);
            float vfov = cam.fieldOfView * Mathf.Deg2Rad;
            float hfov = 2f * Mathf.Atan(Mathf.Tan(vfov / 2f) * cam.aspect);
            float needW = (mapW * 0.5f + 0.6f) / Mathf.Tan(hfov / 2f);
            float needH = (mapH * 0.5f + 1.2f) / Mathf.Tan(vfov / 2f) * 1.05f;
            maxDist = Mathf.Max(needW, needH * 0.85f);
            minDist = maxDist * 0.5f;
            dist = maxDist;
            focus = new Vector3(0, 0, -0.6f);
        }

        public void Shake(float s) { if (Cinema.Motion) shake = Mathf.Max(shake, s); }

        public void Pan(Vector2 screenDelta)
        {
            float k = dist * 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
            Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            focus -= right * screenDelta.x * k + fwd * screenDelta.y * k * 1.25f;
            ClampFocus();
        }

        public void Zoom(float factor)
        {
            dist = Mathf.Clamp(dist * factor, minDist, maxDist);
            ClampFocus();
        }

        void ClampFocus()
        {
            float z = 1f - (dist - minDist) / Mathf.Max(0.01f, maxDist - minDist); // 0 = jauh, 1 = dekat
            focus.x = Mathf.Clamp(focus.x, -bounds.x * z, bounds.x * z);
            focus.z = Mathf.Clamp(focus.z, -bounds.y * z - 0.6f, bounds.y * z);
        }

        void LateUpdate()
        {
            if (orbit) yaw += Time.unscaledDeltaTime * 3f;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            // sinematik boss: mendekat ke boss lalu kembali ke posisi pemain (focus & dist pemain tidak diubah)
            float cw = orbit ? 0f : Cinema.Weight;
            Vector3 f = cw > 0f ? Vector3.Lerp(focus, Cinema.Focus, cw) : focus;
            float d = cw > 0f ? Mathf.Lerp(dist, minDist * 0.85f, cw) : dist;
            Vector3 p = f - rot * Vector3.forward * d;
            if (shake > 0)
            {
                p += Random.insideUnitSphere * shake * 0.4f;
                shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 1.5f);
            }
            transform.SetPositionAndRotation(p, rot);
            PostFx.Focus(d);
        }

        public bool ScreenToGround(Vector2 screen, out Vector3 world)
        {
            var ray = cam.ScreenPointToRay(screen);
            world = Vector3.zero;
            if (Mathf.Abs(ray.direction.y) < 0.0001f) return false;
            float t = -ray.origin.y / ray.direction.y;
            if (t < 0) return false;
            world = ray.origin + ray.direction * t;
            return true;
        }
    }
}
