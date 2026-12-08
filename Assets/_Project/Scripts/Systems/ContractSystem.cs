using UnityEngine;
using System;
using System.Collections.Generic;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Système de gestion des contrats.
    /// Génère, gère et résout les contrats de conception de montagnes russes.
    /// C'est le cœur du gameplay de la Partie 1 du jeu.
    ///
    /// Les exigences d'un contrat suivent le niveau technologique réel de l'époque
    /// (CalculationSystem.GetEraCapability) et ses montants (plafond de construction payé par le client, honoraires du joueur) découlent du coût estimé
    /// d'un coaster qui y répond : un contrat est donc toujours réalisable et rentable
    /// pour qui possède les bonnes technologies.
    /// </summary>
    public class ContractSystem : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static ContractSystem _instance;
        public static ContractSystem Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindAnyObjectByType<ContractSystem>();
                return _instance;
            }
        }

        // ===================================================================
        // PARAMÈTRES DE GÉNÉRATION (indexés par difficulté : Easy, Medium, Hard, Expert)
        // ===================================================================

        /// <summary>Vitesse exigée, en part de la vitesse maximale de l'époque (min, max)</summary>
        private static readonly Vector2[] SPEED_RATIO   = { new(0.55f, 0.75f), new(0.70f, 0.88f), new(0.85f, 0.97f), new(0.95f, 1.08f) };

        /// <summary>Longueur exigée, en position dans la plage du type (min, max)</summary>
        private static readonly Vector2[] LENGTH_RATIO  = { new(0.00f, 0.20f), new(0.15f, 0.45f), new(0.40f, 0.70f), new(0.65f, 1.00f) };

        /// <summary>Plafond du coût de construction (payé par le client) en multiple du coût estimé (min, max)</summary>
        private static readonly Vector2[] COST_CAP_MARGIN = { new(1.35f, 1.70f), new(1.40f, 1.80f), new(1.50f, 1.90f), new(1.60f, 2.00f) };

        /// <summary>Honoraires du bureau d'études en part du coût de construction estimé (min, max)</summary>
        private static readonly Vector2[] FEE_RATE = { new(0.35f, 0.50f), new(0.45f, 0.65f), new(0.55f, 0.80f), new(0.70f, 1.00f) };

        /// <summary>Arrondi des montants affichés (€)</summary>
        private const float MONEY_ROUNDING = 500f;

        /// <summary>Mois de marge sur le délai de construction estimé (min, max inclus)</summary>
        private static readonly Vector2Int[] DEADLINE_SLACK = { new(1, 3), new(2, 4), new(3, 6), new(4, 8) };

        /// <summary>Multiplicateur de récompense de réputation</summary>
        private static readonly float[] REPUTATION_MULTIPLIER = { 1f, 2f, 4f, 8f };

        /// <summary>Types de contrats générés pour l'instant</summary>
        private static readonly ContractType[] GENERATED_TYPES = { ContractType.BidContract, ContractType.DirectOrder, ContractType.Partnership };

        /// <summary>Poids d'un type de coaster que le joueur sait déjà construire</summary>
        private const float UNLOCKED_TYPE_WEIGHT = 2f;

        // ===================================================================
        // ÉTAT DES CONTRATS
        // ===================================================================

        [Header("=== CONTRATS ===")]

        [Tooltip("Contrats actuellement disponibles (non acceptés)")]
        [SerializeField] private List<Contract> availableContracts = new List<Contract>();

        [Tooltip("Contrats acceptés et en cours de réalisation")]
        [SerializeField] private List<Contract> activeContracts = new List<Contract>();

        [Tooltip("Historique des contrats terminés")]
        [SerializeField] private List<Contract> completedContracts = new List<Contract>();

        [Tooltip("Compteur pour générer des IDs uniques")]
        [SerializeField] private int nextContractId = 1;

        public IReadOnlyList<Contract> AvailableContracts => availableContracts;
        public IReadOnlyList<Contract> ActiveContracts    => activeContracts;
        public IReadOnlyList<Contract> CompletedContracts => completedContracts;

        public int TotalContractsWon    => completedContracts.FindAll(c => c.status == ContractStatus.Completed).Count;
        public int TotalContractsFailed => completedContracts.FindAll(c => c.status == ContractStatus.Failed).Count;
        public bool CanAcceptMore       => activeContracts.Count < GameConstants.MAX_ACTIVE_CONTRACTS;

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action<List<Contract>> OnContractsGenerated;
        public event Action<Contract> OnContractAccepted;
        public event Action<Contract> OnContractCompleted;
        public event Action<Contract> OnContractFailed;
        public event Action<Contract> OnContractExpired;

        // ===================================================================
        // LIFECYCLE UNITY
        // ===================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
        }

        // ===================================================================
        // INITIALISATION
        // ===================================================================

        public void Initialize()
        {
            availableContracts.Clear();
            activeContracts.Clear();
            completedContracts.Clear();
            nextContractId = 1;

            int year  = GameManager.Time != null ? GameManager.Time.CurrentYear  : GameConstants.STARTING_YEAR;
            int month = GameManager.Time != null ? GameManager.Time.CurrentMonth : 1;
            GenerateMonthlyContracts(year, month);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] Initialisé — {availableContracts.Count} contrats disponibles");
        }

        public void Reset() => Initialize();

        // ===================================================================
        // TICK MENSUEL (appelé par le GameManager, APRÈS la production)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            ExpireOldContracts(year, month);
            AdvanceActiveContracts();
            GenerateMonthlyContracts(year, month);
        }

        // ===================================================================
        // GÉNÉRATION DE CONTRATS
        // ===================================================================

        /// <summary>
        /// Génère un lot de nouveaux contrats adaptés à l'époque et à la réputation du joueur
        /// </summary>
        private void GenerateMonthlyContracts(int year, int month)
        {
            int room = GameConstants.MAX_AVAILABLE_CONTRACTS - availableContracts.Count;
            if (room <= 0) return;

            int toGenerate = Mathf.Min(room, UnityEngine.Random.Range(
                GameConstants.CONTRACTS_PER_MONTH_AVG - GameConstants.CONTRACTS_VARIANCE,
                GameConstants.CONTRACTS_PER_MONTH_AVG + GameConstants.CONTRACTS_VARIANCE + 1));

            float reputation = GameManager.Reputation != null ? GameManager.Reputation.CurrentReputation : GameConstants.STARTING_REPUTATION;
            List<Contract> newContracts = new List<Contract>();

            for (int i = 0; i < toGenerate; i++)
            {
                Contract contract = GenerateContract(year, month, reputation);
                if (contract == null) break;
                availableContracts.Add(contract);
                newContracts.Add(contract);
            }

            if (newContracts.Count > 0)
                OnContractsGenerated?.Invoke(newContracts);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] {newContracts.Count} nouveaux contrats générés ({year})");
        }

        /// <summary>
        /// Génère un contrat procédural selon l'époque et la réputation
        /// </summary>
        private Contract GenerateContract(int year, int month, float reputation)
        {
            CoasterData coaster = PickCoasterType(year);
            if (coaster == null) return null;

            ContractDifficulty difficulty = GetDifficultyForReputation(reputation);
            int d = (int)difficulty;
            ContractType type = GENERATED_TYPES[UnityEngine.Random.Range(0, reputation < 35f ? 2 : GENERATED_TYPES.Length)];

            ContractRequirements requirements = GenerateRequirements(difficulty, coaster, year);

            // Bureau d'études : le client paie la construction (dans la limite de son plafond),
            // le joueur touche des honoraires à la livraison
            float estimatedCost = CalculationSystem.EstimateCost(coaster, requirements.minSpeed, requirements.minTrackLength, requirements.minInversions, year);
            float costCap = RoundMoney(estimatedCost * UnityEngine.Random.Range(COST_CAP_MARGIN[d].x, COST_CAP_MARGIN[d].y));
            float fee = RoundMoney(estimatedCost * UnityEngine.Random.Range(FEE_RATE[d].x, FEE_RATE[d].y));

            // Délai : construction estimée + marge
            int buildMonths = CalculationSystem.EstimateBuildMonths(coaster, requirements.minTrackLength, requirements.minInversions);
            int duration = buildMonths + UnityEngine.Random.Range(DEADLINE_SLACK[d].x, DEADLINE_SLACK[d].y + 1);

            int expiryMonth = month + GameConstants.CONTRACT_VALIDITY_MONTHS;
            int expiryYear  = year;
            while (expiryMonth > 12) { expiryMonth -= 12; expiryYear++; }

            return new Contract
            {
                id              = nextContractId++,
                clientName      = GenerateClientName(type, year),
                title           = GenerateTitle(coaster.coasterType, type),
                description     = GenerateDescription(difficulty),
                type            = type,
                coasterType     = coaster.coasterType,
                difficulty      = difficulty,
                status          = ContractStatus.Available,
                fee             = fee,
                costCap         = costCap,
                durationMonths  = duration,
                monthsRemaining = duration,
                expiryYear      = expiryYear,
                expiryMonth     = expiryMonth,
                requirements    = requirements,
                reputationReward = GameConstants.REPUTATION_GAIN_CONTRACT * REPUTATION_MULTIPLIER[d],
                creationYear    = year,
                creationMonth   = month
            };
        }

        // ===================================================================
        // ACTIONS DU JOUEUR
        // ===================================================================

        /// <summary>
        /// Accepte un contrat disponible (rien n'est versé à la signature : les honoraires sont payés à la livraison)
        /// </summary>
        public bool AcceptContract(int contractId)
        {
            Contract contract = availableContracts.Find(c => c.id == contractId);
            if (contract == null)
            {
                Debug.LogWarning($"[ContractSystem] Contrat {contractId} introuvable");
                return false;
            }

            if (!CanAcceptMore)
            {
                Debug.LogWarning($"[ContractSystem] Trop de contrats actifs (max {GameConstants.MAX_ACTIVE_CONTRACTS})");
                return false;
            }

            availableContracts.Remove(contract);
            contract.status = ContractStatus.InProgress;
            activeContracts.Add(contract);

            OnContractAccepted?.Invoke(contract);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] Contrat accepté : {contract.title} ({contract.fee:N0} € d'honoraires à la livraison)");

            return true;
        }

        /// <summary>
        /// Abandonne un contrat accepté (traité comme un échec)
        /// </summary>
        public void AbandonContract(int contractId)
        {
            Contract contract = activeContracts.Find(c => c.id == contractId);
            if (contract != null) FailContract(contract, "Abandon");
        }

        /// <summary>
        /// Livre un coaster pour un contrat actif (appelé par le CoasterManager)
        /// </summary>
        public void DeliverContract(int contractId, ContractDelivery delivery)
        {
            Contract contract = activeContracts.Find(c => c.id == contractId);
            if (contract == null) return;

            if (EvaluateDelivery(contract, delivery))
                CompleteContract(contract, delivery);
            else
                FailContract(contract, "Livraison non conforme");
        }

        // ===================================================================
        // RÉSOLUTION DE CONTRATS
        // ===================================================================

        /// <summary>
        /// Avance le compteur de mois de tous les contrats actifs. Une fois la date limite passée,
        /// le contrat continue (pénalité de retard à la livraison) jusqu'à CONTRACT_LATE_MAX_MONTHS de retard :
        /// au-delà, le client le résilie.
        /// </summary>
        private void AdvanceActiveContracts()
        {
            for (int i = activeContracts.Count - 1; i >= 0; i--)
            {
                Contract contract = activeContracts[i];
                contract.monthsRemaining--;

                if (contract.MonthsLate > GameConstants.CONTRACT_LATE_MAX_MONTHS)
                    FailContract(contract, "Plus d'un an de retard : contrat résilié par le client");
            }
        }

        /// <summary>Part des honoraires retenue pour un retard donné (en mois)</summary>
        public static float LatePenaltyRate(int monthsLate) =>
            monthsLate <= 0 ? 0f
          : monthsLate <= GameConstants.CONTRACT_LATE_SHORT_MONTHS ? GameConstants.CONTRACT_LATE_SHORT_PENALTY
          : GameConstants.CONTRACT_LATE_LONG_PENALTY;

        /// <summary>Indemnité due au client en cas de résiliation ou d'abandon</summary>
        public static float CancelPenalty(Contract c) => Mathf.Round(c.fee * GameConstants.CONTRACT_CANCEL_PENALTY);

        private static float RoundMoney(float amount) => Mathf.Max(MONEY_ROUNDING, Mathf.Round(amount / MONEY_ROUNDING) * MONEY_ROUNDING);

        /// <summary>
        /// Vérifie que la livraison satisfait les exigences du contrat
        /// </summary>
        private bool EvaluateDelivery(Contract contract, ContractDelivery delivery)
        {
            ContractRequirements req = contract.requirements;

            if (delivery.coasterType != contract.coasterType) return false;
            if (delivery.maxSpeed    < req.minSpeed)          return false;
            if (delivery.trackLength < req.minTrackLength)    return false;
            if (delivery.inversions  < req.minInversions)     return false;

            return true;
        }

        /// <summary>
        /// Marque un contrat comme réussi et distribue les récompenses
        /// </summary>
        private void CompleteContract(Contract contract, ContractDelivery delivery)
        {
            activeContracts.Remove(contract);
            contract.status = ContractStatus.Completed;
            contract.deliveredQuality = delivery.qualityScore;
            completedContracts.Add(contract);

            // Honoraires - pénalité de retard + prime de qualité
            contract.monthsLateAtDelivery = contract.MonthsLate;
            contract.latePenalty = Mathf.Round(contract.fee * LatePenaltyRate(contract.monthsLateAtDelivery));
            contract.qualityBonus = delivery.qualityScore >= GameConstants.QUALITY_BONUS_THRESHOLD
                ? Mathf.Round(contract.fee * GameConstants.QUALITY_BONUS_RATE) : 0f;
            float payment = contract.fee - contract.latePenalty + contract.qualityBonus;
            contract.finalPayment = payment;

            GameManager.Finance?.AddMoney(payment, $"Honoraires : {contract.title}");

            // Réputation : entière à l'heure, réduite en cas de petit retard, nulle au-delà
            int late = contract.monthsLateAtDelivery;
            float reputationShare = late <= 0 ? 1f
                                  : late <= GameConstants.CONTRACT_LATE_SHORT_MONTHS ? GameConstants.CONTRACT_LATE_REPUTATION_SHARE : 0f;
            bool isExceptional = late <= 0 && delivery.qualityScore >= GameConstants.QUALITY_EXCEPTIONAL_THRESHOLD;
            GameManager.Reputation?.OnContractCompleted(contract.reputationReward * reputationShare, isExceptional);

            OnContractCompleted?.Invoke(contract);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] ✓ Contrat réussi : {contract.title} (+{payment:N0}€, qualité {delivery.qualityScore:P0})");
        }

        /// <summary>
        /// Marque un contrat comme échoué et applique les pénalités (le découvert est possible)
        /// </summary>
        private void FailContract(Contract contract, string reason)
        {
            activeContracts.Remove(contract);
            contract.status = ContractStatus.Failed;
            contract.failureReason = reason;
            completedContracts.Add(contract);

            float penalty = CancelPenalty(contract);
            contract.latePenalty = penalty;
            if (penalty > 0f)
                GameManager.Finance?.RemoveMoney(penalty, $"Indemnité contrat perdu : {contract.title}", allowDebt: true);

            GameManager.Reputation?.OnContractFailed();
            OnContractFailed?.Invoke(contract);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] ✗ Contrat échoué : {contract.title} ({reason}) (-{penalty:N0}€)");
        }

        /// <summary>
        /// Retire les offres non acceptées arrivées à expiration
        /// </summary>
        private void ExpireOldContracts(int year, int month)
        {
            for (int i = availableContracts.Count - 1; i >= 0; i--)
            {
                Contract c = availableContracts[i];
                bool expired = (year > c.expiryYear) || (year == c.expiryYear && month >= c.expiryMonth);
                if (!expired) continue;

                availableContracts.RemoveAt(i);
                c.status = ContractStatus.Expired;
                OnContractExpired?.Invoke(c);

                if (GameConstants.DEBUG_MODE)
                    Debug.Log($"[ContractSystem] Contrat expiré : {c.title}");
            }
        }

        // ===================================================================
        // HELPERS DE GÉNÉRATION PROCÉDURALE
        // ===================================================================

        private ContractDifficulty GetDifficultyForReputation(float reputation)
        {
            if (reputation >= 75f) return GetWeightedDifficulty(0.1f, 0.2f, 0.4f, 0.3f);
            if (reputation >= 55f) return GetWeightedDifficulty(0.2f, 0.4f, 0.3f, 0.1f);
            if (reputation >= 35f) return GetWeightedDifficulty(0.4f, 0.4f, 0.2f, 0.0f);
            return GetWeightedDifficulty(0.7f, 0.3f, 0.0f, 0.0f);
        }

        private ContractDifficulty GetWeightedDifficulty(float easy, float medium, float hard, float expert)
        {
            float r = UnityEngine.Random.value;
            if (r < easy)                 return ContractDifficulty.Easy;
            if (r < easy + medium)        return ContractDifficulty.Medium;
            if (r < easy + medium + hard) return ContractDifficulty.Hard;
            return ContractDifficulty.Expert;
        }

        /// <summary>
        /// Choisit un type de coaster demandé par les clients : ceux qui existent
        /// historiquement à cette date, plus ceux que le joueur a inventés en avance.
        /// Les types que le joueur sait construire sont plus fréquents.
        /// </summary>
        private CoasterData PickCoasterType(int year)
        {
            var candidates = new List<CoasterData>();
            var weights = new List<float>();
            var unlocked = CoasterManager.Instance != null ? CoasterManager.Instance.GetUnlockedCoasterTypes() : new List<CoasterData>();

            foreach (var c in GameDatabase.Coasters)
            {
                bool playerCanBuild = unlocked.Contains(c);
                if (c.yearInvented > year && !playerCanBuild) continue;
                candidates.Add(c);
                weights.Add(playerCanBuild ? UNLOCKED_TYPE_WEIGHT : 1f);
            }
            if (candidates.Count == 0) return null;

            float total = 0f;
            foreach (float w in weights) total += w;
            float r = UnityEngine.Random.value * total;
            for (int i = 0; i < candidates.Count; i++)
            {
                r -= weights[i];
                if (r <= 0f) return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        /// <summary>
        /// Exigences calées sur ce que l'époque sait faire avec ce type de coaster
        /// </summary>
        private ContractRequirements GenerateRequirements(ContractDifficulty difficulty, CoasterData coaster, int year)
        {
            int d = (int)difficulty;
            CalculationSystem.GetEraCapability(coaster, year, out float eraSpeed, out int eraInversions);

            float speed = eraSpeed * UnityEngine.Random.Range(SPEED_RATIO[d].x, SPEED_RATIO[d].y);
            speed = Mathf.Max(25f, Mathf.Round(speed / 5f) * 5f);

            float lengthT = UnityEngine.Random.Range(LENGTH_RATIO[d].x, LENGTH_RATIO[d].y);
            float length = Mathf.Lerp(coaster.minTrackLength, coaster.maxTrackLength, lengthT);
            length = Mathf.Round(length / 50f) * 50f;

            int inversions = difficulty switch
            {
                ContractDifficulty.Easy   => 0,
                ContractDifficulty.Medium => UnityEngine.Random.Range(0, Mathf.Min(2, eraInversions) + 1),
                ContractDifficulty.Hard   => UnityEngine.Random.Range(Mathf.Min(1, eraInversions), Mathf.Min(4, eraInversions) + 1),
                _                         => UnityEngine.Random.Range(Mathf.Min(3, eraInversions), eraInversions + 1)
            };

            return new ContractRequirements { minSpeed = speed, minTrackLength = length, minInversions = inversions };
        }

        // ===================================================================
        // GÉNÉRATEURS DE TEXTE PROCÉDURAL
        // ===================================================================

        private string GenerateClientName(ContractType type, int year)
        {
            string[] smallParks = { "Parc des Lilas", "Fun Valley", "Wonder Land", "Star Park", "Happy Gardens" };
            string[] bigParks   = { "Euroland Entertainment", "Pacific Parks Inc.", "Global Thrills Corp.", "Atlantic Leisure Group" };
            string[] fairs      = { "Fête Foraine de Lyon", "Grand Cirque Mobile", "Carnival Express", "Foire du Midi" };

            if (year < 1970)
                return UnityEngine.Random.value < 0.3f
                    ? fairs[UnityEngine.Random.Range(0, fairs.Length)]
                    : smallParks[UnityEngine.Random.Range(0, smallParks.Length)];
            return UnityEngine.Random.value < 0.6f
                ? smallParks[UnityEngine.Random.Range(0, smallParks.Length)]
                : bigParks[UnityEngine.Random.Range(0, bigParks.Length)];
        }

        private string GenerateTitle(CoasterType type, ContractType contractType)
        {
            string coasterName = CalculationSystem.GetTypeName(type);
            return contractType switch
            {
                ContractType.BidContract => $"Appel d'offres — {coasterName}",
                ContractType.Partnership => $"Partenariat — {coasterName}",
                _                        => $"Commande — {coasterName}"
            };
        }

        private string GenerateDescription(ContractDifficulty difficulty)
        {
            string[] easyDesc   = { "Attraction familiale pour un public jeune.", "Coaster accessible pour tous les âges.", "Manège doux pour familles avec enfants." };
            string[] mediumDesc = { "Attraction grand public avec quelques sensations.", "Coaster équilibré entre plaisir et accessibilité.", "Attraction polyvalente pour tout public." };
            string[] hardDesc   = { "Attraction à sensations fortes pour amateurs.", "Coaster intense nécessitant une expertise technique.", "Attraction de haute performance." };
            string[] expertDesc = { "Chef-d'œuvre technique de renommée mondiale.", "Coaster record d'exception.", "Attraction iconique destinée à marquer l'histoire." };

            string[] pool = difficulty switch
            {
                ContractDifficulty.Easy   => easyDesc,
                ContractDifficulty.Medium => mediumDesc,
                ContractDifficulty.Hard   => hardDesc,
                _                         => expertDesc
            };
            return pool[UnityEngine.Random.Range(0, pool.Length)];
        }

        /// <summary>Nom français d'une difficulté</summary>
        public static string GetDifficultyName(ContractDifficulty d) => d switch
        {
            ContractDifficulty.Easy   => "Facile",
            ContractDifficulty.Medium => "Moyen",
            ContractDifficulty.Hard   => "Difficile",
            _                         => "Expert"
        };

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        public ContractSaveData GetSaveData() => new ContractSaveData
        {
            availableContracts = new List<Contract>(availableContracts),
            activeContracts    = new List<Contract>(activeContracts),
            completedContracts = new List<Contract>(completedContracts),
            nextContractId     = nextContractId
        };

        public void LoadFromSaveData(ContractSaveData data)
        {
            availableContracts = new List<Contract>(data.availableContracts);
            activeContracts    = new List<Contract>(data.activeContracts);
            completedContracts = new List<Contract>(data.completedContracts);
            nextContractId     = data.nextContractId;
        }

        // ===================================================================
        // DEBUG
        // ===================================================================

#if UNITY_EDITOR
        [ContextMenu("Forcer génération contrats")]
        private void DebugGenerate() => GenerateMonthlyContracts(
            GameManager.Time?.CurrentYear ?? GameConstants.STARTING_YEAR,
            GameManager.Time?.CurrentMonth ?? 1);

        [ContextMenu("Accepter premier contrat")]
        private void DebugAcceptFirst()
        {
            if (availableContracts.Count > 0) AcceptContract(availableContracts[0].id);
        }

        [ContextMenu("Afficher contrats disponibles")]
        private void DebugPrintContracts()
        {
            foreach (var c in availableContracts)
                Debug.Log($"[ContractSystem] #{c.id} {c.title} | honoraires {c.fee:N0} € | {c.durationMonths} mois | {c.difficulty}");
        }
#endif
    }

    // ===================================================================
    // TYPES ASSOCIÉS
    // ===================================================================

    /// <summary>Difficulté d'un contrat</summary>
    public enum ContractDifficulty { Easy, Medium, Hard, Expert }

    /// <summary>
    /// Représente un contrat complet
    /// </summary>
    [Serializable]
    public class Contract
    {
        public int              id;
        public string           clientName;
        public string           title;
        public string           description;
        public ContractType     type;
        public CoasterType      coasterType;
        public ContractDifficulty difficulty;
        public ContractStatus   status;

        [Header("Finances (bureau d'études : le client paie la construction)")]
        [Tooltip("Honoraires versés à la livraison")]
        public float fee;
        [Tooltip("Coût de construction maximal accepté par le client (payé par lui)")]
        public float costCap;
        [Tooltip("Somme réellement versée à la livraison (honoraires - retard + prime)")]
        public float finalPayment;
        [Tooltip("Pénalité de retard retenue, ou indemnité payée en cas de résiliation")]
        public float latePenalty;
        public float qualityBonus;
        public int monthsLateAtDelivery;

        [Header("Délais")]
        public int durationMonths;
        public int monthsRemaining;
        public int expiryYear;
        public int expiryMonth;

        [Header("Exigences")]
        public ContractRequirements requirements;

        [Header("Récompenses")]
        public float reputationReward;

        [Header("Résultat")]
        public float deliveredQuality;
        public string failureReason;

        [Header("Métadonnées")]
        public int creationYear;
        public int creationMonth;

        /// <summary>
        /// Retard actuel (en mois) si le coaster était livré maintenant : 0 jusqu'à l'échéance
        /// (monthsRemaining >= 0), puis 1, 2, 3... La livraison est décidée par le joueur, à tout moment.
        /// </summary>
        public int MonthsLate => Mathf.Max(0, -monthsRemaining);

        /// <summary>Retard prévu pour une construction de buildMonths mois lancée maintenant</summary>
        public int ExpectedMonthsLate(int buildMonths) => Mathf.Max(0, buildMonths - monthsRemaining);
    }

    /// <summary>
    /// Exigences techniques minimales d'un contrat
    /// </summary>
    [Serializable]
    public struct ContractRequirements
    {
        [Tooltip("Vitesse maximale minimale requise (km/h)")]
        public float minSpeed;

        [Tooltip("Longueur minimale du circuit (mètres)")]
        public float minTrackLength;

        [Tooltip("Nombre minimum d'inversions")]
        public int minInversions;
    }

    /// <summary>
    /// Coaster livré au client, évalué par rapport au contrat
    /// </summary>
    [Serializable]
    public struct ContractDelivery
    {
        [Tooltip("Type du coaster livré")]
        public CoasterType coasterType;

        [Tooltip("Vitesse maximale du coaster livré (km/h)")]
        public float maxSpeed;

        [Tooltip("Longueur du circuit livré (mètres)")]
        public float trackLength;

        [Tooltip("Nombre d'inversions du coaster livré")]
        public int inversions;

        [Tooltip("Score de qualité global entre 0 et 1 (primes et réputation)")]
        [Range(0f, 1f)]
        public float qualityScore;
    }

    /// <summary>Données de sauvegarde du ContractSystem</summary>
    [Serializable]
    public class ContractSaveData
    {
        public List<Contract> availableContracts = new List<Contract>();
        public List<Contract> activeContracts    = new List<Contract>();
        public List<Contract> completedContracts = new List<Contract>();
        public int nextContractId = 1;
    }
}
