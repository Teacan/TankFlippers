using UnityEngine;

namespace TF
{
    /// <summary>A terrarium: an ordinary tank (glass, floor, back wall, slots) with a mesh lid instead of water. The back half of the lid
    /// carries lamps and light bars, the front half swings up while somebody works inside. The front is two glass doors on hinges with
    /// pulls, a lock, a thermostat and a strip of vents. The parts are Blender models (Tools/blender, p_gear.py).</summary>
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
            BuildDoors(s, fr2);
        }

        // ------------------------------------------------------------------ the front doors
        /// <summary>Hinges left and right (0: x < 0, 1: x > 0), the half panes in them, and what stays put above and below.</summary>
        Transform[] hinge;
        Renderer[] halves;
        BoxCollider sill;
        Transform needle;
        MeshFilter zone, knob;
        Vector2 zoneShown = new Vector2(-1, -1);
        MaterialPropertyBlock halfMpb;
        float doorOpen, needleAt = -200f, doorY0, doorY1;
        bool doorWasOpen;
        const float DoorAngle = 104f;
        public bool HasDoors => hinge != null;
        /// <summary>The thermostat on the glass (world) and how near the crosshair has to be.</summary>
        public Vector3 GaugeWorld => zone != null ? zone.transform.parent.position : transform.position;
        public float GaugeRadius { get; private set; }

        /// <summary>Lower and upper edge of the doors (tank space).</summary>
        public void DoorSpan(out float y0, out float y1)
        {
            y0 = doorY0;
            y1 = doorY1;
        }

        /// <summary>Does somebody with their eye here stand in front of the doors?</summary>
        public bool FrontReach(Vector3 eye) => HasDoors && WorldToLocal(eye).z > spec.size.z * 0.5f + 0.05f;

        /// <summary>Two glass doors on hinges with their pulls and a lock; vents along the top, a rail below,
        /// the thermostat at the top left
        /// (seen from the front). The panes are only drawn while the doors move: shut,
        /// the front glass is one piece as in every tank.</summary>
        void BuildDoors(Vector3 s, Color32 rail)
        {
            float z = s.z * 0.5f + 0.0125f, k = Mathf.Clamp(s.y / 0.5f, 0.85f, 1.35f), hx = s.x * 0.5f;
            doorY1 = glassBottom + s.y - 0.034f;
            // (the pool of a vivarium stays behind fixed glass)
            doorY0 = Viv ? Mathf.Min(PoolTopAt(1f) + 0.012f, doorY1 - 0.12f) : glassBottom + 0.007f;
            float mid = Mathf.Lerp(doorY0, doorY1, 0.52f), dh = doorY1 - doorY0;
            Color32 edge = new Color32(176, 214, 206, 255);
            var pane = panes[0].transform;
            hinge = new Transform[2];
            halves = new Renderer[4];
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                var h = new GameObject(i == 0 ? "DoorA" : "DoorB").transform;
                h.SetParent(transform, false);
                h.localPosition = new Vector3(sx * hx, 0, pane.localPosition.z);
                hinge[i] = h;
                halves[i] = HalfPane(h, new Vector3(-sx * hx, pane.localPosition.y, 0), i == 0 ? -hx : 0f, i == 0 ? 0f : hx, doorY0,
                    doorY1);
                // trim, in tank space seen from the hinge
                var mb = new MB { keepFlush = true };
                mb.Push(new Vector3(-sx * hx, 0, -pane.localPosition.z));
                mb.Box(new Vector3(sx * 0.0022f, (doorY0 + doorY1) * 0.5f, z), new Vector3(0.0026f, dh, 0.003f), edge);
                BlendArt.Put(mb, "TDoorPull", new Vector3(sx * 0.026f, mid, z), Quaternion.identity, k);
                foreach (float e in new[] { 0.14f, 0.86f })
                    mb.RoundBox(new Vector3(sx * (hx - 0.012f), Mathf.Lerp(doorY0, doorY1, e), z), new Vector3(0.022f, 0.034f, 0.009f),
                        0.003f,
                        rail, 1);
                if (i == 1) BlendArt.Put(mb, "TLock", new Vector3(0.026f, doorY0 + 0.017f, z), Quaternion.identity, 1f);
                if (i == 1) PutGauge(mb, h, new Vector3(hx - 0.03f - 0.0275f * k * 1.45f, doorY1 - 0.012f - 0.0275f * k * 1.45f, z),
                    k * 1.45f, hx,
                    pane.localPosition.z);
                mb.Pop();
                Mats.MakeObj("Trim", mb.ToMesh("door"), Mats.Vertex, h);
            }
            halves[2] = HalfPane(transform, pane.localPosition, -hx, hx, doorY1, glassBottom + s.y);
            if (Viv)
            {
                halves[3] = HalfPane(transform, pane.localPosition, -hx, hx, glassBottom, doorY0);
                sill = halves[3].gameObject.AddComponent<BoxCollider>();
                sill.center = new Vector3(0, (glassBottom + doorY0) * 0.5f - pane.localPosition.y, 0);
                sill.size = new Vector3(s.x, doorY0 - glassBottom, 0.012f);
                sill.gameObject.layer = Layers.Glass;
                sill.enabled = false;
            }
            var fix = new MB { keepFlush = true };
            int nv = Mathf.Max(3, Mathf.RoundToInt(s.x / 0.1f));
            for (int i = 0; i < nv; i++)
                fix.Append(BlendArt.Mesh("TVent"),
                    Matrix4x4.TRS(new Vector3(((i + 0.5f) / nv - 0.5f) * s.x, glassBottom + s.y - 0.017f, z - 0.001f), Quaternion.identity,
                        new Vector3(s.x / nv / 0.1f, 1f, 1f)), White);
            fix.RoundBox(new Vector3(0, Viv ? doorY0 - 0.004f : glassBottom + 0.003f, z + 0.002f), new Vector3(s.x, 0.006f, 0.008f), 0.002f,
                rail, 1);
            Mats.MakeObj("DoorRail", fix.ToMesh("doorrail"), Mats.Vertex, transform);
            ShowHalves(false);
        }

        /// <summary>A piece of the front glass with the same coordinates as the whole pane, so its dirt sits in the same place.</summary>
        Renderer HalfPane(Transform parent, Vector3 at, float x0, float x1, float y0, float y1)
        {
            float cy = panes[0].transform.localPosition.y, w = spec.size.x, h = spec.size.y;
            var white = new Color32(255, 255, 255, 255);
            var mb = new MB();
            int V(float x, float y) => mb.Vert(new Vector3(x, y - cy, 0), Vector3.forward,
                new Vector2(x / w + 0.5f, (y - glassBottom) / h), white);
            mb.Quad(V(x0, y0), V(x1, y0), V(x1, y1), V(x0, y1));
            var go = new GameObject("DoorGlass");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("doorglass");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = glassFadeMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return mr;
        }

        void PutGauge(MB mb, Transform h, Vector3 at, float k, float hx, float paneZ)
        {
            BlendArt.Put(mb, "TGauge", at, Quaternion.identity, k);
            GaugeRadius = 0.03f * k;
            var g = new GameObject("Thermostat").transform;
            g.SetParent(h, false);
            g.localPosition = at - new Vector3(hx, 0, paneZ);
            g.localScale = Vector3.one * k;
            zone = Mats.MakeObj("Zone", null, Mats.Vertex, g, false).GetComponent<MeshFilter>();
            zone.transform.localPosition = new Vector3(0, 0, 0.0079f);
            var nb = new MB();
            BlendArt.Put(nb, "TNeedle", Vector3.zero, Quaternion.identity, 1f);
            needle = Mats.MakeObj("Needle", nb.ToMesh("needle"), Mats.Vertex, g, false).transform;
            // what it is set to: a small orange wedge on the rim
            var kb = new MB();
            kb.Cylinder(new Vector3(0, 0.0205f, 0.0098f), 0.0062f, 0.0032f, 0.0006f, 8, Mats.C32("ff6a2a"));
            knob = Mats.MakeObj("Setting", kb.ToMesh("setting"), Mats.Vertex, g, false).GetComponent<MeshFilter>();
        }

        static float GaugeAngle(float temp) => Mathf.Lerp(-120f, 120f, Mathf.InverseLerp(World.DialMin, World.DialMax, temp));

        void ShowHalves(bool on)
        {
            foreach (var r in halves) if (r != null) r.enabled = on;
            panes[0].rend.enabled = !on;
        }

        /// <summary>Doors and thermostat, every frame.</summary>
        void UpdateDoors(float dt, bool reach)
        {
            if (hinge == null) return;
            TankRt t = null;
            if (World.I != null && World.I.tanks.TryGetValue(index, out var mine) && mine.v == this) t = mine;
            bool open = reach || t != null && t.doors;
            if (open != doorWasOpen)
            {
                doorWasOpen = open;
                Sfx.At(SfxId.Clack, panes[0].transform.position, 0.3f, open ? 1.15f : 0.85f);
            }
            float was = doorOpen;
            doorOpen = Mathf.MoveTowards(doorOpen, open ? 1f : 0f, dt * (open ? 3f : 2.4f));
            if (was != doorOpen)
            {
                if (was <= 0f) ShowHalves(true);
                float e = doorOpen * doorOpen * (3f - 2f * doorOpen);
                hinge[0].localRotation = Quaternion.Euler(0, -DoorAngle * e, 0);
                hinge[1].localRotation = Quaternion.Euler(0, DoorAngle * e, 0);
                if (doorOpen <= 0f) ShowHalves(false);
            }
            if (doorOpen > 0f)
            {
                if (halfMpb == null) halfMpb = new MaterialPropertyBlock();
                panes[0].rend.GetPropertyBlock(halfMpb);
                foreach (var r in halves) if (r != null) r.SetPropertyBlock(halfMpb);
            }
            // (open doors let the hand and the crosshair through)
            bool solid = !(t != null && t.doors && doorOpen > 0.5f);
            var pc = panes[0].GetComponent<Collider>();
            if (pc != null && pc.enabled != solid)
            {
                pc.enabled = solid;
                if (sill != null) sill.enabled = !solid;
            }
            if (t == null) return;
            // the needle trembles a little; green is where everybody in here is happy
            float want = GaugeAngle(t.temp);
            needleAt = needleAt < -190f ? want : Mathf.Lerp(needleAt, want, 1f - Mathf.Exp(-5f * dt));
            needle.localRotation = Quaternion.Euler(0, 0, needleAt + Mathf.Sin(Time.time * 7f) * 0.8f);
            knob.transform.localRotation = Quaternion.Euler(0, 0, GaugeAngle(t.dial));
            if ((zoneT -= dt) > 0f) return;
            zoneT = 0.5f;
            var z = World.I.ClimateWant(t, out _, out _, out float t0, out float t1, out _, out _) ? new Vector2(t0, t1) : Vector2.zero;
            if ((z - zoneShown).sqrMagnitude < 0.01f) return;
            zoneShown = z;
            var mb = new MB { keepFlush = true };
            if (z != Vector2.zero)
            {
                float a0 = GaugeAngle(z.x - 0.6f), a1 = GaugeAngle(z.y + 0.6f);
                int n = Mathf.Max(3, Mathf.CeilToInt((a1 - a0) / 8f));
                Color32 good = Mats.C32("4fd04a");
                Vector3 P(float a, float r) => new Vector3(-Mathf.Sin(a * Mathf.Deg2Rad) * r, Mathf.Cos(a * Mathf.Deg2Rad) * r, 0);
                int q0 = -1, q1 = -1;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n);
                    int v0 = mb.Vert(P(a, 0.0125f), Vector3.forward, Vector2.zero, good), v1 = mb.Vert(P(a, 0.0225f), Vector3.forward,
                        Vector2.zero, good);
                    if (i > 0) mb.Quad(q0, v0, v1, q1);
                    q0 = v0;
                    q1 = v1;
                }
            }
            if (zone.sharedMesh != null) Destroy(zone.sharedMesh);
            zone.sharedMesh = mb.ToMesh("zone");
        }

        float zoneT;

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
            bool reach = false;
            foreach (var np in NetPlayer.All)
            {
                if (np == null || !np.toolEngaged || np.tool == (int)ToolId.Sponge || !InsideTank(np.AimPoint, -0.02f)) continue;
                // the glove and the hand broom come through the front, everything else from above
                if ((np.tool == (int)ToolId.Glove || np.tool == (int)WorldTool.BroomId) && FrontReach(np.EyePos)) reach = true;
                else open = true;
            }
            UpdateDoors(dt, reach);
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
