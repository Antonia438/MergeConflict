using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MergeConflict
{
    [Serializable]
    public class LevelRecord
    {
        public string levelId;
        public bool completed;
        public int stars;          // 1-3
        public int bestIntegrity;  // integridad restante en el mejor intento
        public float bestTime;     // segundos
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public List<LevelRecord> records = new List<LevelRecord>();
    }

    // Guardado en JSON dentro de Application.persistentDataPath.
    // Se identifica cada nivel por el nombre del asset (LevelData.name), no por su posición,
    // así puedes reordenar el catálogo sin perder el progreso.
    public static class SaveSystem
    {
        private static SaveData data;
        private static string FilePath => Path.Combine(Application.persistentDataPath, "mergeconflict_save.json");

        public static SaveData Data
        {
            get { if (data == null) Load(); return data; }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                    if (data == null) data = new SaveData();
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] No se pudo leer el guardado, se crea uno nuevo. {e.Message}");
            }
            data = new SaveData();
        }

        public static void Save()
        {
            try
            {
                // Escribe a un temporal y luego lo mueve: evita corromper el guardado si el juego se cierra a mitad
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Error al guardar: {e.Message}");
            }
        }

        public static LevelRecord GetRecord(string levelId) =>
            Data.records.Find(r => r.levelId == levelId);

        public static bool IsCompleted(string levelId) => GetRecord(levelId)?.completed ?? false;

        public static int TotalCompleted()
        {
            int n = 0;
            foreach (var r in Data.records) if (r.completed) n++;
            return n;
        }

        // 3 estrellas = sin errores, 2 = perdiste menos de la mitad, 1 = lo lograste por los pelos
        public static int CalculateStars(int integrityLeft, int maxIntegrity)
        {
            if (integrityLeft >= maxIntegrity) return 3;
            if (integrityLeft * 2 >= maxIntegrity) return 2;
            return 1;
        }

        public static LevelRecord RecordCompletion(string levelId, int integrityLeft, int maxIntegrity, float time)
        {
            var rec = GetRecord(levelId);
            if (rec == null)
            {
                rec = new LevelRecord { levelId = levelId, bestIntegrity = -1, bestTime = float.MaxValue };
                Data.records.Add(rec);
            }

            rec.completed = true;
            rec.stars = Mathf.Max(rec.stars, CalculateStars(integrityLeft, maxIntegrity));
            rec.bestIntegrity = Mathf.Max(rec.bestIntegrity, integrityLeft);
            rec.bestTime = Mathf.Min(rec.bestTime, time);
            Save();
            return rec;
        }

        public static void ResetAll()
        {
            data = new SaveData();
            Save();
        }
    }
}
