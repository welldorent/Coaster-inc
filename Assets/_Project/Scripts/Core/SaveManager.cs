using System;
using System.IO;
using UnityEngine;
using CoasterInc.Systems;

namespace CoasterInc.Core
{
    /// <summary>
    /// Sauvegarde de la partie en JSON (étape 4, D54).
    ///
    /// Une sauvegarde = un fichier « slot.json » dans Application.persistentDataPath
    /// (sur PC : %USERPROFILE%\AppData\LocalLow\&lt;société&gt;\&lt;produit&gt;\ ; sur Android : stockage privé de l'application).
    /// Deux emplacements : AUTO (automatique : tous les AUTOSAVE_EVERY_MONTHS mois, en quittant, en revenant
    /// à l'accueil) et MANUAL (bouton « Sauvegarder » de Mon entreprise).
    ///
    /// L'écriture passe par un fichier temporaire puis un remplacement : une coupure en pleine écriture
    /// ne corrompt pas la sauvegarde précédente. Le contenu est rassemblé et restauré par GameManager
    /// (GetSaveData / LoadFromSaveData de chaque manager).
    /// </summary>
    public static class SaveManager
    {
        public const string AUTO = "autosave";
        public const string MANUAL = "sauvegarde";

        private static string PathFor(string slot) => Path.Combine(Application.persistentDataPath, $"{slot}.json");

        public static bool Exists(string slot) => File.Exists(PathFor(slot));

        /// <summary>Au moins une sauvegarde existe</summary>
        public static bool AnyExists => Exists(AUTO) || Exists(MANUAL);

        /// <summary>Emplacement le plus récent (null s'il n'y en a aucun)</summary>
        public static string LatestSlot()
        {
            bool auto = Exists(AUTO), manual = Exists(MANUAL);
            if (auto && manual) return File.GetLastWriteTimeUtc(PathFor(AUTO)) >= File.GetLastWriteTimeUtc(PathFor(MANUAL)) ? AUTO : MANUAL;
            return auto ? AUTO : manual ? MANUAL : null;
        }

        public static bool Write(string slot, GameSaveData data)
        {
            try
            {
                string path = PathFor(slot);
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Écriture impossible ({slot}) : {e.Message}");
                return false;
            }
        }

        public static GameSaveData Read(string slot)
        {
            try
            {
                string path = PathFor(slot);
                if (!File.Exists(path)) return null;
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
                if (data == null || data.time == null) return null;
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Lecture impossible ({slot}) : {e.Message}");
                return null;
            }
        }

        public static void Delete(string slot)
        {
            try { if (Exists(slot)) File.Delete(PathFor(slot)); }
            catch (Exception e) { Debug.LogError($"[SaveManager] Suppression impossible ({slot}) : {e.Message}"); }
        }

        /// <summary>Résumé lisible d'une sauvegarde (« Coaster Inc · mars 1953 ») ou null</summary>
        public static string Describe(string slot)
        {
            GameSaveData d = Read(slot);
            if (d == null) return null;
            return $"{d.companyName} · {TimeManager.GetMonthName(d.time.month).ToLowerInvariant()} {d.time.year}";
        }
    }

    /// <summary>Contenu complet d'une sauvegarde</summary>
    [Serializable]
    public class GameSaveData
    {
        public int version;
        public string savedAt;
        public string companyName;
        public int difficulty;
        public int speedIndex;
        public float monthElapsed;

        public TimeData time;
        public FinanceData finance;
        public ReputationData reputation;
        public ContractSaveData contracts;
        public TechnologySaveData technologies;
        public PatentSaveData patents;
        public CompetitorSaveData competitors;
        public StaffSaveData staff;
        public ResearchSaveData research;
        public CoasterSaveData coasters;
    }
}
