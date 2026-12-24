using System;
using System.IO;
using System.Threading.Tasks;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEditor;
using UnityEngine;
using Region = BurningTires.World.Region;

namespace BurningTires.EditorTools
{
    // The artwork behind the main menu and the loading screens. The game stages a scene (cars, place,
    // hour, weather), PlayTest photographs it (views "k0".."k4"), and Paint turns the photographs
    // into painted posters:
    //   PlayTest.Run -btPlayOut <dir>/art -btPlayShots "8:k0;9:k1;10:k2;11:k3;12:k4" -btSize 2560x1440 -bt-autodrive -bt-notraffic -bt-noblur -bt-preset Ultra
    //   KeyArt.Paint -btArt <dir>/art      -> UI/Art/menu_0..4.jpg
    public static class KeyArt
    {
        class Car { public string id; public string paint; public float along, across, yaw; public bool police; public float steer; }
        class Scene
        {
            public Region region; public RoadKind kind; public int pick; public float hour; public Weather.Kind sky; public Car[] cars;
            public Vector3 cam, look; public float fov;                    // across, up, along the road (metres)
            public Vector2 focus; public float speed; public Color dark, light; public float contrast, colour, lift = 1f; public Color rim; // the painting; the coloured light behind the cars
        }

        // the cars stand right of the middle: the menu is on the left
        static readonly Scene[] Scenes =
        {
            // rain at night, two rivals coming at the camera
            new Scene { region = Region.Downtown, kind = RoadKind.Street, hour = 21.5f, sky = Weather.Kind.Rain, cam = new Vector3(2.5f, 0.62f, 7.4f), look = new Vector3(1.75f, 1.15f, 0f), fov = 44f, rim = new Color(0.45f, 0.65f, 1f),
                cars = new[] { new Car { id = "koenix", paint = "#ff3a10", across = -0.1f, along = 1.3f, yaw = 9f, steer = -12f }, new Car { id = "gtr35", paint = "#1c62ff", across = 3.4f, along = -7.5f, yaw = -3f } },
                focus = new Vector2(0.68f, 0.42f), speed = 0.05f, lift = 1.35f, dark = new Color(0.03f, 0.06f, 0.16f), light = new Color(1f, 0.84f, 0.62f), contrast = 1.12f, colour = 1.2f },
            // sunset in the pines
            new Scene { region = Region.Highlands, kind = RoadKind.Country, hour = 18.3f, sky = Weather.Kind.Fair, cam = new Vector3(-2.2f, 0.95f, -6.6f), look = new Vector3(-0.35f, 1.5f, 6f), fov = 47f, rim = new Color(1f, 0.62f, 0.3f),
                cars = new[] { new Car { id = "huayro", paint = "#ffa012", across = 0.95f, along = 0.2f, yaw = -9f, steer = -10f }, new Car { id = "mclarin", paint = "#f0f1f4", across = 1.3f, along = 15f, yaw = -3f } },
                focus = new Vector2(0.72f, 0.42f), speed = 0.06f, lift = 1.4f, dark = new Color(0.14f, 0.06f, 0.14f), light = new Color(1f, 0.8f, 0.52f), contrast = 1.08f, colour = 1.1f },
            // two muscle cars in the canyon
            new Scene { region = Region.Canyon, kind = RoadKind.Country, hour = 17.1f, sky = Weather.Kind.Fair, cam = new Vector3(2.9f, 1.25f, 7.4f), look = new Vector3(1.75f, 1.0f, 0f), fov = 46f, rim = new Color(1f, 0.8f, 0.5f),
                cars = new[] { new Car { id = "mustong", paint = "#d4141c", across = 0.1f, along = 0.9f, yaw = 17f, steer = -22f }, new Car { id = "hellkat", paint = "#202329", across = 3.6f, along = -10f, yaw = 12f } },
                focus = new Vector2(0.67f, 0.42f), speed = 0.06f, lift = 1.0f, dark = new Color(0.14f, 0.06f, 0.05f), light = new Color(1f, 0.87f, 0.62f), contrast = 1.12f, colour = 1.12f },
            // the police on somebody's tail
            new Scene { region = Region.OldTown, kind = RoadKind.Avenue, hour = 21.8f, sky = Weather.Kind.Rain, cam = new Vector3(2.7f, 0.68f, 8.2f), look = new Vector3(1.8f, 1.25f, 0f), fov = 43f, rim = new Color(0.4f, 0.5f, 1f),
                cars = new[] { new Car { id = "porshe918", paint = "#4a515c", across = 0.1f, along = 1.4f, yaw = -10f, steer = 14f }, new Car { id = "mustong", police = true, across = 4.0f, along = -6.5f, yaw = -5f }, new Car { id = "mustong", police = true, across = -3.0f, along = -9f, yaw = 4f } },
                focus = new Vector2(0.66f, 0.42f), speed = 0.05f, lift = 1.35f, dark = new Color(0.05f, 0.04f, 0.17f), light = new Color(0.85f, 0.9f, 1f), contrast = 1.14f, colour = 1.25f },
            // dusk at the container terminal
            new Scene { region = Region.Harbour, kind = RoadKind.Avenue, hour = 19.0f, sky = Weather.Kind.Cloudy, cam = new Vector3(-2.3f, 0.8f, -6.2f), look = new Vector3(-0.5f, 1.5f, 5f), fov = 48f, rim = new Color(1f, 0.55f, 0.35f),
                cars = new[] { new Car { id = "aventadoor", paint = "#6a22f0", across = 0.85f, along = 0.5f, yaw = -13f, steer = -12f }, new Car { id = "corvet", paint = "#ffd21a", across = -1.9f, along = 12f, yaw = 2f } },
                focus = new Vector2(0.7f, 0.42f), speed = 0.05f, lift = 1.45f, dark = new Color(0.07f, 0.05f, 0.17f), light = new Color(1f, 0.76f, 0.56f), contrast = 1.08f, colour = 1.12f },
        };

