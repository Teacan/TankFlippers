using UnityEngine;

namespace TF
{
    /// <summary>A terrarium: an ordinary tank (glass, floor, back wall, slots) with a mesh lid instead of water. The back half of the lid
    /// carries lamps and light bars, the front half swings up while somebody works inside. The front looks like two sliding doors with
    /// pulls, a lock and a strip of vents. The parts are Blender models (Tools/blender, p_gear.py).</summary>
    public partial class TankView
    {
        public bool Land => spec.water == Water.Land;
        Transform lidFlap;
        float lidOpen, lidHold;
        Light heat;
        float heatWant, heatShown;
        Color heatCol;
        int mister;
        float mistT;
        const float LidH = 0.006f;

        void BuildTerra()
        {
            var s = spec.size;
            float topY = glassBottom + s.y + 0.02f, w = s.x + 0.028f, d = s.z + 0.028f;
            Color32 fr = Mats.C32("24262b"), fr2 = FrameColor(0);
            Mesh Lid(float depth, float z0)
            {
                // a frame filled with mesh tiles
                var mb = new MB { keepFlush = true };
                const float b = 0.013f, h = LidH * 1.9f;
                mb.RoundBox(new Vector3(0, h * 0.5f, z0 + b * 0.5f), new Vector3(w, h, b), 0.003f, fr, 1);
                mb.RoundBox(new Vector3(0, h * 0.5f, z0 + depth - b * 0.5f), new Vector3(w, h, b), 0.003f, fr, 1);
                foreach (float e in new[] { -1f, 1f })
                    mb.RoundBox(new Vector3(e * (w - b) * 0.5f, h * 0.5f, z0 + depth * 0.5f), new Vector3(b, h, depth - b * 2f), 0.003f, fr,
                        1);
                int cx = Mathf.Max(1, Mathf.CeilToInt(w / 0.62f));
                for (int i = 1; i < cx; i++)
                    mb.RoundBox(new Vector3((i / (float)cx - 0.5f) * w, h * 0.5f, z0 + depth * 0.5f),
                        new Vector3(b * 0.8f, h, depth - b * 2f), 0.003f, fr, 1);
                float iw = w - b * 2f, id = depth - b * 2f;
                int nx = Mathf.Max(1, Mathf.RoundToInt(iw / 0.1f)), nz = Mathf.Max(1, Mathf.RoundToInt(id / 0.1f));
                var mesh = BlendArt.Mesh("TLidMesh");
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                    mb.Append(mesh, Matrix4x4.TRS(new Vector3(((i + 0.5f) / nx - 0.5f) * iw, 0.002f, z0 + b + (j + 0.5f) / nz * id),
                        Quaternion.identity, new Vector3(iw / nx / 0.1f, 1f, id / nz / 0.1f)), White);
                return mb.ToMesh("lid");
            }
            float back = d * 0.5f; // (the fixed half)
            var fixedHalf = Mats.MakeObj("LidBack", Lid(back, 0), Mats.Vertex, transform);
            fixedHalf.transform.localPosition = new Vector3(0, topY, -d * 0.5f);
            lidFlap = new GameObject("LidHinge").transform;
            lidFlap.SetParent(transform, false);
            lidFlap.localPosition = new Vector3(0, topY, -d * 0.5f + back + 0.001f);
            Mats.MakeObj("LidFront", Lid(d - back - 0.001f, 0), Mats.Vertex, lidFlap);
            if (shaped) return;
            // the doors: two overlapping panes, their pulls, a lock at the bottom, vents along the top, a gauge in the corner
            {
                var mb = new MB { keepFlush = true };
                float z = s.z * 0.5f + 0.0125f, mid = glassBottom + s.y * 0.52f, k = Mathf.Clamp(s.y / 0.5f, 0.85f, 1.35f);
                Color32 edge = new Color32(176, 214, 206, 255);
                mb.Box(new Vector3(-0.012f, glassBottom + s.y * 0.5f - 0.018f, z), new Vector3(0.0022f, s.y - 0.04f, 0.0022f), edge);
                mb.Box(new Vector3(0.012f, glassBottom + s.y * 0.5f - 0.018f, z), new Vector3(0.0022f, s.y - 0.04f, 0.0022f), edge);
                BlendArt.Put(mb, "TDoorPull", new Vector3(-0.036f, mid, z), Quaternion.identity, k);
                BlendArt.Put(mb, "TDoorPull", new Vector3(0.036f, mid, z), Quaternion.identity, k);
                BlendArt.Put(mb, "TLock", new Vector3(0, glassBottom + 0.017f, z), Quaternion.identity, 1f);
                int nv = Mathf.Max(3, Mathf.RoundToInt(s.x / 0.1f));
                for (int i = 0; i < nv; i++)
                    mb.Append(BlendArt.Mesh("TVent"),
                        Matrix4x4.TRS(new Vector3(((i + 0.5f) / nv - 0.5f) * s.x, glassBottom + s.y - 0.017f, z - 0.001f),
                            Quaternion.identity, new Vector3(s.x / nv / 0.1f, 1f, 1f)), White);
                BlendArt.Put(mb, "TGauge", new Vector3(s.x * 0.5f - 0.05f * k, glassBottom + s.y - 0.036f - 0.032f * k, z),
                    Quaternion.identity, k);
                // (the rail)
                mb.RoundBox(new Vector3(0, glassBottom + 0.003f, z + 0.002f), new Vector3(s.x, 0.006f, 0.008f), 0.002f, fr2, 1);
                Mats.MakeObj("Doors", mb.ToMesh("doors"), Mats.Vertex, transform);
            }
        }

