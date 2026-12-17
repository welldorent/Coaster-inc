using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Data;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// Clientèles et attentes cachées (D61) : pages Thématisation et Automatisation de la Planification,
    /// rappel des attentes déjà découvertes, et sous-onglet Contrats > Clientèles (combinaisons dévoilées).
    /// </summary>
    public partial class TestGameplayUI
    {
        private bool showAudiences;
        private Audience selectedAudience = Audience.Family;

        private const float LEVEL_BUTTON_HEIGHT = 84f;    // choix d'un niveau (deux lignes)
        private const float AUDIENCE_TILE_HEIGHT = 112f;

        // ===================================================================
        // PLANIFICATION : THÉMATISATION ET AUTOMATISATION
        // ===================================================================

        private void BuildThemingPage(RectTransform card, Contract contract, CoasterStats stats)
        {
            UIFactory.CreateText(card, "Thématisation : décors" + RequirementTag(LevelDemand(contract.requirements.minDecorLevel, AudienceSystem.DecorLevelName)), 26f, UIFactory.TextMain, bold: true);
            LevelPicker(card, AudienceSystem.MAX_DECOR_LEVEL, stats.decorCap, contract.requirements.minDecorLevel, draft.decorLevel,
                        AudienceSystem.DecorLevelName, AudienceSystem.DecorLevelHint, AxisChart.AxisColor(ProductionAxis.Theming),
                        level => draft.decorLevel = level);
            UIFactory.CreateText(card,
                "Plus les décors sont riches, plus la thématisation demande de compétences cumulées dans les graphiques de conception. " +
                (stats.decorCap < AudienceSystem.MAX_DECOR_LEVEL ? $"Niveau suivant : {NextDecorTech(stats.decorCap)}." : ""),
                20f, UIFactory.TextMuted);
            AudienceHint(card, contract, stats, ProductionAxis.Theming);
        }

        private void BuildAutomationPage(RectTransform card, Contract contract, CoasterStats stats)
        {
            UIFactory.CreateText(card, "Automatisation : sécurité et exploitation" + RequirementTag(LevelDemand(contract.requirements.minAutomationLevel, AudienceSystem.AutomationLevelName)), 26f, UIFactory.TextMain, bold: true);
            LevelPicker(card, AudienceSystem.MAX_AUTOMATION_LEVEL, stats.automationCap, contract.requirements.minAutomationLevel, draft.automationLevel,
                        AudienceSystem.AutomationLevelName, AudienceSystem.AutomationLevelHint, AxisChart.AxisColor(ProductionAxis.Safety),
                        level => draft.automationLevel = level);
            UIFactory.CreateText(card,
                "Plus l'attraction est automatisée, plus l'axe Sécurité & automatisation demande de compétences cumulées. " +
                (stats.automationCap < AudienceSystem.MAX_AUTOMATION_LEVEL ? $"Niveau suivant : {NextAutomationTech(stats.automationCap)}." : ""),
                20f, UIFactory.TextMuted);
            AudienceHint(card, contract, stats, ProductionAxis.Safety);
        }

        private static string LevelDemand(int level, System.Func<int, string> name) => level > 0 ? $"{name(level)} min." : "aucune";

        private static string NextDecorTech(int cap) => cap <= 1
            ? "recherchez la Thématisation"
            : "recherchez une technologie de spectacle (effets, animatronique, projection)";

        private static string NextAutomationTech(int cap) => cap <= 1
            ? "recherchez le Cantonnement automatique"
            : "recherchez la Conception assistée par ordinateur";

        /// <summary>Une rangée de boutons, un par niveau (0 à max) ; les niveaux au-delà de cap sont grisés</summary>
        private void LevelPicker(Transform parent, int max, int cap, int required, int current, System.Func<int, string> name, System.Func<int, string> hint,
                                 Color color, System.Action<int> apply)
        {
            RectTransform row = UIFactory.CreateRow(parent, LEVEL_BUTTON_HEIGHT, 8f);
            for (int level = 0; level <= max; level++)
            {
                int l = level;
                bool on = level == current;
                bool available = level <= cap;
                string label = $"{name(level)}\n<size=17>{(!available ? "à rechercher" : level < required ? "sous l'exigence du client" : hint(level))}</size>";
                Button b = UIFactory.CreateButton(row, label, () => { apply(l); MarkDirty(); }, on ? color : UIFactory.SurfaceAlt,
                                                  LEVEL_BUTTON_HEIGHT, available, 22f);
                TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
                t.overflowMode = TextOverflowModes.Ellipsis;
                if (on) t.color = UIFactory.ContrastText(color);
            }
        }

        /// <summary>
        /// Rappel des clientèles du contrat pour les critères d'une compétence : attentes connues (découvertes à 95/100)
        /// ou mention « inconnues ».
        /// </summary>
        private void AudienceHint(Transform parent, Contract contract, CoasterStats stats, ProductionAxis axis)
        {
            if (contract == null || contract.primaryAudience == Audience.None) return;
            ContractSystem cs = GameManager.Contracts;
            foreach (Audience a in new[] { contract.primaryAudience, contract.secondaryAudience })
            {
                if (a == Audience.None) continue;
                string share = contract.secondaryAudience == Audience.None ? ""
                             : a == contract.primaryAudience ? $" ({GameConstants.AUDIENCE_PRIMARY_SHARE:P0})" : $" ({1f - GameConstants.AUDIENCE_PRIMARY_SHARE:P0})";
                string text;
                Color color;
                if (cs.IsAudienceKnown(a, contract.RideTypeId))
                {
                    float[] e = AudienceSystem.Expectations(a, contract.RideTypeId);
                    var parts = new List<string>();
                    foreach (AudienceCriterion c in AudienceSystem.Criteria)
                        if (AudienceSystem.Axis(c) == axis && AudienceSystem.Applies(c, stats))
                            parts.Add($"{AudienceSystem.CriterionName(c).ToLowerInvariant()} : {AudienceSystem.LevelText(a, c, e)}");
                    text = $"<b>{AudienceSystem.Name(a)}</b>{share} attendent : {string.Join(" · ", parts)}";
                    color = UIFactory.Success;
                }
                else
                {
                    text = $"<b>{AudienceSystem.Name(a)}</b>{share} : attentes inconnues pour ce type (livrez-le avec {GameConstants.AUDIENCE_DISCOVERY_QUALITY:P0} de qualité pour les découvrir)";
                    color = UIFactory.TextMuted;
                }
                TextMeshProUGUI t = UIFactory.CreateText(parent, text, 20f, color);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.overflowMode = TextOverflowModes.Ellipsis;
            }
        }

        // ===================================================================
        // CONTRATS > CLIENTÈLES
        // ===================================================================

        /// <summary>Attentes découvertes, par clientèle : une case par type d'attraction dévoilé</summary>
        private void BuildAudiencesView()
        {
            ContractSystem cs = GameManager.Contracts;
            RectTransform chips = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            foreach (Audience a in AudienceSystem.All)
            {
                Audience audience = a;
                // Pas encore là : case grisée avec son année d'arrivée (D66)
                bool here = Year >= AudienceSystem.ArrivalYear(a) || cs.KnownCount(a) > 0;
                Button b = SubTabButton(chips, $"{AudienceSystem.Name(a)}{(here ? " " : "\n")}<size=18>({(here ? cs.KnownCount(a).ToString() : $"dès {AudienceSystem.ArrivalYear(a)}")})</size>",
                                        selectedAudience == a, UIFactory.Accent, () => { selectedAudience = audience; MarkDirty(); });
                b.interactable = here;
                UIFactory.SetWidth((RectTransform)b.transform, 0f, 1f);
                TextMeshProUGUI label = b.GetComponentInChildren<TextMeshProUGUI>();
                if (!here) label.color = UIFactory.TextMuted;
                label.enableAutoSizing = true;
                label.fontSizeMin = 13f;
                label.fontSizeMax = 22f;
            }

            UIFactory.CreateText(content,
                $"<b>{AudienceSystem.Name(selectedAudience)}</b> : {AudienceSystem.Description(selectedAudience)}. " +
                "Chaque clientèle a ses attentes propres à chaque type d'attraction (vitesse, taille, inversions, décors, automatisation). " +
                $"Elles sont dévoilées ici quand vous livrez ce type pour cette clientèle avec une qualité de {GameConstants.AUDIENCE_DISCOVERY_QUALITY:P0} ou plus.",
                20f, UIFactory.TextMuted);

            var known = new List<CoasterData>();
            foreach (CoasterData t in GameDatabase.Coasters)
                if (cs.IsAudienceKnown(selectedAudience, t.id)) known.Add(t);
            if (known.Count == 0)
            {
                Muted("Aucune attente découverte pour cette clientèle. Visez l'excellence : 95/100 à la livraison.");
                return;
            }
            BuildGrid(known, AUDIENCE_TILE_HEIGHT, AudienceTile, 0f);
        }

        private void AudienceTile(Transform row, CoasterData type)
        {
            RectTransform tile = UIFactory.CreatePanel(row, "Audience_" + type.id, UIFactory.Surface);
            UISprites.MakeRounded(tile.GetComponent<Image>(), 14f);
            UIFactory.AddVertical(tile.gameObject, 2f, new RectOffset(12, 12, 8, 8), fitHeight: false);
            float[] e = AudienceSystem.Expectations(selectedAudience, type.id);
            TextMeshProUGUI name = UIFactory.CreateText(tile, type.coasterName, 21f, UIFactory.TextMain, bold: true);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.enableAutoSizing = true;
            name.fontSizeMin = 15f;
            name.fontSizeMax = 21f;
            // Deux attentes par ligne au plus, chacune de la couleur de sa compétence
            var parts = new List<string>();
            foreach (AudienceCriterion c in AudienceSystem.Criteria)
                if (c != AudienceCriterion.Inversions || type.maxInversions > 0)
                    parts.Add($"<color={UIFactory.Hex(AxisChart.AxisColor(AudienceSystem.Axis(c)))}>{AudienceSystem.CriterionName(c).ToLowerInvariant()} : " +
                              $"{AudienceSystem.LevelText(selectedAudience, c, e)}</color>");
            for (int i = 0; i < parts.Count; i += 2)
            {
                TextMeshProUGUI line = UIFactory.CreateText(tile, i + 1 < parts.Count ? $"{parts[i]} · {parts[i + 1]}" : parts[i], 17f, UIFactory.TextMuted);
                line.enableAutoSizing = true;
                line.fontSizeMin = 13f;
                line.fontSizeMax = 17f;
                line.textWrappingMode = TextWrappingModes.NoWrap;
                line.overflowMode = TextOverflowModes.Ellipsis;
            }
        }

        private void HandleAudienceArrived(Audience a)
        {
            string text = $"Nouvelle clientèle : {AudienceSystem.Name(a)} (Contrats > Clientèles)";
            Log($"<color={UIFactory.Hex(UIFactory.Accent)}>{text}</color>");
            Toast(text, UIFactory.Accent);
        }

        private void HandleAudienceDiscovered(Audience a, string rideTypeId)
        {
            string text = $"Attentes découvertes : {AudienceSystem.Name(a)} x {CalculationSystem.GetTypeName(rideTypeId)} (Contrats > Clientèles)";
            Log($"<color={UIFactory.Hex(UIFactory.Gold)}>{text}</color>");
            Toast(text, UIFactory.Gold);
        }
    }
}
