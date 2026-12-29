using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    /// Temporary powers from Aether Supply Pods. They tick down in real play time and never persist.
    public static class PowerUps
    {
        public static float Laser, Shield, Speed;      // seconds left
        public static float WeaponPower => 1f + Progression.WeaponLevel * 0.35f;
        public static void Tick(float dt) { Laser = Mathf.Max(0f, Laser - dt); Shield = Mathf.Max(0f, Shield - dt); Speed = Mathf.Max(0f, Speed - dt); }
        public static void Clear() { Laser = Shield = Speed = 0f; }

        /// A hit on the player: returns true if the shield absorbed it.
        public static bool Absorb()
        {
            if (Shield <= 0f) return false;
            Shield = 0f;
            Sfx.Play(Sfx.Clip("sfx_shield_hit"), 1f, 0.7f);
            Hud.Toast("Shield absorbed the hit!", 1.4f);
            return true;
        }
    }

    /// Permanent progression: skins, weapon level, extra heart, rare relics. Saved in PlayerPrefs, kept on replay.
    public static class Progression
    {
        public static readonly string[] SkinNames = { "NAVY CLASSIC", "SUN GOLD", "CORAL BLAZE", "EMERALD", "VIOLET STORM", "OBSIDIAN", "PEARL" };
        public static readonly Color[] SkinColors = { new Color(0.08f, 0.14f, 0.3f), new Color(0.95f, 0.7f, 0.15f), new Color(1f, 0.38f, 0.3f), new Color(0.15f, 0.7f, 0.4f), new Color(0.55f, 0.3f, 0.95f), new Color(0.1f, 0.1f, 0.12f), new Color(0.92f, 0.92f, 0.95f) };
        public static int SkinsOwned { get => Mathf.Max(1, PlayerPrefs.GetInt("nabz_skins", 1)); set { PlayerPrefs.SetInt("nabz_skins", Mathf.Clamp(value, 1, SkinNames.Length)); PlayerPrefs.Save(); } }
        public static int Skin { get => Mathf.Clamp(PlayerPrefs.GetInt("nabz_skin", 0), 0, SkinsOwned - 1); set { PlayerPrefs.SetInt("nabz_skin", value); PlayerPrefs.Save(); } }
        public static int WeaponLevel { get => PlayerPrefs.GetInt("nabz_weapon", 0); set { PlayerPrefs.SetInt("nabz_weapon", Mathf.Clamp(value, 0, 5)); PlayerPrefs.Save(); } }
        public static int BonusHearts { get => PlayerPrefs.GetInt("nabz_hearts", 0); set { PlayerPrefs.SetInt("nabz_hearts", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); } }
        public static int Relics { get => PlayerPrefs.GetInt("nabz_relics", 0); set { PlayerPrefs.SetInt("nabz_relics", value); PlayerPrefs.Save(); } }
        public static Color SkinColor => SkinColors[Skin];
        /// Gear found in the Cloud Kingdom: every 3 pieces raise a level (max 5). Wings: faster flight, longer glide.
        /// Boots: higher top speed on the track. Gloves: stronger shots (the weapon level).
        /// The shard bank: every shard you ever pick up, minus what you spend in the UPGRADE SHOP.
        public static int Bank { get => PlayerPrefs.GetInt("nabz_bank", 0); set => PlayerPrefs.SetInt("nabz_bank", Mathf.Max(0, value)); }

        /// Buy something from the shop. Returns false (and spends nothing) if the bank is short.
        public static bool Buy(int price)
        {
            if (Bank < price) return false;
            Bank -= price; PlayerPrefs.Save();
            return true;
        }

        public static int WingLevel { get => PlayerPrefs.GetInt("nabz_wings", 0); set { PlayerPrefs.SetInt("nabz_wings", Mathf.Clamp(value, 0, 5)); PlayerPrefs.Save(); } }
        public static int BootLevel { get => PlayerPrefs.GetInt("nabz_boots", 0); set { PlayerPrefs.SetInt("nabz_boots", Mathf.Clamp(value, 0, 5)); PlayerPrefs.Save(); } }
        public static int Pieces(string gear) => PlayerPrefs.GetInt("nabz_pc_" + gear, 0);
        public static void SetPieces(string gear, int n) { PlayerPrefs.SetInt("nabz_pc_" + gear, n); PlayerPrefs.Save(); }
        public static bool SandBurst { get => PlayerPrefs.GetInt("nabz_sandburst", 0) == 1; set { PlayerPrefs.SetInt("nabz_sandburst", value ? 1 : 0); PlayerPrefs.Save(); } }
    }

    /// AETHER SUPPLY PODS: glowing capsules floating over jumps, inside loops, along flight paths and risky lanes.
    /// Fly, jump or ride through one to open it.
    ///   LASER (red) ... 20 s energy laser: hold X        SHIELD (blue) . blocks the next hit
    ///   SPEED (yellow)  10 s more speed                  ENERGY (green)  +1 heart in boss fights / fills Overdrive
    ///   SKIN (violet) . unlocks a new glove colour        ANCIENT (gold)  rare: permanent weapon upgrade or extra heart
    public class Pods : MonoBehaviour
    {
        public enum Kind { Laser, Shield, Speed, Energy, Skin, Ancient }
        class P { public Transform T; public Kind K; public bool Taken; public float Ph; public Vector3 Home; }
        readonly List<P> list = new List<P>();
        Rider rider;
        public static Pods I;
        static readonly Color[] Col = { new Color(1f, 0.2f, 0.2f), new Color(0.25f, 0.6f, 1f), new Color(1f, 0.9f, 0.2f), new Color(0.3f, 1f, 0.45f), new Color(0.7f, 0.35f, 1f), new Color(1f, 0.78f, 0.25f) };
        static readonly string[] Names = { "LASER", "SHIELD", "SPEED", "ENERGY", "NEW SKIN", "ANCIENT RELIC" };

        public static Pods Create(Rider r)
        {
            var p = new GameObject("SupplyPods").AddComponent<Pods>();
            p.rider = r; I = p;
            return p;
        }

        public void Spawn(Vector3 pos, Kind k)
        {
            var g = new GameObject("Pod_" + k).transform;
            g.SetParent(transform, false);
            g.position = pos;
            var c = Col[(int)k];
            // capsule shell, glowing core, holographic ring
            Gfx.Prim(PrimitiveType.Capsule, Gfx.Solid(new Color(0.92f, 0.94f, 0.98f), 0.9f, 0.6f), g, Vector3.zero, new Vector3(0.9f, 0.7f, 0.9f));
            Gfx.Prim(PrimitiveType.Sphere, Gfx.Glow(c), g, Vector3.zero, Vector3.one * 0.62f);
            Gfx.Prim(PrimitiveType.Cylinder, Gfx.Glow(c), g, Vector3.zero, new Vector3(0.95f, 0.05f, 0.95f));
            Gfx.MeshObj("Holo", Gfx.Torus(1f, 0.04f, 32, 4), Gfx.Glow(c), g).AddComponent<Spin>().speed = 120f;
            var beacon = Gfx.Prim(PrimitiveType.Cylinder, Gfx.Fade(new Color(c.r, c.g, c.b, 0.25f)), g, new Vector3(0f, -6f, 0f), new Vector3(0.25f, 6f, 0.25f));
            _ = beacon;
            if (k == Kind.Ancient) g.localScale = Vector3.one * 1.4f;
            list.Add(new P { T = g, K = k, Home = pos, Ph = Random.value * 6f });
        }

        /// A pod placed on the track at s, at a lane offset, raised for a jump (height ~2.4 = must jump).
        public void OnTrack(TrackPath path, float s, float lat, float up, Kind k)
        {
            path.Eval(s, out var p, out var f, out var u);
            Vector3 r = Vector3.Cross(u, f).normalized;
            Spawn(p + r * lat + u * up, k);
        }

        void Update()
        {
            PowerUps.Tick(Time.deltaTime);
            float t = Time.time;
            Vector3 body = rider.BodyCentre;
            foreach (var p in list)
            {
                if (p.Taken) continue;
                p.T.position = p.Home + Vector3.up * Mathf.Sin(t * 2f + p.Ph) * 0.25f;
                p.T.Rotate(0f, 60f * Time.deltaTime, 0f);
                if ((p.T.position - body).sqrMagnitude < 2.1f * 2.1f) Open(p);
            }
        }

        void Open(P p)
        {
            p.Taken = true;
            p.T.gameObject.SetActive(false);
            Targeting.Impact(p.T.position);
            bool rare = p.K == Kind.Ancient || p.K == Kind.Skin;
            Sfx.Play(Sfx.Clip(rare ? "sfx_rare" : "sfx_pod"), 1f, 1f);
            NabzInput.Rumble(0.6f, 0.15f);
            string msg = Names[(int)p.K];
            switch (p.K)
            {
                case Kind.Laser: PowerUps.Laser = 20f; msg = "LASER BEAM  -  hold X for 20 s"; break;
                case Kind.Shield: PowerUps.Shield = 60f; msg = "SHIELD  -  blocks the next hit"; break;
                case Kind.Speed: PowerUps.Speed = 10f; rider.SpeedKick(10f, 0.2f); msg = "SPEED BOOST!"; break;
                case Kind.Energy:
                    rider.Overdrive = 1f;
                    if (Boss.I != null) Boss.I.AddHeart();
                    msg = "ENERGY  -  Overdrive full, +1 heart"; break;
                case Kind.Skin:
                    if (Progression.SkinsOwned < Progression.SkinNames.Length)
                    {
                        Progression.SkinsOwned++;
                        Progression.Skin = Progression.SkinsOwned - 1;
                        Glove.Recolour();
                        msg = $"NEW GLOVES: {Progression.SkinNames[Progression.Skin]}  (saved)";
                    }
                    else { Hud.Pearls += 30; msg = "All skins found!  +30 shards"; }
                    break;
                case Kind.Ancient:
                    Progression.Relics++;
                    if (Progression.WeaponLevel < 5) { Progression.WeaponLevel++; msg = $"ANCIENT RELIC  -  Weapon power level {Progression.WeaponLevel} (permanent)"; }
                    else if (Progression.BonusHearts < 2) { Progression.BonusHearts++; msg = "ANCIENT RELIC  -  +1 max heart (permanent)"; }
                    else { Hud.Pearls += 50; msg = "ANCIENT RELIC  -  +50 shards"; }
                    break;
            }
            Stage.PodsOpened++;
            Hud.Toast(msg, 2.2f);
        }

        public int[] TakenIndices() { var l = new List<int>(); for (int i = 0; i < list.Count; i++) if (list[i].Taken) l.Add(i); return l.ToArray(); }
        public void Restore(int[] taken) { ResetAll(); if (taken == null) return; foreach (int i in taken) if (i >= 0 && i < list.Count) { list[i].Taken = true; list[i].T.gameObject.SetActive(false); } }
        public void ResetAll() { foreach (var p in list) { p.Taken = false; p.T.gameObject.SetActive(true); } }
        public int Count => list.Count;
    }
}