        static int staged = -1; static float since; static GameObject root;

        // sets a scene up; true once its part of the world is there and the picture can be taken
        public static bool Stage(int n)
        {
            var S = Scenes[n]; var W = CityLayout.Get(); var cam = Camera.main; var gm = Game.GameManager.Instance; var st = WorldStream.Instance;
            var (e, s) = Road(S); var d2 = e.Dir(s); var f = new Vector3(d2.x, 0f, d2.y).normalized; var r = new Vector3(f.z, 0f, -f.x); Vector3 at = e.At(s);
            Vector3 P(float across, float up, float along) { var c = e.At(s + along); var q = at + f * along + r * across; q.y = c.y + up; return q; }
            var eye = P(S.cam.x, S.cam.y, S.cam.z);
            if (staged != n)
            {
                staged = n; since = Time.realtimeSinceStartup; if (root) UnityEngine.Object.DestroyImmediate(root); root = new GameObject("Key art");
                var chase = cam.GetComponent<CameraRig.ChaseCamera>(); if (chase) chase.enabled = false; if (gm.player) gm.player.gameObject.SetActive(false); if (Pedestrians.Instance) Pedestrians.Instance.enabled = false;
                if (Weather.Instance) Weather.Instance.Hold(S.sky); gm.Hour = S.hour; DayNight.Instance?.Apply(S.hour, true);
                foreach (var c in S.cars)
                {
                    var spec = gm.roster.Get(c.id); var p = P(c.across, 0f, c.along); var nose = P(c.across, 0f, c.along + 1.2f) - P(c.across, 0f, c.along - 1.2f);
                    var go = UnityEngine.Object.Instantiate(spec.prefab, p + Vector3.up * 0.02f, Quaternion.LookRotation(Quaternion.Euler(0, c.yaw, 0) * nose), root.transform);
                    foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>()) if (!(mb is CarLights)) mb.enabled = false; go.GetComponent<Rigidbody>().isKinematic = true; foreach (var k in go.GetComponentsInChildren<Collider>()) k.enabled = false;
                    var lg = go.GetComponentInChildren<LODGroup>(); if (lg) lg.ForceLOD(0); ColorUtility.TryParseHtmlString(c.paint ?? "#0f1217", out var paint);
                    Game.CarAppearance.Apply(go, paint, c.police ? new Color(0.79f, 0.8f, 0.82f) : gm.roster.rimColors[0], new Color(0.82f, 0.09f, 0.09f), null);
                    var l = go.GetComponent<CarLights>(); if (l) { l.headlights = true; l.castLight = true; }
                    foreach (var t in go.GetComponentsInChildren<Transform>()) if (t.name == "Wheel FL" || t.name == "Wheel FR") t.localRotation = Quaternion.Euler(0, c.steer, 0) * t.localRotation;
                    if (c.police) { var bar = UnityEngine.Object.Instantiate(gm.lightBarPrefab, go.transform).GetComponent<LightBar>(); var B = spec.body; bar.transform.localPosition = new Vector3(0, B.roofHeight + 0.01f, -B.length * 0.5f + (B.uRR + B.uRF) * 0.5f * B.length); bar.on = true; }
                }
                // studio lights: a soft key from the camera's side and a coloured one from behind
                void Lamp(Vector3 p, Vector3 to, Color c, float power, float angle) { var l = new GameObject("Lamp", typeof(Light)).GetComponent<Light>(); l.transform.SetParent(root.transform); l.transform.position = p; l.transform.LookAt(to); l.type = angle > 170f ? LightType.Point : LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.4f; l.range = 26f; l.color = c; l.intensity = power; l.renderMode = LightRenderMode.ForcePixel; }
                var hero = P(S.cars[0].across, 0.6f, S.cars[0].along); float side = Mathf.Sign(S.cam.z); bool dim = S.hour > 18f; Lamp(P(S.cam.x - side * 2.5f, 3.6f, S.cam.z), hero, new Color(1f, 0.95f, 0.88f), dim ? 34f : 30f, 38f); Lamp(P(S.cars[0].across - side * 3.4f, 2.6f, S.cars[0].along - side * 4.5f), hero, S.rim, dim ? 46f : 40f, 60f);
                foreach (var c in S.cars) if (c.police) { Lamp(P(c.across - 0.5f, 1.9f, c.along + 0.6f), hero, new Color(1f, 0.05f, 0.03f), 12f, 180f); Lamp(P(c.across + 0.5f, 1.9f, c.along + 0.6f), hero, new Color(0.05f, 0.15f, 1f), 18f, 180f); }
                Debug.Log($"[BurningTires] key art {n}: {S.region} {S.kind} at {at}");
            }
            gm.Hour = S.hour; cam.transform.position = eye; cam.transform.LookAt(P(S.look.x, S.look.y, S.look.z)); cam.fieldOfView = S.fov; if (st) st.Aim(eye);
            float wait = Time.realtimeSinceStartup - since; if (st && st.Ready(eye, 420f) < 1f && wait < 60f) { ready = Time.realtimeSinceStartup; return false; } return wait > 5f && Time.realtimeSinceStartup - ready > 3f;
        }
        static float ready;

