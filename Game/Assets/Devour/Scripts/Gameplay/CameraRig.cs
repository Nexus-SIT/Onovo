using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Devour
{
    /// <summary>Third-person orbit camera over the shoulder, with collision, shake and a creator mode.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }
        public Camera Cam { get; private set; }
        public float Yaw { get; private set; }
        public bool CreatorMode;
        Transform target;
        float pitch = 12f, distance = 4.2f, shake;
        Vector3 smoothPos;

        public static CameraRig Create(Transform target)
        {
            var existing = Camera.main;
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else { go = new GameObject("Main Camera"); go.tag = "MainCamera"; go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            var rig = go.AddComponent<CameraRig>();
            rig.target = target;
            rig.Cam = go.GetComponent<Camera>();
            rig.Cam.nearClipPlane = 0.1f;
            rig.Cam.farClipPlane = QualityTiers.Current.viewDistance;
            rig.Cam.fieldOfView = 55f;
            rig.Cam.clearFlags = CameraClearFlags.Skybox;
            var data = go.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = true;
            rig.Yaw = target.eulerAngles.y;
            Instance = rig;
            return rig;
        }

        public static void Shake(float amount) { if (Instance != null) Instance.shake = Mathf.Max(Instance.shake, amount); }

        void LateUpdate()
        {
            if (target == null) return;
            if (CreatorMode)
            {
                // slow orbit in front of the character for the creator
                Yaw += Time.unscaledDeltaTime * 12f;
                var focus = target.position + Vector3.up * 1.1f;
                var rot = Quaternion.Euler(8f, target.eulerAngles.y + 180f + Mathf.Sin(Time.unscaledTime * 0.4f) * 35f, 0);
                transform.position = Vector3.Lerp(transform.position, focus - rot * Vector3.forward * 2.6f + target.right * 0.6f, 6f * Time.unscaledDeltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focus + target.right * 0.6f - transform.position), 6f * Time.unscaledDeltaTime);
                return;
            }

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (locked)
            {
                var look = GameInput.Look;
                Yaw += look.x * 2.2f;
                pitch = Mathf.Clamp(pitch - look.y * 2.2f, -30f, 65f);
                distance = Mathf.Clamp(distance - GameInput.Zoom * 0.6f, 2.2f, 9f);
            }

            var pivot = target.position + Vector3.up * 1.55f;
            smoothPos = Vector3.Lerp(smoothPos == Vector3.zero ? pivot : smoothPos, pivot, 1f - Mathf.Exp(-14f * Time.deltaTime));
            var q = Quaternion.Euler(pitch, Yaw, 0);
            Vector3 shoulder = q * new Vector3(0.45f, 0, 0);
            Vector3 desired = smoothPos + shoulder - q * Vector3.forward * distance;

            // collision against terrain and props (player is on Ignore Raycast)
            Vector3 from = smoothPos + shoulder * 0.5f;
            Vector3 dir = desired - from;
            if (Physics.SphereCast(from, 0.25f, dir.normalized, out var hit, dir.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore))
                desired = from + dir.normalized * Mathf.Max(1.3f, hit.distance - 0.1f);
            float groundY = TerrainBuilder.Height(desired.x, desired.z) + 0.4f;
            if (desired.y < groundY) desired.y = groundY;

            if (shake > 0)
            {
                desired += Random.insideUnitSphere * shake * 0.18f;
                shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 2.5f);
            }
            transform.position = desired;
            transform.rotation = q;
        }
    }

    /// <summary>Freeze a few frames on impact: makes hits feel heavy.</summary>
    public class HitStop : MonoBehaviour
    {
        static HitStop inst;
        float until;
        public static void Do(float seconds)
        {
            if (inst == null) inst = new GameObject("HitStop").AddComponent<HitStop>();
            inst.until = Time.unscaledTime + seconds;
            Time.timeScale = 0.05f;
        }
        void Update()
        {
            if (Time.timeScale < 1f && Time.unscaledTime >= until && !GameBootstrap.Paused) Time.timeScale = 1f;
        }
    }
}
