using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using CoasterInc.Core;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// Interface de test pour valider le gameplay de base
    /// Affiche : Date, Argent, Réputation, Contrats disponibles
    /// À remplacer par la vraie UI plus tard — sert uniquement à tester
    /// </summary>
    public class TestGameplayUI : MonoBehaviour
    {
        // ===================================================================
        // RÉFÉRENCES UI — À assigner dans l'Inspector Unity
        // ===================================================================

        [Header("=== PANNEAU DATE & STATS ===")]
        [SerializeField] private Text textDate;
        [SerializeField] private Text textMoney;
        [SerializeField] private Text textReputation;
        [SerializeField] private Text textRepLevel;

        [Header("=== PANNEAU CONTRATS ===")]
        [SerializeField] private Transform contractListParent;   // Parent pour les boutons de contrats
        [SerializeField] private GameObject contractButtonPrefab; // Prefab d'un bouton contrat

        [Header("=== BOUTONS DE CONTRÔLE ===")]
        [SerializeField] private Button btnPause;
        [SerializeField] private Button btnSpeed1;
        [SerializeField] private Button btnSpeed2;
        [SerializeField] private Button btnSpeed3;

        [Header("=== LOG DE DEBUG ===")]
        [SerializeField] private Text textLog;

        // ===================================================================
        // ÉTAT INTERNE
        // ===================================================================

        private List<GameObject> contractButtons = new List<GameObject>();

        // ===================================================================
        // LIFECYCLE
        // ===================================================================

        private void Start()
        {
            // Démarrer une nouvelle partie automatiquement en mode test
            GameManager.Instance.StartNewGame(GameDifficulty.Normal);

            // Abonnements aux événements
            SubscribeToEvents();

            // Configurer les boutons de contrôle
            SetupControlButtons();

            // Mise à jour initiale de l'UI
            RefreshAllUI();

            Log("Jeu démarré ! Janvier 1950.");
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        // ===================================================================
        // ABONNEMENTS AUX ÉVÉNEMENTS
        // ===================================================================

        private void SubscribeToEvents()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnMonthPassed += OnMonthPassed;
                TimeManager.Instance.OnYearPassed  += OnYearPassed;
                TimeManager.Instance.OnSeasonChanged += OnSeasonChanged;
            }

            if (ContractSystem.Instance != null)
            {
                ContractSystem.Instance.OnContractsGenerated += OnContractsGenerated;
                ContractSystem.Instance.OnContractAccepted   += OnContractAccepted;
                ContractSystem.Instance.OnContractCompleted  += OnContractCompleted;
                ContractSystem.Instance.OnContractFailed     += OnContractFailed;
            }

            if (GameManager.Reputation != null)
                GameManager.Reputation.OnLevelUnlocked += OnReputationLevelUnlocked;
        }

        private void UnsubscribeFromEvents()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnMonthPassed   -= OnMonthPassed;
                TimeManager.Instance.OnYearPassed    -= OnYearPassed;
                TimeManager.Instance.OnSeasonChanged -= OnSeasonChanged;
            }

            if (ContractSystem.Instance != null)
            {
                ContractSystem.Instance.OnContractsGenerated -= OnContractsGenerated;
                ContractSystem.Instance.OnContractAccepted   -= OnContractAccepted;
                ContractSystem.Instance.OnContractCompleted  -= OnContractCompleted;
                ContractSystem.Instance.OnContractFailed     -= OnContractFailed;
            }

            if (GameManager.Reputation != null)
                GameManager.Reputation.OnLevelUnlocked -= OnReputationLevelUnlocked;
        }

        // ===================================================================
        // CALLBACKS ÉVÉNEMENTS
        // ===================================================================

        private void OnMonthPassed(int year, int month)
        {
            RefreshAllUI();
        }

        private void OnYearPassed(int year)
        {
            Log($"📅 Nouvelle année : {year} !");
            RefreshAllUI();
        }

        private void OnSeasonChanged(Season season)
        {
            Log($"🌿 Nouvelle saison : {TimeManager.GetSeasonName(season)}");
        }

        private void OnContractsGenerated(List<Contract> contracts)
        {
            Log($"📋 {contracts.Count} nouveaux contrats disponibles !");
            RefreshContractList();
        }

        private void OnContractAccepted(Contract contract)
        {
            Log($"✅ Contrat accepté : {contract.title} (+{contract.advancePayment:N0}€ d'avance)");
            RefreshAllUI();
        }

        private void OnContractCompleted(Contract contract)
        {
            float solde = contract.budget - contract.advancePayment;
            Log($"🏆 Contrat réussi : {contract.title} (+{solde:N0}€)");
            RefreshAllUI();
        }

        private void OnContractFailed(Contract contract)
        {
            Log($"❌ Contrat échoué : {contract.title}");
            RefreshAllUI();
        }

        private void OnReputationLevelUnlocked(ReputationLevel level)
        {
            Log($"⭐ Nouveau niveau de réputation : {ReputationManager.GetLevelName(level)} !");
        }

        // ===================================================================
        // MISE À JOUR DE L'UI
        // ===================================================================

        private void RefreshAllUI()
        {
            RefreshStats();
            RefreshContractList();
        }

        private void RefreshStats()
        {
            // Date
            if (textDate != null && TimeManager.Instance != null)
                textDate.text = TimeManager.Instance.FormattedDate;

            // Argent
            if (textMoney != null && GameManager.Finance != null)
                textMoney.text = $"{GameManager.Finance.CurrentMoney:N0} €";

            // Réputation
            if (GameManager.Reputation != null)
            {
                if (textReputation != null)
                    textReputation.text = $"{GameManager.Reputation.CurrentReputation:F1} / 100";
                if (textRepLevel != null)
                    textRepLevel.text = ReputationManager.GetLevelName(GameManager.Reputation.CurrentLevel);
            }
        }

        private void RefreshContractList()
        {
            if (contractListParent == null || ContractSystem.Instance == null) return;

            // Nettoyer les anciens boutons
            foreach (var btn in contractButtons)
                Destroy(btn);
            contractButtons.Clear();

            // Créer un bouton par contrat disponible
            foreach (var contract in ContractSystem.Instance.AvailableContracts)
            {
                GameObject btnGO = CreateContractButton(contract);
                contractButtons.Add(btnGO);
            }
        }

        private GameObject CreateContractButton(Contract contract)
        {
            // Créer un bouton simple si pas de prefab assigné
            GameObject go = contractButtonPrefab != null
                ? Instantiate(contractButtonPrefab, contractListParent)
                : CreateDefaultContractButton(contractListParent);

            // Texte du bouton
            Text btnText = go.GetComponentInChildren<Text>();
            if (btnText != null)
            {
                btnText.text = $"[{contract.difficulty}] {contract.title}\n" +
                               $"Client : {contract.clientName}\n" +
                               $"Budget : {contract.budget:N0}€ | {contract.durationMonths} mois\n" +
                               $"Exigences : ≥{contract.requirements.minSpeed}km/h, ≥{contract.requirements.minTrackLength}m";
            }

            // Action du bouton
            Button btn = go.GetComponent<Button>();
            if (btn != null)
            {
                int contractId = contract.id;
                btn.onClick.AddListener(() => OnContractButtonClicked(contractId));
            }

            return go;
        }

        private void OnContractButtonClicked(int contractId)
        {
            ContractSystem.Instance?.AcceptContract(contractId);
        }

        // ===================================================================
        // CONFIGURATION DES BOUTONS DE CONTRÔLE
        // ===================================================================

        private void SetupControlButtons()
        {
            btnPause?.onClick.AddListener(()  => TimeManager.Instance?.TogglePause());
            btnSpeed1?.onClick.AddListener(() => TimeManager.Instance?.SetTimeSpeed(1f));
            btnSpeed2?.onClick.AddListener(() => TimeManager.Instance?.SetTimeSpeed(2f));
            btnSpeed3?.onClick.AddListener(() => TimeManager.Instance?.SetTimeSpeed(3f));
        }

        // ===================================================================
        // LOG DE DEBUG
        // ===================================================================

        private Queue<string> logLines = new Queue<string>();
        private const int MAX_LOG_LINES = 8;

        private void Log(string message)
        {
            logLines.Enqueue(message);
            if (logLines.Count > MAX_LOG_LINES)
                logLines.Dequeue();

            if (textLog != null)
                textLog.text = string.Join("\n", logLines);

            Debug.Log($"[TestUI] {message}");
        }

        // ===================================================================
        // CRÉATION DE BOUTON PAR DÉFAUT (sans prefab)
        // ===================================================================

        private GameObject CreateDefaultContractButton(Transform parent)
        {
            GameObject go = new GameObject("ContractButton");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 90f);

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.3f, 0.4f, 1f);

            Button btn = go.AddComponent<Button>();

            GameObject textGO = new GameObject("Text");
            textGO.transform.SetParent(go.transform, false);

            RectTransform textRT = textGO.AddComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(8, 4);
            textRT.offsetMax = new Vector2(-8, -4);

            Text text = textGO.AddComponent<Text>();
            text.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize  = 11;
            text.color     = Color.white;
            text.alignment = TextAnchor.UpperLeft;

            return go;
        }
    }
}
