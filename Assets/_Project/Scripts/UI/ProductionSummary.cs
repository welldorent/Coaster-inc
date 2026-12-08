using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Data;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    // =======================================================================
    // RÉSUMÉ EN DIRECT D'UN PROJET (salariés libres, bugs, alignement, qualité)
    // =======================================================================

    /// <summary>Texte d'état d'un projet, mis à jour à chaque image, et bouton Livrer affiché quand c'est prêt</summary>
    public class ProductionSummary : MonoBehaviour
    {
        private CoasterProject project;
        private TextMeshProUGUI text;
        private GameObject deliverButton;

        public static ProductionSummary Create(Transform parent, CoasterProject project, Action onDeliver)
        {
            RectTransform box = UIFactory.CreateCard(parent);
            var layout = box.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 8f;
            ProductionSummary s = box.gameObject.AddComponent<ProductionSummary>();
            s.project = project;
            s.text = UIFactory.CreateText(box, "", 19f, UIFactory.TextMain);
            Button b = UIFactory.CreateButton(box, "Livrer", () => onDeliver?.Invoke(), UIFactory.Success, 60f, fontSize: 24f);
            s.deliverButton = b.gameObject;
            return s;
        }

        private void Update()
        {
            if (project == null || text == null) return;
            CoasterManager cm = GameManager.Coasters;
            string quality = $"{project.EstimatedQuality * 100f:F0} %";
            text.text =
                $"Salariés libres : <b>{cm.FreeStaff}</b> / {cm.TotalStaff}" + (cm.FreeStaff == 0 ? " <size=16>(- sur un axe pour le libérer)</size>" : "") + "\n" +
                $"Difficulté <b>{project.difficulty}/{GameConstants.MAX_TECH_DIFFICULTY}</b> · {project.monthsTotal} mois théoriques\n" +
                $"Écoulés : {project.monthsElapsed} mois · avancement <b>{project.Progress * 100f:F0} %</b>\n" +
                $"Alignement : <b>{project.Alignment * 100f:F0} %</b> · <color=#E63946>Bugs : <b>{project.defects}</b></color>\n" +
                $"Qualité estimée : <b>{quality}</b>" +
                (project.IsReady ? "\n<color=#2A9D8F><b>Prêt à livrer</b></color> : les salariés restés dessus corrigent les bugs." : "");
            deliverButton.SetActive(project.IsReady);
        }
    }
}
