using System;
using System.Collections.Generic;
using SurvivalTerminal.Building;

namespace SurvivalTerminal.Save
{
    [Serializable]
    public class GameSaveData
    {
        public int saveVersion = 1;
        public string timestamp;
        public WorldSaveData world = new WorldSaveData();
        public PlayerSaveData player = new PlayerSaveData();
        public List<SavedDinoData> tamedDinos = new List<SavedDinoData>();
        public List<SavedStructureData> structures = new List<SavedStructureData>();
    }

    [Serializable]
    public class WorldSaveData
    {
        public float timeOfDay = 17.8f;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public float[] position = { 0f, 0f, -2.5f };
        public float hp = 100f;
        public float stamina = 100f;
        public float hunger = 100f;
        public float hydration = 100f;
        public float radiation;
        public int selectedHotbarIndex;
        public List<SavedSlotEntry> inventory = new List<SavedSlotEntry>();
    }

    [Serializable]
    public class SavedSlotEntry
    {
        public int slotIndex;
        public string itemId;
        public int count;
    }

    [Serializable]
    public class SavedDinoData
    {
        public string speciesId;
        public string nickname;
        public int level = 1;
        public float[] position = { 2f, 0f, -2f };
        public float hp = 150f;
        public int stance;
        public bool hasSaddle;
        public bool hasArcCoil;
        public int squadSlot = -1;
    }

    [Serializable]
    public class SavedStructureData
    {
        public string buildId;
        public int[] coord = { 0, 0, 0 };
        public int slotType;
        public float rotationY;
        public float hp = 200f;
        public List<StoredItemRecord> storageItems = new List<StoredItemRecord>();
    }
}
