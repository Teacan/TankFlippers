using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The replicated game world of the current location. Same code runs on host and clients;
    /// only the server emits events, everybody applies them.</summary>
    public partial class World : MonoBehaviour
    {
        /// <summary>True while a late-join snapshot is being applied; with <see cref="loadedAt"/> it tells views
        /// whether something just appeared (animate it) or was already there.</summary>
        [System.NonSerialized] public bool snapApplying;
        [System.NonSerialized] public float loadedAt;
        public bool JustAppeared => !snapApplying && Time.time - loadedAt > 1f;

        float shelfTagT;

        /// <summary>Price tags on the sales shelf follow what's on it (and how clean it is).</summary>
        void TickShelfTags(float dt)
        {
            shelfTagT -= dt;
            if (shelfTagT > 0 || info == null) return;
            shelfTagT = 0.3f;
            for (int i = 0; i < info.shelfTags.Count && i < info.shelfSlots.Count; i++)
            {
                var tag = info.shelfTags[i];
                if (tag == null) continue;
                tag.Show(PriceCard.For(Workshop.OnShelf(this, i)));
            }
        }

        public const ulong NoOne = ulong.MaxValue;
        public static World I;
        public Transform root;
        public int epoch, locId = -1, locSeed;
        public LocInfo info;
        public bool synced;
        public readonly Dictionary<int, TankRt> tanks = new Dictionary<int, TankRt>();
        public readonly Dictionary<int, PropRt> props = new Dictionary<int, PropRt>();
        public readonly Dictionary<int, FishRt> fish = new Dictionary<int, FishRt>();
        public readonly Dictionary<int, Npc> npcs = new Dictionary<int, Npc>();
        public int nextPropId = 10000, nextFishId = 1, nextTankId = 0, nextNpcId = 1;
        public static event Action OnLocationLoaded;
        /// <summary>Who carries the water trailer's hoses (0 fresh, 1 salt). NoOne = rolled up on the reel.</summary>
        public readonly ulong[] hoseHolder = { NoOne, NoOne };

        public int HoseOf(ulong who)
        {
            for (int i = 0; i < hoseHolder.Length; i++) if (hoseHolder[i] == who && who != NoOne) return i;
            return -1;
        }

        readonly W outBatch = new W();
        System.Random srng = new System.Random(1234);

        bool IsServer => NetBoot.IsServer;

        void Awake() { I = this; gameObject.AddComponent<Rides>(); }

        // ------------------------------------------------------------------ emitting (server)
        public W E(byte op) { outBatch.B(op); return outBatch; }

        /// <summary>Applies the events written since mark on the server and queues them for clients.</summary>
        int mark;

        public void Commit()
        {
            if (outBatch.Len == mark) return;
            var arr = outBatch.ToArray();
            var seg = new byte[arr.Length - mark];
            Buffer.BlockCopy(arr, mark, seg, 0, seg.Length);
            mark = outBatch.Len;
            ApplyAll(seg);
        }

        public void Flush()
        {
            Commit();
            if (outBatch.Len == 0) return;
            if (NetGame.I != null) NetGame.I.Broadcast(outBatch.ToArray());
            outBatch.Clear();
            mark = 0;
        }

        // ------------------------------------------------------------------ spec io
        public static void WriteSpec(W w, TankSpec s)
        {
            w.V(s.size).B((byte)((s.frame & 15) | (s.shape & 15) << 4)).B((byte)((s.stand & 15) | (s.big & 15) << 4)).F(s.standHeight)
                .B((byte)s.water).B((byte)s.substrate).B((byte)s.background).I(s.seed)
                .B((byte)((s.glassBottomVisible ? 1 : 0) | (s.viv & 7) << 1 | (s.brack ? 16 : 0)));
        }

        public static TankSpec ReadSpec(R r)
        {
            var size = r.V();
            int fb = r.B(), sb = r.B();
            var s = new TankSpec { size = size, frame = fb & 15, shape = fb >> 4, stand = sb & 15, big = sb >> 4, standHeight = r.F(),
                water = (Water)r.B(), substrate = r.B(), background = r.B(), seed = r.I() };
            // (a plain yes / no before the vivariums)
            int x = r.B();
            s.glassBottomVisible = (x & 1) != 0;
            s.viv = Mathf.Min(x >> 1 & 7, VivShape.Count - 1);
            s.brack = (x & 16) != 0;
            return s;
        }

        // ------------------------------------------------------------------ location
        void DoLoadLocation(int ep, int loc, int seed)
        {
            LoadProf.Begin();
            ClearWorld(false);
            LoadProf.Mark("clear");
            epoch = ep;
            locId = loc;
            locSeed = seed;
            synced = true;
            root = new GameObject("Location_" + loc).transform;
            lightsOff = false;
            night = new NightState();
            PlayerController.InBoat = false;
            PlayerController.CamOverride = false;
            info = Locations.Build(loc, seed, root);
            LoadProf.Mark("rest");
            Meadow.Grow(root);
            LoadProf.Mark("meadow");
            Locations.SetRoomLights(!lightsOff, true);
            if (Locations.IsNight(loc)) NightView.Attach(this);
            RoomMap.Build(root);
            ResetTown();
            ResetCarts();
            SkyView.Attach(this);
            for (int i = 0; i < hoseHolder.Length; i++) hoseHolder[i] = NoOne;
            Hoses.Build(root, info);
            Debug.Log("[TF] Loaded location " + loc + " seed " + seed + " epoch " + ep);
            OnLocationLoaded?.Invoke();
            LoadProf.Mark("after");
            LoadProf.End("" + loc);
            tidyIn = 3;
        }

        float clockT;
        /// <summary>The clock runs on every PC by itself; every ten seconds the server says what time it really is.</summary>
        void TickClock(float dt)
        {
            Meta.I.hours += dt * DayTime.Pace;
            clockT -= dt;
            if (IsServer && clockT <= 0)
            {
                clockT = 10f;
                E(Op.Clock).F(Meta.I.hours);
                Commit();
            }
            DayTime.Apply();
        }

        int tidyIn;
        /// <summary>A few frames after a trip, still under the fade: frees the meshes and textures of the place we left (nothing
        /// else did: every trip used to cost another few hundred MB).</summary>
        void Tidy() { if (tidyIn > 0 && --tidyIn == 0) Resources.UnloadUnusedAssets(); }

        public void ClearWorld(bool leaving = true)
        {
            Locations.ReleaseTown(leaving);
            ResetBench();
            ClearRides();
            ClearTiny();
            ClearPuddles();
            foreach (var t in tanks.Values) if (t.v) Destroy(t.v.gameObject);
            foreach (var p in props.Values) if (p.v) Destroy(p.v.gameObject);
            foreach (var f in fish.Values) if (f.v) Destroy(f.v.gameObject);
            foreach (var n in npcs.Values) if (n) Destroy(n.gameObject);
            tanks.Clear();
            props.Clear();
            fish.Clear();
            npcs.Clear();
            DirtSurface.Registry.Clear();
            if (root) Destroy(root.gameObject);
            root = null;
            info = null;
            locId = -1;
        }

        // ------------------------------------------------------------------ fx
        public static void PlayFx(byte kind, Vector3 p, Vector3 d)
        {
            switch (kind)
            {
                case 0: Fx.Splash(p, d, 16); Sfx.At(SfxId.Splash, p); break;
                case 1: Fx.Sparkle(p, 10); Sfx.At(SfxId.Sparkle, p); break;
                case 2: Fx.Coins(p, 14); Sfx.At(SfxId.Coin, p); break;
                case 3: Fx.Stars(p, 10); Sfx.At(SfxId.Bonk, p); break;
                case 4: Fx.Smoke(p, 6); Sfx.At(SfxId.Pop, p); break;
                case 5: Fx.Dust(p, d, new Color(0.8f, 0.7f, 0.5f), 8); Sfx.At(SfxId.Pop, p); break;
                case 6: Fx.Bubbles(p, 8); Sfx.At(SfxId.Bubble, p); break;
                case 7:
                    Fx.Stars(p, 18);
                    Fx.Sparkle(p, 12);
                    Sfx.At(SfxId.HighFive, p);
                    break;
                case 8: Fx.Splash(p, d, 6); Sfx.At(SfxId.Slap, p); break;
                case 9: ShrinkBeam.Play(p, d); break;
                case 10: Rides.HonkFx(p, (PM)Mathf.RoundToInt(d.x)); break;
                case 11: RemedyFx(p, (Ailment)Mathf.RoundToInt(d.x)); break;
                case 12: // somebody plays with a piece of room decoration
                    if (I != null && I.props.TryGetValue(Mathf.RoundToInt(d.x), out var toy) && toy.v.TryGetComponent<RoomView>(out var rv)) rv.Use();
                    break;
            }
        }

        // ------------------------------------------------------------------ per frame
        float airT;
        readonly Dictionary<int, ItemDef> ledTmp = new Dictionary<int, ItemDef>();
        // made on first use: Unity objects can't be created in a MonoBehaviour's field initializer (the editor throws)
        MaterialPropertyBlock glowMpb;
        static readonly int _GlowStrength = Shader.PropertyToID("_GlowStrength");
        /// <summary>The room lights were switched off with a light switch (resets on every location load).</summary>
        public bool lightsOff;

        /// <summary>Bubble rate per tank from its installed, working air gear (every peer derives it itself).</summary>
        void UpdateAir()
        {
            if (glowMpb == null) glowMpb = new MaterialPropertyBlock();
            foreach (var t in tanks.Values) if (t.v != null)
            {
                t.v.airRate = t.Land ? 0f : 3f;
                ledTmp[t.id] = null;
                if (t.Land)
                {
                    t.v.SetHeat(0, false);
                    t.v.SetMister(0);
                    t.v.pumpWant = 0;
                }
            }
            foreach (var p in props.Values)
            {
                // an LED only shines while it's plugged into a tank
                if (p.def != null && (p.def.equip == EquipType.Light || p.def.land && p.def.equip == EquipType.Heater) && p.v != null
                    && p.v.rend != null)
                {
                    bool shine = p.tank >= 0 && p.slot >= 0 && !p.broken;
                    p.v.rend.GetPropertyBlock(glowMpb);
                    glowMpb.SetFloat(_GlowStrength, shine ? 2.5f : 0.25f);
                    p.v.rend.SetPropertyBlock(glowMpb);
                }
                if (p.tank < 0 || p.slot < 0 || p.broken || p.def == null || !tanks.TryGetValue(p.tank, out var t) || t.v == null) continue;
                if (t.Land)
                {
                    if (p.def.equip == EquipType.Heater) t.v.SetHeat(p.def.tier, p.def.model != PM.TCeramicHeater);
                    else if (p.def.equip == EquipType.Filter) t.v.SetMister(p.def.tier);
                    else if (p.def.equip == EquipType.AirPump) t.v.pumpWant = Mathf.Max(1, p.def.tier);
                    else if (p.def.equip == EquipType.Light) ledTmp[t.id] = p.def;
                }
                else if (p.def.equip == EquipType.AirPump) t.v.airRate += 26f;
                else if (p.def.equip == EquipType.Filter) t.v.airRate += 9f;
                else if (p.def.equip == EquipType.Light) ledTmp[t.id] = p.def;
            }
            foreach (var t in tanks.Values)
            {
                if (t.v == null) continue;
                if (t.Land) t.v.SetPump(t.v.pumpWant);
                var d = ledTmp.TryGetValue(t.id, out var ld) ? ld : null;
                if (d != null) { var (c, k) = TankLight.Look(d.model); t.v.SetLed(true, c, k); }
                // the park's own floodlights and air curtain
                else if (t.v.Giant) { t.v.SetLed(true, new Color(0.8f, 0.92f, 1f), 1.5f); t.v.airRate = 34f; }
                else t.v.SetLed(false, Color.white, 1f);
                t.v.plantGlow = Plants.In(this, t.id)[(int)PlantFx.Glow] > 0;
            }
            ledTmp.Clear();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Locations.TickLights(dt);
            TickClock(dt);
            TickWash(dt);
            VanMud.Tick(dt);
            Love.Tick(this, dt);
            Tidy();
            TickShelfTags(dt);
            airT -= dt;
            if (airT <= 0) { airT = 0.5f; UpdateAir(); }
            // held props follow their holder's hand
            foreach (var p in props.Values)
            {
                if (p.holder != NoOne)
                {
                    var np = NetPlayer.Get(p.holder);
                    if (np != null)
                    {
                        var hp = np.HoldPoint(p);
                        p.T.position = Vector3.Lerp(p.T.position, hp.pos, 1f - Mathf.Exp(-25f * dt));
                        p.T.rotation = Quaternion.Slerp(p.T.rotation, hp.rot, 1f - Mathf.Exp(-20f * dt));
                    }
                }
                else if (p.flying) FlyProp(p, dt);
            }
            FishCrown.Follow(this, Meta.I.vip);
            FloorMark.Follow(this);
            if (IsServer) RunSpills(); // outside the loop: a bursting bag removes its prop
            // fish visuals
            foreach (var f in fish.Values)
            {
                var a = f.a;
                if (f.v == null) continue;
                if (f.c == FC.Tank)
                {
                    if (!IsServer && f.hasNet)
                    {
                        float k = 1f - Mathf.Exp(-8f * dt);
                        a.pos = Vector3.Lerp(a.pos, f.netPos, k);
                        a.yaw = Mathf.LerpAngle(a.yaw, f.netYaw, k);
                        a.pitch = Mathf.LerpAngle(a.pitch, f.netPitch, k);
                    }
                    f.v.transform.localPosition = a.pos;
                    var want = a.state == FishState.Dead ? Quaternion.Euler(0, a.yaw, 0) : FishSim.Rot(a);
                    f.v.transform.localRotation =
                        a.sp.critter != null ? Quaternion.Slerp(f.v.transform.localRotation, want, 1f - Mathf.Exp(-9f * dt))
                            : want; // (up a wall in one smooth move)
                    f.v.swimSpeed01 = a.speed01;
                    // too little water to swim in: lying on its side on the gravel, flopping
                    bool stranded = a.state != FishState.Dead && tanks.TryGetValue(f.cid, out var st) && Stranded(st, a.sp, true);
                    if (f.v.flopping != stranded) f.v.flopping = stranded;
                    f.v.puff = a.puff;
                    f.v.wet = a.wet;
                    if (a.state == FishState.Dead && tanks.TryGetValue(f.cid, out var t))
                    {
                        // dead fish float to the top (or sink if water is gone)
                        // (on land it stays where it is)
                        float top = t.Dry ? -9f : t.v.FloatLocal - 0.02f;
                        if (t.Land && a.sp.critter != null) continue;
                        a.pos.y = Mathf.MoveTowards(a.pos.y, Mathf.Max(t.v.baseY + 0.03f, top), dt * 0.08f);
                    }
                }
                else if (f.c == FC.Net)
                {
                    var np = NetPlayer.Get((ulong)f.cid);
                    if (np != null)
                    {
                        var hp = np.NetBagPoint();
                        bool wet = np.NetInWorld;
                        int idx = 0;
                        foreach (var o in fish.Values)
                        {
                            if (o == f) break;
                            if (o.c == FC.Net && o.cid == f.cid) idx++;
                        }
                        // in the water the catch wriggles around inside the bag, out of it the fish flop
                        var wig = wet
                            ? new Vector3(Mathf.Sin(Time.time * 3.1f + idx) * 0.03f, Mathf.Sin(Time.time * 2.3f + idx * 2) * 0.02f, 0)
                            : Vector3.zero;
                        f.v.transform.position = hp.pos + hp.rot * ((a.sp.critter != null ? Vector3.zero : new Vector3((idx - 1) * 0.04f,
                            0, 0)) + wig);
                        f.v.transform.rotation = hp.rot * Quaternion.Euler(0, 90 + (wet ? Mathf.Sin(Time.time * 4f + idx) * 30f : 0), 0);
                        f.v.flopping = !wet || a.sp.critter != null && Mathf.Sin(Time.time * 0.9f + a.uid) > -0.3f;
                        if (wet) f.v.swimSpeed01 = 1f;
                        f.v.viewModel = np.IsOwner && !wet;
                    }
                }
                else if (f.c == FC.Bucket)
                {
                    if (props.TryGetValue(f.cid, out var b) && a.sp.critter != null) { InCarrier(f, b); continue; }
                    if (props.TryGetValue(f.cid, out b))
                    {
                        int pct = BucketPct(b);
                        if (pct < BucketLow)
                        {
                            // no water: lying on the bottom, flopping
                            float k = (f.a.uid % 5) * 1.256f;
                            f.v.transform.position = b.T.TransformPoint(new Vector3(Mathf.Cos(k) * 0.05f, 0.04f, Mathf.Sin(k) * 0.05f));
                            f.v.transform.rotation = b.T.rotation * Quaternion.Euler(0, k * Mathf.Rad2Deg, 0);
                            f.v.flopping = true;
                        }
                        else
                        {
                            float ang = Time.time * (0.6f + (f.a.uid % 5) * 0.2f) + f.a.uid;
                            float top = PropView.BucketWaterY(pct / 100f) - 0.04f;
                            float y = Mathf.Min(0.17f + (f.a.uid % 3) * 0.03f, top - (f.a.uid % 3) * 0.02f);
                            f.v.transform.position =
                                b.T.TransformPoint(new Vector3(Mathf.Cos(ang) * (Travel ? 0.09f : 0.07f), Mathf.Max(0.05f, y),
                                    Mathf.Sin(ang) * (Travel ? 0.05f : 0.07f)));
                            f.v.transform.rotation = b.T.rotation * Quaternion.Euler(0, -ang * Mathf.Rad2Deg, 0);
                            f.v.flopping = false;
                            f.v.swimSpeed01 = 0.2f;
                        }
                    }
                    else f.v.gameObject.SetActive(false);
                }
                else if (f.c == FC.Floor)
                {
                    if (a.sp.critter != null) { Scurry(f, dt); continue; }
                    // flop around on the floor
                    if (a.state != FishState.Dead)
                    {
                        f.floorVel.y -= 9.8f * dt;
                        var pos = f.v.transform.position + f.floorVel * dt;
                        if (Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, out var hit, 0.32f, Layers.Solid,
                            QueryTriggerInteraction.Ignore))
                        {
                            pos.y = hit.point.y + 0.02f;
                            if (UnityEngine.Random.value < dt * 2.5f)
                                f.floorVel = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(1.2f, 2.0f),
                                    UnityEngine.Random.Range(-0.6f, 0.6f));
                            else f.floorVel = Vector3.zero;
                        }
                        f.v.transform.position = pos;
                        f.v.transform.rotation = Quaternion.Euler(0, a.uid * 40 + Time.time * 60,
                            90 + Mathf.Sin(Time.time * 18 + a.uid) * 25);
                    }
                }
            }
            if (IsServer) ServerUpdate(dt);
        }

        void LateUpdate()
        {
            if (IsServer) Flush();
        }

        /// <summary>Server: a resting point for a prop near <paramref name="want"/> that is inside the level: never on the far
        /// side of a wall from <paramref name="safeFrom"/> (a point known to be in the room) and always on a floor. Falls back
        /// to the floor under <paramref name="safeFrom"/>.</summary>
        public static Vector3 SafeGround(Vector3 want, Vector3 safeFrom)
        {
            if (Physics.Linecast(safeFrom, want, out var wall, Layers.World, QueryTriggerInteraction.Ignore))
                want = wall.point + (safeFrom - wall.point).normalized * 0.14f;
            // (a ray that starts inside something misses it: then it would find the ground under the floor)
            if (!Physics.CheckSphere(want + Vector3.up * 0.25f, 0.03f, Layers.World, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(want + Vector3.up * 0.25f, Vector3.down, out var down, 6f, Layers.Ground, QueryTriggerInteraction.Ignore)
                && down.point.y > safeFrom.y - 3f)
                return down.point;
            if (Physics.Raycast(safeFrom + Vector3.up * 0.1f, Vector3.down, out down, 6f, Layers.Ground, QueryTriggerInteraction.Ignore))
                return down.point;
            return safeFrom;
        }

        /// <summary>Server: the chest of a player (or the hold point if they're gone): a safe 'inside the room' reference.</summary>
        public Vector3 ChestOf(ulong who, Vector3 fallback)
        {
            var np = NetPlayer.Get(who);
            return np != null ? np.transform.position + Vector3.up * 1.0f : fallback;
        }

        void FlyProp(PropRt p, float dt)
        {
            p.flyT += dt;
            p.vel.y -= 9.8f * dt;
            var from = p.T.position;
            var to = from + p.vel * dt;
            p.T.Rotate(new Vector3(300, 120, 0) * dt, Space.Self);
            if (Physics.Linecast(from, to, out var hit, Layers.Solid, QueryTriggerInteraction.Ignore) || p.flyT > 4f)
            {
                p.flying = false;
                if (IsServer)
                {
                    // back off the surface it hit (never rest half inside a wall), then settle on what's below
                    if (ThrownIntoVan(p, hit.collider) || ThrownOnCart(p, hit.collider)) return;
                    Vector3 land = hit.collider != null ? hit.point + hit.normal * 0.12f : to;
                    land = SafeGround(land, p.flySafe);
                    float yaw = p.T.eulerAngles.y;
                    var w = E(Op.PropPlace);
                    w.I(p.id).V(land).Q(Quaternion.Euler(0, yaw, 0)).I(-1).I(-1);
                    E(Op.Sound).B((byte)SfxId.Thud).V(land);
                    Commit();
                    QueueSpill(p, hit.collider != null ? hit.point : to, false); // a bucket empties, a fish bag bursts
                }
                else p.T.position = hit.collider != null ? hit.point : to;
            }
            else p.T.position = to;
            if (IsServer && p.flying) ServerCheckBonk(p);
        }
    }
}