        // a long straight road of that kind in that region
        static (CityLayout.Edge, float) Road(Scene S)
        {
            var W = CityLayout.Get(); CityLayout.Edge best = null; float bs = 0f, bv = -1e9f; int skip = S.pick; var used = new System.Collections.Generic.List<CityLayout.Edge>();
            for (int k = 0; k <= skip; k++)
            {
                best = null; bv = -1e9f;
                foreach (var e in W.edges)
                {
                    if (e.region != S.region || e.kind != S.kind || e.bridge || e.len < 60f || used.Contains(e)) continue; float s = e.len * 0.5f; var a = e.Dir(s); float bend = 0f, slope = 0f;
                    for (float t = 6f; t < 42f; t += 6f) { bend = Mathf.Max(bend, Vector2.Angle(a, e.Dir(Mathf.Min(e.len, s + t))), Vector2.Angle(a, e.Dir(Mathf.Max(0f, s - t)))); slope = Mathf.Max(slope, Mathf.Abs(e.At(s + t).y - e.At(s - t).y) / (2f * t)); }
                    float v = Mathf.Min(e.len, 220f) - bend * 9f - slope * 700f; if (v > bv) { bv = v; best = e; bs = s; }
                }
                used.Add(best);
            }
            return (best, bs);
        }

        // ------------------------------------------------------------ painting
        public static void Paint()
        {
            var a = Environment.GetCommandLineArgs(); string from = a[Array.IndexOf(a, "-btArt") + 1]; Directory.CreateDirectory("Assets/BurningTires/UI/Art");
            for (int i = 0; i < Scenes.Length; i++)
            {
                if (!File.Exists($"{from}_{i}.png")) continue; var t = new Texture2D(2, 2, TextureFormat.RGB24, false); t.LoadImage(File.ReadAllBytes($"{from}_{i}.png"));
                var o = Poster(t, Scenes[i], i); File.WriteAllBytes($"Assets/BurningTires/UI/Art/menu_{i}.jpg", o.EncodeToJPG(92)); UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(o); Debug.Log("[BurningTires] painted menu_" + i);
            }
            AssetDatabase.Refresh();
        }

