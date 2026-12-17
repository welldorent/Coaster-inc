using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoasterInc.Data
{
    /// <summary>Date clé de l'histoire d'un type d'attraction</summary>
    [Serializable]
    public class GlossaryDate
    {
        public int year;
        public string text = "";
    }

    /// <summary>Exemplaire célèbre du monde réel</summary>
    [Serializable]
    public class GlossaryExample
    {
        public string name = "", park = "", city = "", country = "";
        public int year;                // ouverture (0 = inconnue)
        public string note = "";
    }

    /// <summary>Photo d'un exemplaire représentatif d'une décennie (crédit obligatoire : licences Creative Commons)</summary>
    [Serializable]
    public class RidePhoto
    {
        public string file = "";        // Resources/Photos/<file>
        public int from;                // décennie représentée (1950, 1960...)
        public string caption = "";
        public string author = "", license = "", url = "";

        public Texture2D Load() => Resources.Load<Texture2D>(GlossaryDatabase.PHOTO_FOLDER + file);
        public string Credit => $"Photo : {author}, {license}, Wikimedia Commons (recadrée)";
    }

    /// <summary>Page du glossaire d'un type d'attraction (D65)</summary>
    [Serializable]
    public class GlossaryEntry
    {
        public string id = "";          // CoasterData.id
        public string presentation = "";
        public List<GlossaryDate> dates = new List<GlossaryDate>();
        public List<GlossaryExample> examples = new List<GlossaryExample>();
        public List<RidePhoto> photos = new List<RidePhoto>();     // par décennie croissante

        /// <summary>Photo de l'époque : la plus récente qui ne dépasse pas l'année, sinon la première</summary>
        public RidePhoto PhotoAt(int year)
        {
            RidePhoto best = photos.Count > 0 ? photos[0] : null;
            foreach (RidePhoto p in photos) if (p.from <= year) best = p;
            return best;
        }
    }

    /// <summary>Glossaire des attractions (Resources/Data/glossary.json), chargé à la première demande</summary>
    public static class GlossaryDatabase
    {
        public const string PHOTO_FOLDER = "Photos/";
        private const string PATH = "Data/glossary";

        [Serializable] private class EntryList { public List<GlossaryEntry> items = new List<GlossaryEntry>(); }

        private static Dictionary<string, GlossaryEntry> byId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => byId = null;

        /// <summary>Page d'un type d'attraction (null si absente)</summary>
        public static GlossaryEntry Get(string rideId)
        {
            if (byId == null) Load();
            return byId.TryGetValue(rideId, out GlossaryEntry e) ? e : null;
        }

        private static void Load()
        {
            byId = new Dictionary<string, GlossaryEntry>();
            var asset = Resources.Load<TextAsset>(PATH);
            if (asset == null) { Debug.LogError($"[GlossaryDatabase] Fichier introuvable : Resources/{PATH}.json"); return; }
            foreach (GlossaryEntry e in JsonUtility.FromJson<EntryList>(asset.text).items)
            {
                e.photos.Sort((a, b) => a.from.CompareTo(b.from));
                byId[e.id] = e;
            }
        }
    }
}
