using UnityEngine;
using System;
using System.Collections.Generic;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Système de gestion des contrats.
    /// Génère, gère et résout les contrats de conception d'attractions (tous types, D55).
    /// Environ CONTRACT_UNLOCKED_SHARE des offres portent sur un type que le joueur maîtrise déjà ; les autres
    /// sur n'importe quel type existant dont les brevets sont découverts (par le joueur ou la concurrence).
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
            if (month == 1)
                foreach (Audience a in AudienceSystem.All)
                    if (year == AudienceSystem.ArrivalYear(a) && year > GameConstants.STARTING_YEAR) OnAudienceArrived?.Invoke(a);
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
            CoasterData coaster = PickRideType(year);
            if (coaster == null) return null;

            ContractDifficulty difficulty = GetDifficultyForReputation(reputation);
            int d = (int)difficulty;
            ContractType type = GENERATED_TYPES[UnityEngine.Random.Range(0, reputation < 35f ? 2 : GENERATED_TYPES.Length)];

            // Cahier des charges complet du client (coût, délai), puis la part qu'il impose vraiment (D67)
            ContractRequirements full = GenerateRequirements(difficulty, coaster, year);
            ContractRequirements requirements = KeepSome(full, coaster, out float imposedShare);
            AudienceSystem.Pick(coaster, difficulty, year, out Audience primaryAudience, out Audience secondaryAudience);

            // Bureau d'études : le client paie la construction (dans la limite de son plafond),
            // le joueur touche des honoraires à la livraison
            float estimatedCost = CalculationSystem.EstimateCost(coaster, full.minSpeed, full.minTrackLength, full.minHeight, full.minInversions, year);
            float levelsCost = CalculationSystem.LevelsCost(coaster, full.minDecorLevel, full.minAutomationLevel, year);
            float costCap = RoundMoney(Mathf.Max((estimatedCost + levelsCost) * UnityEngine.Random.Range(COST_CAP_MARGIN[d].x, COST_CAP_MARGIN[d].y),
                IdealCost(coaster, full, primaryAudience, secondaryAudience, year) * GameConstants.COST_CAP_IDEAL_MARGIN));
            float feeBonus = primaryAudience == Audience.RecordHunters ? GameConstants.RECORD_HUNTERS_FEE : 1f;
            feeBonus *= Mathf.Lerp(GameConstants.FEE_FACTOR_FREE, GameConstants.FEE_FACTOR_ALL, imposedShare);   // plus d'exigences, meilleurs honoraires
            float fee = RoundMoney(estimatedCost * feeBonus * UnityEngine.Random.Range(FEE_RATE[d].x, FEE_RATE[d].y));

            // Délai : construction estimée + marge
            int buildMonths = CalculationSystem.EstimateBuildMonths(coaster, full.minTrackLength, full.minInversions);
            int duration = buildMonths + UnityEngine.Random.Range(DEADLINE_SLACK[d].x, DEADLINE_SLACK[d].y + 1);

            int expiryMonth = month + GameConstants.CONTRACT_VALIDITY_MONTHS;
            int expiryYear  = year;
            while (expiryMonth > 12) { expiryMonth -= 12; expiryYear++; }

            return new Contract
            {
                id              = nextContractId++,
                clientName      = GenerateClientName(type, year),
                title           = GenerateTitle(coaster, type),
                description     = GenerateDescription(difficulty),
                type            = type,
                coasterType     = coaster.coasterType,
                rideTypeId      = coaster.id,
                difficulty      = difficulty,
                status          = ContractStatus.Available,
                fee             = fee,
                costCap         = costCap,
                durationMonths  = duration,
                monthsRemaining = duration,
                expiryYear      = expiryYear,
                expiryMonth     = expiryMonth,
                requirements    = requirements,
                primaryAudience = primaryAudience,
                secondaryAudience = secondaryAudience,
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

            // Pas de contrat que le joueur ne sait pas concevoir (type et technologies maîtrisés)
            string blocked = CalculationSystem.ContractBlockReason(contract);
            if (blocked != null)
            {
                if (GameConstants.DEBUG_MODE) Debug.Log($"[ContractSystem] Contrat {contractId} refusé : {blocked}");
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

            if (!string.IsNullOrEmpty(delivery.rideTypeId) ? delivery.rideTypeId != contract.RideTypeId
                                                           : delivery.coasterType != contract.coasterType) return false;
            if (delivery.maxSpeed    < req.minSpeed)          return false;
            if (delivery.trackLength < req.minTrackLength)    return false;
            if (delivery.height      < req.minHeight)         return false;
            if (delivery.inversions  < req.minInversions)     return false;
            if (delivery.decorLevel  < req.minDecorLevel)     return false;
            if (delivery.automationLevel < req.minAutomationLevel) return false;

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
            if (late <= 0 && delivery.qualityScore >= GameConstants.QUALITY_BONUS_THRESHOLD)
                StaffManager.Instance?.BoostTeamMorale(GameConstants.MORALE_SUCCESS_BONUS);

            // Qualité exceptionnelle : les attentes de ses clientèles pour ce type sont dévoilées (D61)
            if (delivery.qualityScore >= GameConstants.AUDIENCE_DISCOVERY_QUALITY)
                foreach (Audience a in new[] { contract.primaryAudience, contract.secondaryAudience })
                    if (a != Audience.None && DiscoverAudience(a, contract.RideTypeId))
                        OnAudienceDiscovered?.Invoke(a, contract.RideTypeId);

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
        /// Type d'attraction demandé par un client (D55) :
        /// - CONTRACT_UNLOCKED_SHARE des offres : un type que le joueur maîtrise déjà ;
        /// - les autres : au hasard parmi les types qui existent à cette date (ou que le joueur maîtrise en avance)
        ///   et dont tous les brevets sont découverts, par le joueur ou par la concurrence.
        /// </summary>
        private CoasterData PickRideType(int year)
        {
            TechnologyManager tm = TechnologyManager.Instance;
            PatentManager pm = PatentManager.Instance;
            var unlocked = tm != null ? tm.GetUnlockedRides() : new List<CoasterData>();

            if (unlocked.Count > 0 && UnityEngine.Random.value < GameConstants.CONTRACT_UNLOCKED_SHARE)
                return unlocked[UnityEngine.Random.Range(0, unlocked.Count)];

            var pool = new List<CoasterData>();
            foreach (CoasterData c in GameDatabase.Coasters)
            {
                bool mastered = unlocked.Contains(c);
                if (!mastered && c.yearInvented > year) continue;
                if (pm != null && !pm.RidePatentsDiscovered(c)) continue;
                pool.Add(c);
            }
            if (pool.Count == 0) return unlocked.Count > 0 ? unlocked[UnityEngine.Random.Range(0, unlocked.Count)] : null;
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        /// <summary>
        /// Exigences calées sur ce que l'époque sait faire avec ce type de coaster
        /// </summary>
        private ContractRequirements GenerateRequirements(ContractDifficulty difficulty, CoasterData coaster, int year)
        {
            int d = (int)difficulty;
            CalculationSystem.GetEraCapability(coaster, year, out float eraSpeed, out int eraInversions);

            float speed = eraSpeed * UnityEngine.Random.Range(SPEED_RATIO[d].x, SPEED_RATIO[d].y);
            float speedStep = coaster.maxSpeed >= 50f ? 5f : 1f;
            speed = Mathf.Clamp(Mathf.Round(speed / speedStep) * speedStep, CalculationSystem.MinSpeed(coaster), Mathf.Max(CalculationSystem.MinSpeed(coaster), eraSpeed));

            float lengthT = UnityEngine.Random.Range(LENGTH_RATIO[d].x, LENGTH_RATIO[d].y);
            CalculationSystem.SizeCaps(coaster, t => t.unlockedAtStart || t.historicalFirstYear <= year, out float eraLength, out float eraHeight);
            float length = Mathf.Lerp(coaster.minTrackLength, eraLength, lengthT);
            float range = eraLength - coaster.minTrackLength;
            float lengthStep = range >= 500f ? 50f : range >= 100f ? 10f : 1f;
            length = Mathf.Clamp(Mathf.Round(length / lengthStep) * lengthStep, coaster.minTrackLength, eraLength);

            float height = coaster.HasHeight
                ? Mathf.Round(Mathf.Lerp(coaster.minHeight, eraHeight, UnityEngine.Random.Range(LENGTH_RATIO[d].x, LENGTH_RATIO[d].y))) : 0f;

            int inversions = difficulty switch
            {
                ContractDifficulty.Easy   => 0,
                ContractDifficulty.Medium => UnityEngine.Random.Range(0, Mathf.Min(2, eraInversions) + 1),
                ContractDifficulty.Hard   => UnityEngine.Random.Range(Mathf.Min(1, eraInversions), Mathf.Min(4, eraInversions) + 1),
                _                         => UnityEngine.Random.Range(Mathf.Min(3, eraInversions), eraInversions + 1)
            };

            CalculationSystem.EraLevels(year, out int eraDecor, out int eraAutomation);
            return new ContractRequirements
            {
                minSpeed = speed, minTrackLength = length, minHeight = height, minInversions = inversions,
                minDecorLevel = RandomLevel(d, eraDecor), minAutomationLevel = RandomLevel(d, eraAutomation)
            };
        }

        /// <summary>Niveau de décors ou d'automatisation demandé : 1 à 2 pour un contrat facile, jusqu'à 3 pour les plus durs</summary>
        private static int RandomLevel(int difficulty, int eraLevel) =>
            Mathf.Min(eraLevel, UnityEngine.Random.Range(difficulty >= 3 ? 2 : 1, difficulty >= 2 ? 4 : 3));

        /// <summary>
        /// Ce que le client impose vraiment (D67) : d'aucune exigence (carte blanche) à toutes, au hasard, sans tenir
        /// compte du public visé (une exigence peut le contredire : au joueur de trouver le compromis). 0 = pas d'exigence.
        /// </summary>
        private static ContractRequirements KeepSome(ContractRequirements full, CoasterData type, out float imposedShare)
        {
            float mood = UnityEngine.Random.value;
            float share = mood < GameConstants.REQUIREMENTS_EXTREME_CHANCE ? 0f
                        : mood > 1f - GameConstants.REQUIREMENTS_EXTREME_CHANCE ? 1f : UnityEngine.Random.value;
            int possible = 0, kept = 0;
            // Une exigence égale au minimum du type n'en est pas une
            bool Keep(bool meaningful)
            {
                if (!meaningful) return false;
                possible++;
                if (share <= 0f || UnityEngine.Random.value > share) return false;
                kept++;
                return true;
            }
            var r = new ContractRequirements
            {
                minSpeed           = Keep(full.minSpeed > CalculationSystem.MinSpeed(type)) ? full.minSpeed : 0f,
                minTrackLength     = Keep(full.minTrackLength > type.minTrackLength) ? full.minTrackLength : 0f,
                minHeight          = Keep(full.minHeight > type.minHeight) ? full.minHeight : 0f,
                minInversions      = Keep(full.minInversions > 0) ? full.minInversions : 0,
                minDecorLevel      = Keep(full.minDecorLevel > 0) ? full.minDecorLevel : 0,
                minAutomationLevel = Keep(full.minAutomationLevel > 0) ? full.minAutomationLevel : 0
            };
            imposedShare = possible > 0 ? (float)kept / possible : 0f;
            return r;
        }

        /// <summary>Coût d'un plan qui tient le cahier des charges et satisfait le public visé : le budget du client doit le permettre</summary>
        private static float IdealCost(CoasterData type, ContractRequirements full, Audience primary, Audience secondary, int year)
        {
            float[] e = AudienceSystem.Expectations(new Contract { rideTypeId = type.id, primaryAudience = primary, secondaryAudience = secondary }, out _);
            CalculationSystem.GetEraCapability(type, year, out float eraSpeed, out int eraInversions);
            CalculationSystem.SizeCaps(type, t => t.unlockedAtStart || t.historicalFirstYear <= year, out float eraLength, out float eraHeight);
            CalculationSystem.EraLevels(year, out int eraDecor, out int eraAutomation);
            float minSpeed = CalculationSystem.MinSpeed(type);
            float size = e[(int)AudienceCriterion.Size];
            return CalculationSystem.EstimateCost(type,
                       Mathf.Max(full.minSpeed, Mathf.Lerp(minSpeed, eraSpeed, e[(int)AudienceCriterion.Speed])),
                       Mathf.Max(full.minTrackLength, Mathf.Lerp(type.minTrackLength, eraLength, size)),
                       type.HasHeight ? Mathf.Max(full.minHeight, Mathf.Lerp(type.minHeight, eraHeight, size)) : 0f,
                       Mathf.Max(full.minInversions, Mathf.RoundToInt(eraInversions * e[(int)AudienceCriterion.Inversions])), year)
                 + CalculationSystem.LevelsCost(type,
                       Mathf.Max(full.minDecorLevel, Mathf.Min(eraDecor, e[(int)AudienceCriterion.Decor] * AudienceSystem.MAX_DECOR_LEVEL)),
                       Mathf.Max(full.minAutomationLevel, Mathf.Min(eraAutomation, e[(int)AudienceCriterion.Automation] * AudienceSystem.MAX_AUTOMATION_LEVEL)), year);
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

        private string GenerateTitle(CoasterData ride, ContractType contractType)
        {
            string coasterName = ride.coasterName;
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
            nextContractId     = nextContractId,
            knownAudiences     = new List<string>(knownAudiences)
        };

        public void LoadFromSaveData(ContractSaveData data)
        {
            availableContracts = new List<Contract>(data.availableContracts);
            activeContracts    = new List<Contract>(data.activeContracts);
            completedContracts = new List<Contract>(data.completedContracts);
            nextContractId     = data.nextContractId;
            knownAudiences     = new HashSet<string>(data.knownAudiences ?? new List<string>());

            // Anciennes sauvegardes : contrats sans clientèle
            foreach (List<Contract> list in new[] { availableContracts, activeContracts })
                foreach (Contract c in list)
                    if (c.primaryAudience == Audience.None)
                        AudienceSystem.Pick(GameDatabase.GetCoaster(c.RideTypeId), c.difficulty, c.creationYear, out c.primaryAudience, out c.secondaryAudience);
        }

        // ===================================================================
        // CLIENTÈLES (D61)
        // ===================================================================

        private HashSet<string> knownAudiences = new HashSet<string>();

        /// <summary>Une clientèle a été dévoilée pour un type d'attraction (qualité de 95 % ou plus)</summary>
        public event Action<Audience, string> OnAudienceDiscovered;

        /// <summary>Une nouvelle clientèle apparaît dans les contrats (D66)</summary>
        public event Action<Audience> OnAudienceArrived;

        /// <summary>Le joueur connaît-il les attentes de cette clientèle pour ce type d'attraction ?</summary>
        public bool IsAudienceKnown(Audience a, string rideTypeId) => knownAudiences.Contains(AudienceSystem.Key(a, rideTypeId));

        /// <summary>Nombre de combinaisons découvertes pour une clientèle</summary>
        public int KnownCount(Audience a)
        {
            int n = 0;
            string prefix = $"{(int)a}|";
            foreach (string k in knownAudiences) if (k.StartsWith(prefix)) n++;
            return n;
        }

        /// <summary>Dévoile une combinaison ; vrai si elle était encore inconnue</summary>
        public bool DiscoverAudience(Audience a, string rideTypeId) => knownAudiences.Add(AudienceSystem.Key(a, rideTypeId));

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
        [Tooltip("Type d'attraction demandé (coasters.json, D55)")]
        public string           rideTypeId;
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

        /// <summary>CONTRAT TEST (à supprimer) : toutes les recherches sont considérées comme faites, pour essayer l'interface</summary>
        [NonSerialized] public bool isTest;

        [Header("Clientèle cible (D61)")]
        public Audience primaryAudience;
        public Audience secondaryAudience;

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

        /// <summary>Type d'attraction demandé (les sauvegardes antérieures n'ont que la catégorie de coaster)</summary>
        public string RideTypeId
        {
            get
            {
                if (!string.IsNullOrEmpty(rideTypeId)) return rideTypeId;
                CoasterData c = GameDatabase.GetCoaster(coasterType);
                return c != null ? c.id : "wooden";
            }
        }

        /// <summary>Retard prévu pour une construction de buildMonths mois lancée maintenant</summary>
        public int ExpectedMonthsLate(int buildMonths) => Mathf.Max(0, buildMonths - monthsRemaining);
    }

    /// <summary>
    /// Exigences minimales d'un contrat ; 0 = le client n'impose rien pour ce paramètre (D67)
    /// </summary>
    [Serializable]
    public struct ContractRequirements
    {
        [Tooltip("Vitesse maximale minimale requise (km/h)")]
        public float minSpeed;

        [Tooltip("Longueur minimale du circuit (mètres)")]
        public float minTrackLength;

        [Tooltip("Hauteur minimale (mètres), montagnes russes seulement (D63)")]
        public float minHeight;

        [Tooltip("Nombre minimum d'inversions")]
        public int minInversions;

        [Tooltip("Niveau de décors minimal (D67)")]
        public int minDecorLevel;

        [Tooltip("Niveau d'automatisation minimal (D67)")]
        public int minAutomationLevel;
    }

    /// <summary>
    /// Coaster livré au client, évalué par rapport au contrat
    /// </summary>
    [Serializable]
    public struct ContractDelivery
    {
        [Tooltip("Type du coaster livré")]
        public CoasterType coasterType;

        [Tooltip("Type d'attraction livré")]
        public string rideTypeId;

        [Tooltip("Vitesse maximale du coaster livré (km/h)")]
        public float maxSpeed;

        [Tooltip("Longueur du circuit livré (mètres)")]
        public float trackLength;

        [Tooltip("Hauteur livrée (mètres)")]
        public float height;

        [Tooltip("Nombre d'inversions du coaster livré")]
        public int inversions;

        [Tooltip("Niveaux de décors et d'automatisation livrés")]
        public int decorLevel;
        public int automationLevel;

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
        public List<string> knownAudiences = new List<string>();   // « clientèle|type » dévoilés (D61)
    }
}