        static readonly Color32 White = new Color32(255, 255, 255, 255);

        /// <summary>Lamps on the lid, light bars across it, rain nozzles over the back glass.</summary>
        void TerraSlots()
        {
            var s = spec.size;
            float topY = glassBottom + s.y + 0.02f + LidH * 1.9f;
            float hx = s.x > 0.8f ? s.x * 0.29f : s.x * 0.24f;
            slots[(int)EquipType.Heater].localPosition = new Vector3(hx, topY, -s.z * 0.25f + 0.02f);
            slots[(int)EquipType.Heater].localScale = Vector3.one * Mathf.Clamp(s.z / 0.45f, 0.9f, 1.35f);
            slots[(int)EquipType.Light].localPosition = new Vector3(0, topY, s.z * 0.02f - Mathf.Min(0.06f, s.z * 0.12f));
            slots[(int)EquipType.Light].localScale = new Vector3(s.x + 0.02f, 1f, Mathf.Clamp(s.z / 0.45f, 0.8f, 1.6f));
            // (a light bar on the hinge line and a lamp behind it would collide: the bar moves to the front of the fixed half, the lamp to
            // its back)
            slots[(int)EquipType.Heater].localPosition =
                new Vector3(hx, topY, -s.z * 0.5f + 0.092f * slots[(int)EquipType.Heater].localScale.x);
            slots[(int)EquipType.Filter].localPosition = new Vector3(-s.x * 0.5f + Mathf.Min(0.16f, s.x * 0.2f),
                glassBottom + s.y - 0.105f, -s.z * 0.5f - 0.05f);
            // (the pump of a vivarium's pool)
            slots[(int)EquipType.AirPump].localPosition = new Vector3(s.x * 0.5f - 0.075f, glassBottom + s.y - 0.105f, -s.z * 0.5f - 0.05f);
        }

        /// <summary>A working heat lamp (tier 1..3, 0 = none).</summary>
        public void SetHeat(int tier, bool glow)
        {
            heatWant = tier <= 0 ? 0 : glow ? 1f : 0.35f;
            heatCol = tier == 3 ? new Color(1f, 0.86f, 0.58f) : tier == 2 ? new Color(1f, 0.42f, 0.2f) : new Color(1f, 0.66f, 0.34f);
        }

