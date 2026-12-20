using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace Devour
{
    /// <summary>
    /// Automated visual + performance check. Launch the player with
    ///   -devourCapture /some/folder
    /// It flies through fixed shots, saves PNGs and an fps report, then quits.
    /// </summary>
    public class CaptureMode : MonoBehaviour
    {
        public static bool Active { get; private set; }
        string dir;
        readonly StringBuilder report = new StringBuilder();

        public static bool TryStart(GameBootstrap boot)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-devourCapture")
                {
                    var c = boot.gameObject.AddComponent<CaptureMode>();
                    c.dir = args[i + 1];
                    Active = true;
                    Directory.CreateDirectory(c.dir);
                    return true;
                }
            return false;
        }

        IEnumerator Start()
        {
            yield return null;
            GameBootstrap.Instance.Title.ForceClose();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-devourUncapped") >= 0)
            {
                Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            }
            var rig = CameraRig.Instance;
            var cam = rig.Cam;
            var player = PlayerController.Instance;
            player.Health.damageTakenMultiplier = 0f; // the screenshots need him alive
            report.AppendLine($"GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsMemorySize} MB)");
            report.AppendLine($"Quality tier: {QualityTiers.Current.name}  Resolution: {Screen.width}x{Screen.height}  targetFps: {Application.targetFrameRate}");
            yield return new WaitForSeconds(2f);

            // 1. gameplay camera behind the hero (the reference's framing)
            yield return Shot("01_hero_gameplay", null, null);

            // 1b. character showcase: running (side view), mid-swing, front close-up
            rig.enabled = false;
            GameInput.SimMove = new Vector2(0, 1);
            yield return new WaitForSeconds(1.2f);
            var pr = player.transform;
            yield return Shot("11_run_side", pr.position + pr.right * 3.2f + Vector3.up * 1.3f + pr.forward * 1.5f, pr.position + Vector3.up * 1f, true);
            GameInput.SimSprint = true;
            yield return new WaitForSeconds(0.8f);
            yield return Shot("12_sprint_side", pr.position + pr.right * 3.2f + Vector3.up * 1.3f + pr.forward * 2f, pr.position + Vector3.up * 1f, true);
            GameInput.SimSprint = false; GameInput.SimMove = Vector2.zero;
            yield return new WaitForSeconds(0.6f);
            player.DebugAttack(false);
            yield return new WaitForSeconds(0.22f);
            yield return Shot("13_slash_A", pr.position + pr.right * 2.6f + pr.forward * 1.2f + Vector3.up * 1.4f, pr.position + Vector3.up * 1.1f, true);
            yield return new WaitForSeconds(0.9f);
            player.DebugAttack(true);
            yield return new WaitForSeconds(0.45f);
            yield return Shot("14_heavy", pr.position - pr.right * 2.6f + pr.forward * 1.5f + Vector3.up * 1.4f, pr.position + Vector3.up * 1.1f, true);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("15_front", pr.position + pr.forward * 2.2f + Vector3.up * 1.6f, pr.position + Vector3.up * 1.2f, false);

            // 2. close-up of the hat and robe
            var p = player.transform.position;
            yield return Shot("02_hero_closeup", p + player.transform.rotation * new Vector3(0.9f, 2.0f, -1.4f), p + Vector3.up * 1.4f);

            // 3. waterfall and pond with the arching tree
            var pond = new Vector3(TerrainBuilder.PondCentre.x, TerrainBuilder.PondLevel, TerrainBuilder.PondCentre.y);
            yield return Shot("03_waterfall", pond + new Vector3(14f, 6f, -22f), pond + new Vector3(0, 6f, 8f));

            // 4. river close to the water
            float rz = 20f;
            var river = new Vector3(TerrainBuilder.RiverX(rz), TerrainBuilder.WaterLevel(rz), rz);
            yield return Shot("04_river", river + new Vector3(5f, 2.2f, -6f), river + new Vector3(-1f, 0, 6f));

            // 5. wide valley with mountains
            yield return Shot("05_valley_wide", new Vector3(30f, 22f, -60f), new Vector3(-10f, 5f, 40f));

            // 6. burned village and the family charms
            var v = TerrainBuilder.Ground(TerrainBuilder.VillageCentre.x, TerrainBuilder.VillageCentre.y);
            yield return Shot("06_village", v + new Vector3(-9f, 3.5f, -9f), v + Vector3.up);

            // 7. combat: a Gloomling and a Thornboar in front of the hero
            rig.enabled = true;
            var fwd = player.transform.forward;
            var g = EnemyAI.Spawn(EnemyDef.Gloomling, TerrainBuilder.Ground(p.x + fwd.x * 3f, p.z + fwd.z * 3f));
            EnemyAI.Spawn(EnemyDef.Thornboar, TerrainBuilder.Ground(p.x + fwd.x * 6f + 2f, p.z + fwd.z * 6f));
            yield return new WaitForSeconds(0.6f);
            player.Body.Play(HumanoidAction.LightAttack, 0.42f);
            yield return new WaitForSeconds(0.2f);
            GlyphParticles.Burst(player.Body.WeaponTip.position, new Color(0.45f, 0.75f, 1f), 40, 3f, 0.11f, GlyphSet.Strokes, 0.2f, 0.45f);
            yield return Shot("07_combat", null, null);

            // 8. devour stream
            g.Health.Damage(9999, p);
            yield return new WaitForSeconds(0.5f);
            player.Body.Play(HumanoidAction.Devour, 999f);
            var stream = GlyphParticles.Create("DevourStream", null, g.Center, new GlyphParticles.Spec
            {
                set = GlyphSet.Digits, color = AsciiMaterials.Palette.Abyss, rate = 90, lifetime = 0.45f, speed = 6f, size = 0.12f,
                loop = true, world = true, shape = ParticleSystemShapeType.Cone, radius = 0.4f, intensity = 3.5f, maxParticles = 200
            });
            stream.transform.rotation = Quaternion.LookRotation(player.Center - g.Center);
            g.SetDevourProgress(0.5f);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("08_devour", null, null);
            player.Body.Play(HumanoidAction.None, 0);

            // 9. rain
            WeatherSystem.Instance.ToggleForced();
            yield return new WaitForSeconds(4.5f);
            yield return Shot("09_rain", null, null);

            // 10. creator view
            GameBootstrap.Instance.Creator.Show();
            yield return new WaitForSeconds(2f);
            yield return Shot("10_creator", null, null);
            GameBootstrap.Instance.Creator.Hide(false);

            File.WriteAllText(Path.Combine(dir, "report.txt"), report.ToString());
            Application.Quit();
        }

        IEnumerator Shot(string name, Vector3? pos, Vector3? look, bool instant = false)
        {
            var cam = CameraRig.Instance.Cam;
            if (pos.HasValue)
            {
                cam.transform.position = pos.Value;
                cam.transform.rotation = Quaternion.LookRotation(look.Value - pos.Value);
            }
            if (instant)   // action shots: grab the frame now, no settling or fps sampling
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
                yield return null;
                yield break;
            }
            // let particles/streaming settle, then measure fps over 1.5 s
            yield return new WaitForSeconds(0.4f);
            int frames = 0; float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 1.5f) { frames++; yield return null; }
            float fps = frames / (Time.realtimeSinceStartup - t0);
            report.AppendLine($"{name}: {fps:0.0} fps");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null;
            yield return null;
        }
    }
}
