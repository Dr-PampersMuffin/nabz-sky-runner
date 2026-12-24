using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nabz
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string stage = "FIRST LIGHT";
        public int world;
        public int track; public float s, speed, clock;
        public int pearls, shardsGot, gatesPassed, dronesPopped;
        public float progress;
        public int[] taken = new int[0], gates = new int[0], drones = new int[0];
        public string savedAt;
    }

    /// Save slots: 0 = AUTO (written when the headset comes off or the app loses focus), 1-3 = player slots.
    /// Stored as JSON in PlayerPrefs, versioned; a broken slot is ignored, never crashes the game.
    public static class SaveSystem
    {
        public const int Slots = 4;
        static string Key(int slot) => "nabz.save." + slot;
        public static string SlotName(int slot) => slot == 0 ? "AUTO SAVE" : "SLOT " + slot;

        public static void Write(int slot, SaveData d)
        {
            d.savedAt = DateTime.Now.ToString("dd MMM  HH:mm");
            PlayerPrefs.SetString(Key(slot), JsonUtility.ToJson(d));
            PlayerPrefs.SetInt("nabz.save.last", slot);
            PlayerPrefs.Save();
        }

        public static SaveData Read(int slot)
        {
            try
            {
                string j = PlayerPrefs.GetString(Key(slot), "");
                if (string.IsNullOrEmpty(j)) return null;
                var d = JsonUtility.FromJson<SaveData>(j);
                return d != null && d.version == 1 ? d : null;
            }
            catch { return null; }
        }

        public static bool Any() { for (int i = 0; i < Slots; i++) if (Read(i) != null) return true; return false; }
        public static int Last => PlayerPrefs.GetInt("nabz.save.last", -1);

        public static string Summary(int slot)
        {
            var d = Read(slot);
            if (d == null) return "EMPTY";
            int c = Mathf.RoundToInt(d.clock);
            return $"W{d.world + 1} {d.stage}  {Mathf.RoundToInt(d.progress * 100)}%\n{d.shardsGot} shards   {c / 60}:{c % 60:00}\n{d.savedAt}";
        }

        /// Set by the main menu (CONTINUE / LOAD) before PLAY; the ride reads it once after it builds the stage.
        public static int PendingLoad
        {
            get => PlayerPrefs.GetInt("nabz.pendingLoad", -1);
            set { PlayerPrefs.SetInt("nabz.pendingLoad", value); PlayerPrefs.Save(); }
        }
    }
}