        /// <summary>The rain system that is running (0 = none): it fogs now and then.</summary>
        public void SetMister(int tier) { mister = tier; }
        /// <summary>Someone opened the lid for a moment (feeding, letting an animal in).</summary>
        public void HoldLid(float secs) { lidHold = Mathf.Max(lidHold, secs); }

        void UpdateTerra()
        {
            float dt = Time.deltaTime;
            lidHold -= dt;
            bool open = lidHold > 0 || glassFade > 0.05f;
            if (!open) foreach (var np in NetPlayer.All)
                if (np != null && np.toolEngaged && np.tool != (int)ToolId.Sponge && InsideTank(np.AimPoint, -0.02f))
                {
                    open = true;
                    break;
                }
            if (!open && Feeding.At(index) is Feeding fd && fd != null && fd.Shaking) open = true;
            if (open != lidWasOpen)
            {
                lidWasOpen = open;
                if (lidOpen > 0.02f && lidOpen < 0.98f || Application.isPlaying)
                    Sfx.At(SfxId.Clack, transform.TransformPoint(new Vector3(0, glassBottom + spec.size.y, 0)), 0.25f, open ? 1.3f : 0.95f);
            }
            lidOpen = Mathf.MoveTowards(lidOpen, open ? 1f : 0f, dt * (open ? 3.4f : 2f));
            float k = lidOpen * lidOpen * (3f - 2f * lidOpen);
            if (lidFlap != null) lidFlap.localRotation = Quaternion.Euler(-112f * k, 0, 0);
            // the lamp's warm cone
            heatShown = Mathf.MoveTowards(heatShown, heatWant, dt * 1.4f);
            if (heatShown > 0.001f && heat == null)
            {
                var go = new GameObject("HeatLight");
                go.transform.SetParent(transform, false);
                heat = go.AddComponent<Light>();
                heat.type = LightType.Spot;
                heat.shadows = LightShadows.None;
                heat.spotAngle = 74f;
                heat.innerSpotAngle = 30f;
                heat.range = spec.size.y * 1.6f + 0.3f;
            }
            if (heat != null)
            {
                bool on = heatShown > 0.001f;
                if (heat.enabled != on) heat.enabled = on;
                var p = slots[(int)EquipType.Heater].localPosition;
                heat.transform.localPosition = new Vector3(p.x, glassBottom + spec.size.y + 0.05f, p.z + 0.03f);
                heat.transform.localRotation = Quaternion.Euler(80f, 0, 0);
                heat.color = heatCol;
                heat.intensity = heatShown * (2.2f + 0.08f * Mathf.Sin(Time.time * 11f)) * Mathf.Lerp(1.3f, 0.8f, Boot.RoomLight);
            }
            // a few seconds of fog every quarter of a minute, more of it from the bigger systems
            if (mister > 0)
            {
                mistT += dt;
                float cycle = 15f, t = (Time.time + index * 3.7f) % cycle;
                if (t < 1.6f + mister * 0.7f && mistT > 0.11f / mister)
                {
                    mistT = 0;
                    var o = slots[(int)EquipType.Filter].localPosition + new Vector3(Random.Range(-0.04f, 0.04f), 0.1f, 0.12f);
                    var at = transform.TransformPoint(o);
                    if (Vector3.Distance(at, PlayerController.Cam != null ? PlayerController.Cam.transform.position : at) < 9f)
                    {
                        Fx.Mist(at, transform.TransformDirection(new Vector3(0.35f, -0.35f, 0.8f)) * 0.35f, 1);
                        if (mister == 1 || Random.value < 0.4f) Fx.Drip(at, new Color(0.75f, 0.92f, 1f, 0.8f), 1);
                    }
                }
            }
        }

        bool lidWasOpen;
    }
}
