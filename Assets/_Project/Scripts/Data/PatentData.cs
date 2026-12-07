using UnityEngine;

namespace CoasterInc.Data
{
    /// <summary>
    /// Brevet : découverte généraliste (matériau, électronique, informatique...), distincte des
    /// technologies applicatives de l'arbre de recherche qui l'exploitent (TechnologyData.requiredPatents).
    /// Découvert par le joueur (bureau de recherche externe, plus tard ses propres scientifiques)
    /// ou par la concurrence à sa date historique. Créé en mémoire par GameDatabase depuis patents.json.
    /// </summary>
    [CreateAssetMenu(fileName = "Patent_New", menuName = "Coaster Inc/Data/Patent", order = 3)]
    public class PatentData : ScriptableObject
    {
        [Tooltip("Identifiant unique (JSON, sauvegardes)")]
        public string id = "";

        public string patentName = "";

        [TextArea(2, 4)]
        public string description = "";

        public PatentField field = PatentField.Materials;

        [Tooltip("Première année où le joueur peut financer la découverte (mode Histoire)")]
        public int availableFromYear = 1950;

        [Tooltip("Année historique du dépôt : si le joueur ne l'a pas découvert avant, la concurrence le détient")]
        public int historicalYear = 1950;

        [TextArea(1, 3)]
        public string historicalNote = "";

        [Tooltip("Coût de la découverte en € de 1950 (multiplié par l'inflation)")]
        public float researchCost = 10000f;

        [Tooltip("Durée de la découverte (mois)")]
        public int researchMonths = 6;
    }
}