        const int W0 = 1920, H0 = 1080;
        static Texture2D Poster(Texture2D src, Scene S, int seed)
        {
            // 1: to size, with the rush of speed away from the cars
            var px = src.GetPixels(); int sw = src.width, sh = src.height; var img = new Vector3[W0 * H0]; float fx = S.focus.x * sw, fy = S.focus.y * sh;
            Vector3 At(float x, float y) { x = Mathf.Clamp(x, 0, sw - 1.001f); y = Mathf.Clamp(y, 0, sh - 1.001f); int i = (int)x, j = (int)y; x -= i; y -= j; var c = Color.Lerp(Color.Lerp(px[j * sw + i], px[j * sw + i + 1], x), Color.Lerp(px[(j + 1) * sw + i], px[(j + 1) * sw + i + 1], x), y); return new Vector3(c.r, c.g, c.b); }
            Parallel.For(0, H0, y => { for (int x = 0; x < W0; x++)
            {
                float u = (x + 0.5f) * sw / W0, v = (y + 0.5f) * sh / H0, dx = (u - fx) / sw, dy = (v - fy) / sh; float far = Mathf.Sqrt(dx * dx * 1.6f + dy * dy * 4.5f); float k = S.speed * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.34f, 0.85f, far));
                var c = Vector3.zero; const int N = 14; for (int i = 0; i < N; i++) { float m = 1f - k * i / (N - 1f); c += At(fx + (u - fx) * m, fy + (v - fy) * m); } img[y * W0 + x] = c / N;
            } });
            // 2: brushwork: every dab takes the calmest side of its surroundings (Kuwahara), finer on the cars
            for (int i = 0; i < img.Length; i++) { var c = img[i] * S.lift; float l = Lum(c); img[i] = c / (1f + 0.16f * l * l); }
            var brush = Dabs(Dabs(img, S, 7f), S, 4f);
            // 3: glow of the bright parts, with long horizontal streaks
            var glow = new Vector3[W0 * H0]; Parallel.For(0, W0 * H0, i => { var c = brush[i]; float l = Lum(c); glow[i] = c * Mathf.Clamp01((l - 0.62f) * 2.4f); }); var streak = Blur(glow, 110, 1); glow = Blur(glow, 22, 22);
            var o = new Color[W0 * H0]; var rnd = new System.Random(seed + 5); float ox = (float)rnd.NextDouble() * 90f;
            Parallel.For(0, H0, y => { for (int x = 0; x < W0; x++)
            {
                int i = y * W0 + x; var c = Vector3.Lerp(brush[i], img[i], 0.08f);
                // inked edges
                float gx = Lum(brush[y * W0 + Mathf.Min(W0 - 1, x + 1)]) - Lum(brush[y * W0 + Mathf.Max(0, x - 1)]), gy = Lum(brush[Mathf.Min(H0 - 1, y + 1) * W0 + x]) - Lum(brush[Mathf.Max(0, y - 1) * W0 + x]); float ink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.42f, Mathf.Sqrt(gx * gx + gy * gy))); c *= 1f - 0.5f * ink;
                c += glow[i] * 0.55f + Vector3.Scale(streak[i], new Vector3(S.light.r, S.light.g, S.light.b)) * 0.5f;
                // two-tone light, contrast and colour
                float l = Lum(c); c = Vector3.LerpUnclamped(Vector3.one * l, c, S.colour); float sh1 = Mathf.Clamp01(1f - l * 2.2f), hi = Mathf.Clamp01(l * 1.3f - 0.3f);
                c += new Vector3(S.dark.r, S.dark.g, S.dark.b) * (0.55f * sh1); c = Vector3.Lerp(c, Vector3.Scale(c, new Vector3(S.light.r, S.light.g, S.light.b)) * 1.12f, hi * 0.6f); c = (c - Vector3.one * 0.42f) * S.contrast + Vector3.one * 0.44f;
                // canvas: strokes and a little grain
                float st = Mathf.PerlinNoise(ox + (x + y * 0.5f) * 0.012f, ox + (y - x * 0.35f) * 0.11f) - 0.5f, gr = Mathf.PerlinNoise(x * 0.71f, y * 0.71f) - 0.5f; c *= 1f + st * 0.085f + gr * 0.05f;
                float vx = (x / (float)W0 - 0.56f) * 1.25f, vy = y / (float)H0 - 0.5f; c *= 1f - 0.55f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 1.05f, Mathf.Sqrt(vx * vx + vy * vy)));
                o[i] = new Color(Mathf.Clamp01(c.x), Mathf.Clamp01(c.y), Mathf.Clamp01(c.z));
            } });
            var t = new Texture2D(W0, H0, TextureFormat.RGB24, false); t.SetPixels(o); t.Apply(); return t;
        }

        static float Lum(Vector3 c) => c.x * 0.299f + c.y * 0.587f + c.z * 0.114f;

        static Vector3[] Dabs(Vector3[] a, Scene S, float size)
        {
            var o = new Vector3[a.Length]; const int Sides = 8;
            Parallel.For(0, H0, y =>
            {
                var sum = new Vector3[Sides]; var sq = new float[Sides]; var n = new float[Sides];
                for (int x = 0; x < W0; x++)
                {
                    float dx = x / (float)W0 - S.focus.x, dy = (y / (float)H0 - S.focus.y) * 1.5f; int R = Mathf.RoundToInt(size * Mathf.Lerp(0.55f, 1.25f, Mathf.InverseLerp(0.12f, 0.6f, Mathf.Sqrt(dx * dx + dy * dy))));
                    Array.Clear(sum, 0, Sides); Array.Clear(sq, 0, Sides); Array.Clear(n, 0, Sides);
                    for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++)
                    {
                        int d = i * i + j * j; if (d > R * R + 1) continue; var c = a[Mathf.Clamp(y + j, 0, H0 - 1) * W0 + Mathf.Clamp(x + i, 0, W0 - 1)]; float l = Lum(c);
                        if (d == 0) { for (int k = 0; k < Sides; k++) { sum[k] += c; sq[k] += l * l; n[k] += 1f; } continue; }
                        int q = (i > 0 ? 1 : 0) | (j > 0 ? 2 : 0) | (Mathf.Abs(i) > Mathf.Abs(j) ? 4 : 0); sum[q] += c; sq[q] += l * l; n[q] += 1f;
                    }
                    var t = Vector3.zero; float w = 0f; for (int k = 0; k < Sides; k++) { if (n[k] < 1f) continue; var m = sum[k] / n[k]; float lm = Lum(m), var = Mathf.Max(0f, sq[k] / n[k] - lm * lm); float g = 1f / (1f + Mathf.Pow(var * 2600f, 3f)); g = Mathf.Max(g, 1e-6f); t += m * g; w += g; }
                    o[y * W0 + x] = t / w;
                }
            });
            return o;
        }

        // box blur, three times over
        static Vector3[] Blur(Vector3[] a, int rx, int ry)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                var b = new Vector3[a.Length]; var s1 = a; Parallel.For(0, H0, y => { var s = Vector3.zero; for (int x = -rx; x <= rx; x++) s += s1[y * W0 + Mathf.Clamp(x, 0, W0 - 1)]; for (int x = 0; x < W0; x++) { b[y * W0 + x] = s / (2 * rx + 1); s += s1[y * W0 + Mathf.Min(W0 - 1, x + rx + 1)] - s1[y * W0 + Mathf.Max(0, x - rx)]; } });
                var c = new Vector3[a.Length]; Parallel.For(0, W0, x => { var s = Vector3.zero; for (int y = -ry; y <= ry; y++) s += b[Mathf.Clamp(y, 0, H0 - 1) * W0 + x]; for (int y = 0; y < H0; y++) { c[y * W0 + x] = s / (2 * ry + 1); s += b[Mathf.Min(H0 - 1, y + ry + 1) * W0 + x] - b[Mathf.Max(0, y - ry) * W0 + x]; } }); a = c;
            }
            return a;
        }
    }
}
