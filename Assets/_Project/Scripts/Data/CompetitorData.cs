using UnityEngine;

namespace CoasterInc.Data
{
    /// <summary>
    /// Entreprise concurrente (fictive) : bureau d'études de montagnes russes.
    /// Créée en mémoire par GameDatabase depuis competitors.json ; simulée par CompetitorManager.
    /// </summary>
    [CreateAssetMenu(fileName = "Competitor_New", menuName = "Coaster Inc/Data/Competitor", order = 4)]
    public class CompetitorData : ScriptableObject
    {
        public string id = "";
        public string companyName = "";
        public string country = "";

        [Tooltip("Année d'entrée sur le marché")]
        public int foundedYear = 1950;

        [Tooltip("Valeur à la création, en € de 1950 (multipliée par l'inflation)")]
        public float initialValue = 100000f;

        [Tooltip("Croissance annuelle moyenne de la valeur, hors inflation")]
        public float growth = 0.05f;

        [Tooltip("Écart type mensuel de la valeur (aléas)")]
        public float volatility = 0.01f;

        [Tooltip("Nombre moyen de coasters inaugurés par an")]
        public float coastersPerYear = 0.6f;
    }
}
