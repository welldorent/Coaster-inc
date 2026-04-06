using UnityEngine;
using System;
using System.Collections.Generic;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Système de gestion des contrats
    /// Génère, gère et résout les contrats de conception de montagnes russes.
    /// C'est le cœur du gameplay de la Partie 1 du jeu.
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
                    _instance = FindFirstObjectByType<ContractSystem>();
                return _instance;
            }
        }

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

        // Propriétés publiques
        public IReadOnlyList<Contract> AvailableContracts => availableContracts;
        public IReadOnlyList<Contract> ActiveContracts    => activeContracts;
        public IReadOnlyList<Contract> CompletedContracts => completedContracts;

        public int TotalContractsWon  => completedContracts.FindAll(c => c.status == ContractStatus.Completed).Count;
        public int TotalContractsFailed => completedContracts.FindAll(c => c.status == ContractStatus.Failed).Count;

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        /// <summary>Déclenché quand de nouveaux contrats sont générés</summary>
        public event Action<List<Contract>> OnContractsGenerated;

        /// <summary>Déclenché quand un contrat est accepté</summary>
        public event Action<Contract> OnContractAccepted;

        /// <summary>Déclenché quand un contrat est réussi</summary>
        public event Action<Contract> OnContractCompleted;

        /// <summary>Déclenché quand un contrat est échoué</summary>
        public event Action<Contract> OnContractFailed;

        /// <summary>Déclenché quand un contrat expire (non accepté à temps)</summary>
        public event Action<Contract> OnContractExpired;

        // ===================================================================
        // DONNÉES INTERNES
        // ===================================================================

        /// <summary>Compteur pour générer des IDs uniques</summary>
        private int nextContractId = 1;

        // ===================================================================
        // LIFECYCLE UNITY
        // ===================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
        }

        private void OnEnable()
        {
            if (CoasterInc.Core.TimeManager.Instance != null)
                CoasterInc.Core.TimeManager.Instance.OnMonthPassed += HandleMonthPassed;
        }

        private void OnDisable()
        {
            if (CoasterInc.Core.TimeManager.Instance != null)
                CoasterInc.Core.TimeManager.Instance.OnMonthPassed -= HandleMonthPassed;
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

            // Générer les premiers contrats au démarrage
            GenerateMonthlyContracts(GameConstants.STARTING_YEAR, 1);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] Initialisé — {availableContracts.Count} contrats disponibles");
        }

        public void Reset() => Initialize();

        // ===================================================================
        // TICK MENSUEL
        // ===================================================================

        private void HandleMonthPassed(int year, int month)
        {
            // 1. Faire expirer les vieux contrats disponibles
            ExpireOldContracts(year, month);

            // 2. Faire avancer les contrats actifs
            AdvanceActiveContracts();

            // 3. Générer de nouveaux contrats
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
            // Ne pas dépasser le max de contrats disponibles
            if (availableContracts.Count >= 6) return;

            int toGenerate = UnityEngine.Random.Range(
                GameConstants.CONTRACTS_PER_MONTH_AVG - GameConstants.CONTRACTS_VARIANCE,
                GameConstants.CONTRACTS_PER_MONTH_AVG + GameConstants.CONTRACTS_VARIANCE + 1
            );

            float reputation = CoasterInc.Core.GameManager.Reputation?.CurrentReputation ?? GameConstants.STARTING_REPUTATION;
            List<Contract> newContracts = new List<Contract>();

            for (int i = 0; i < toGenerate; i++)
            {
                Contract contract = GenerateContract(year, month, reputation);
                availableContracts.Add(contract);
                newContracts.Add(contract);
            }

            OnContractsGenerated?.Invoke(newContracts);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] {newContracts.Count} nouveaux contrats générés ({year})");
        }

        /// <summary>
        /// Génère un contrat procédural selon l'époque et la réputation
        /// </summary>
        private Contract GenerateContract(int year, int month, float reputation)
        {
            // Déterminer la difficulté selon la réputation
            ContractDifficulty difficulty = GetDifficultyForReputation(reputation);

            // Choisir un type de contrat
            ContractType type = GetRandomContractType(reputation);

            // Choisir un type de coaster selon l'époque
            CoasterType coasterType = GetAvailableCoasterType(year);

            // Calculer le budget selon la difficulté et l'époque
            float budget = CalculateBudget(difficulty, year);

            // Calculer le délai de réalisation en mois
            int durationMonths = CalculateDuration(difficulty);

            // Calculer la date d'expiration (contrat valide 2 mois)
            int expiryMonth = month + 2;
            int expiryYear  = year;
            if (expiryMonth > 12) { expiryMonth -= 12; expiryYear++; }

            // Générer les exigences minimales
            ContractRequirements requirements = GenerateRequirements(difficulty, coasterType, year);

            return new Contract
            {
                id              = nextContractId++,
                clientName      = GenerateClientName(type, year),
                title           = GenerateTitle(coasterType, type),
                description     = GenerateDescription(coasterType, difficulty),
                type            = type,
                coasterType     = coasterType,
                difficulty      = difficulty,
                status          = ContractStatus.Available,
                budget          = budget,
                advancePayment  = budget * 0.3f,        // 30% à la signature
                durationMonths  = durationMonths,
                monthsRemaining = durationMonths,
                expiryYear      = expiryYear,
                expiryMonth     = expiryMonth,
                requirements    = requirements,
                reputationReward = GetReputationReward(difficulty),
                creationYear    = year,
                creationMonth   = month
            };
        }

        // ===================================================================
        // ACTIONS DU JOUEUR
        // ===================================================================

        /// <summary>
        /// Accepte un contrat disponible
        /// </summary>
        public bool AcceptContract(int contractId)
        {
            Contract contract = availableContracts.Find(c => c.id == contractId);
            if (contract == null)
            {
                Debug.LogWarning($"[ContractSystem] Contrat {contractId} introuvable");
                return false;
            }

            // Vérifier qu'on n'a pas trop de contrats actifs
            if (activeContracts.Count >= 3)
            {
                Debug.LogWarning("[ContractSystem] Trop de contrats actifs (max 3)");
                return false;
            }

            // Déplacer vers les contrats actifs
            availableContracts.Remove(contract);
            contract.status = ContractStatus.InProgress;
            activeContracts.Add(contract);

            // Verser l'avance
            CoasterInc.Core.GameManager.Finance?.AddMoney(
                contract.advancePayment,
                $"Avance contrat : {contract.title}"
            );

            OnContractAccepted?.Invoke(contract);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] Contrat accepté : {contract.title} (+{contract.advancePayment:N0}€ d'avance)");

            return true;
        }

        /// <summary>
        /// Termine manuellement un contrat actif (le joueur déclare la livraison)
        /// </summary>
        public void DeliverContract(int contractId, ContractDelivery delivery)
        {
            Contract contract = activeContracts.Find(c => c.id == contractId);
            if (contract == null) return;

            bool success = EvaluateDelivery(contract, delivery);

            if (success)
                CompleteContract(contract, delivery);
            else
                FailContract(contract, "Livraison insuffisante");
        }

        // ===================================================================
        // RÉSOLUTION DE CONTRATS
        // ===================================================================

        /// <summary>
        /// Avance le compteur de mois de tous les contrats actifs
        /// </summary>
        private void AdvanceActiveContracts()
        {
            for (int i = activeContracts.Count - 1; i >= 0; i--)
            {
                Contract contract = activeContracts[i];
                contract.monthsRemaining--;
                activeContracts[i] = contract;

                // Délai dépassé → échec automatique
                if (contract.monthsRemaining <= 0)
                    FailContract(contract, "Délai dépassé");
            }
        }

        /// <summary>
        /// Évalue si la livraison satisfait les exigences du contrat
        /// </summary>
        private bool EvaluateDelivery(Contract contract, ContractDelivery delivery)
        {
            ContractRequirements req = contract.requirements;

            if (delivery.maxSpeed    < req.minSpeed)       return false;
            if (delivery.trackLength < req.minTrackLength) return false;
            if (delivery.inversions  < req.minInversions)  return false;

            return true;
        }

        /// <summary>
        /// Marque un contrat comme réussi et distribue les récompenses
        /// </summary>
        private void CompleteContract(Contract contract, ContractDelivery delivery)
        {
            activeContracts.Remove(contract);
            contract.status = ContractStatus.Completed;
            completedContracts.Add(contract);

            // Paiement du solde (budget - avance déjà versée)
            float finalPayment = contract.budget - contract.advancePayment;
            CoasterInc.Core.GameManager.Finance?.AddMoney(
                finalPayment,
                $"Solde contrat : {contract.title}"
            );

            // Récompense réputation
            bool isExceptional = delivery.qualityScore >= 0.9f;
            CoasterInc.Core.GameManager.Reputation?.OnContractCompleted(isExceptional);

            OnContractCompleted?.Invoke(contract);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] ✓ Contrat réussi : {contract.title} (+{finalPayment:N0}€)");
        }

        /// <summary>
        /// Marque un contrat comme échoué et applique les pénalités
        /// </summary>
        private void FailContract(Contract contract, string reason)
        {
            activeContracts.Remove(contract);
            contract.status = ContractStatus.Failed;
            completedContracts.Add(contract);

            // Pénalité financière (50% de l'avance à rembourser)
            float penalty = contract.advancePayment * GameConstants.CONTRACT_FAILURE_PENALTY;
            CoasterInc.Core.GameManager.Finance?.RemoveMoney(
                penalty,
                $"Pénalité contrat échoué : {contract.title}"
            );

            // Perte de réputation
            CoasterInc.Core.GameManager.Reputation?.OnContractFailed();

            OnContractFailed?.Invoke(contract);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ContractSystem] ✗ Contrat échoué : {contract.title} ({reason}) (-{penalty:N0}€)");
        }

        /// <summary>
        /// Expire les contrats disponibles trop vieux
        /// </summary>
        private void ExpireOldContracts(int year, int month)
        {
            for (int i = availableContracts.Count - 1; i >= 0; i--)
            {
                Contract c = availableContracts[i];
                bool expired = (year > c.expiryYear) ||
                               (year == c.expiryYear && month >= c.expiryMonth);

                if (expired)
                {
                    availableContracts.RemoveAt(i);
                    c.status = ContractStatus.Lost;
                    OnContractExpired?.Invoke(c);

                    if (GameConstants.DEBUG_MODE)
                        Debug.Log($"[ContractSystem] Contrat expiré : {c.title}");
                }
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
            if (r < easy)               return ContractDifficulty.Easy;
            if (r < easy + medium)      return ContractDifficulty.Medium;
            if (r < easy + medium + hard) return ContractDifficulty.Hard;
            return ContractDifficulty.Expert;
        }

        private ContractType GetRandomContractType(float reputation)
        {
            // Au début surtout des appels d'offres, partenariats débloqués plus tard
            if (reputation < 35f)
                return UnityEngine.Random.value < 0.7f ? ContractType.BidContract : ContractType.DirectOrder;
            return (ContractType)UnityEngine.Random.Range(0, 3);
        }

        private CoasterType GetAvailableCoasterType(int year)
        {
            // Coasters disponibles selon l'époque historique
            List<CoasterType> available = new List<CoasterType> { CoasterType.Wooden, CoasterType.Steel };

            if (year >= 1959) available.Add(CoasterType.Spinning);
            if (year >= 1966) available.Add(CoasterType.Bobsled);
            if (year >= 1975) available.Add(CoasterType.Inverted);
            if (year >= 1990) available.Add(CoasterType.Launched);
            if (year >= 1993) available.Add(CoasterType.Flying);
            if (year >= 1996) available.Add(CoasterType.Dive);
            if (year >= 2002) available.Add(CoasterType.Wing);
            if (year >= 2010) available.Add(CoasterType.Hybrid);

            return available[UnityEngine.Random.Range(0, available.Count)];
        }

        private float CalculateBudget(ContractDifficulty difficulty, int year)
        {
            // Budget de base selon la difficulté
            float baseBudget = difficulty switch
            {
                ContractDifficulty.Easy   => UnityEngine.Random.Range(20000f,  80000f),
                ContractDifficulty.Medium => UnityEngine.Random.Range(80000f,  300000f),
                ContractDifficulty.Hard   => UnityEngine.Random.Range(300000f, 1000000f),
                ContractDifficulty.Expert => UnityEngine.Random.Range(1000000f, 5000000f),
                _ => 50000f
            };

            // Inflation historique : +2% par an depuis 1950
            float inflationFactor = Mathf.Pow(1.02f, year - GameConstants.STARTING_YEAR);
            return Mathf.Round(baseBudget * inflationFactor / 1000f) * 1000f; // Arrondi au millier
        }

        private int CalculateDuration(ContractDifficulty difficulty)
        {
            return difficulty switch
            {
                ContractDifficulty.Easy   => UnityEngine.Random.Range(3, 6),
                ContractDifficulty.Medium => UnityEngine.Random.Range(6, 12),
                ContractDifficulty.Hard   => UnityEngine.Random.Range(12, 24),
                ContractDifficulty.Expert => UnityEngine.Random.Range(24, 48),
                _ => 6
            };
        }

        private ContractRequirements GenerateRequirements(ContractDifficulty difficulty, CoasterType type, int year)
        {
            return new ContractRequirements
            {
                minSpeed = difficulty switch
                {
                    ContractDifficulty.Easy   => UnityEngine.Random.Range(40f, 70f),
                    ContractDifficulty.Medium => UnityEngine.Random.Range(70f, 100f),
                    ContractDifficulty.Hard   => UnityEngine.Random.Range(100f, 130f),
                    ContractDifficulty.Expert => UnityEngine.Random.Range(130f, 160f),
                    _ => 50f
                },
                minTrackLength = difficulty switch
                {
                    ContractDifficulty.Easy   => UnityEngine.Random.Range(200f, 500f),
                    ContractDifficulty.Medium => UnityEngine.Random.Range(500f, 1000f),
                    ContractDifficulty.Hard   => UnityEngine.Random.Range(1000f, 1500f),
                    ContractDifficulty.Expert => UnityEngine.Random.Range(1500f, 2500f),
                    _ => 300f
                },
                minInversions = difficulty switch
                {
                    ContractDifficulty.Easy   => 0,
                    ContractDifficulty.Medium => UnityEngine.Random.Range(0, 3),
                    ContractDifficulty.Hard   => UnityEngine.Random.Range(2, 6),
                    ContractDifficulty.Expert => UnityEngine.Random.Range(5, 10),
                    _ => 0
                }
            };
        }

        private float GetReputationReward(ContractDifficulty difficulty)
        {
            return difficulty switch
            {
                ContractDifficulty.Easy   => GameConstants.REPUTATION_GAIN_CONTRACT,
                ContractDifficulty.Medium => GameConstants.REPUTATION_GAIN_CONTRACT * 2f,
                ContractDifficulty.Hard   => GameConstants.REPUTATION_GAIN_CONTRACT * 4f,
                ContractDifficulty.Expert => GameConstants.REPUTATION_GAIN_CONTRACT * 8f,
                _ => GameConstants.REPUTATION_GAIN_CONTRACT
            };
        }

        // ===================================================================
        // GÉNÉRATEURS DE TEXTE PROCÉDURAL
        // ===================================================================

        private string GenerateClientName(ContractType type, int year)
        {
            string[] smallParks  = { "Parc des Lilas", "Fun Valley", "Wonder Land", "Star Park", "Happy Gardens" };
            string[] bigParks    = { "Euroland Entertainment", "Pacific Parks Inc.", "Global Thrills Corp.", "Atlantic Leisure Group" };
            string[] fairs       = { "Fête Foraine de Lyon", "Grand Cirque Mobile", "Carnival Express", "Foire du Midi" };

            if (year < 1970) return smallParks[UnityEngine.Random.Range(0, smallParks.Length)];
            if (type == ContractType.FairPresentation) return fairs[UnityEngine.Random.Range(0, fairs.Length)];
            return UnityEngine.Random.value < 0.6f
                ? smallParks[UnityEngine.Random.Range(0, smallParks.Length)]
                : bigParks[UnityEngine.Random.Range(0, bigParks.Length)];
        }

        private string GenerateTitle(CoasterType type, ContractType contractType)
        {
            string coasterName = type switch
            {
                CoasterType.Wooden   => "Montagne Russe en Bois",
                CoasterType.Steel    => "Montagne Russe en Acier",
                CoasterType.Inverted => "Coaster Inversé",
                CoasterType.Launched => "Coaster à Propulsion",
                CoasterType.Flying   => "Coaster Flying",
                CoasterType.Spinning => "Coaster Spinning",
                CoasterType.Dive     => "Dive Coaster",
                CoasterType.Wing     => "Wing Coaster",
                CoasterType.Hybrid   => "Coaster Hybride",
                CoasterType.Bobsled  => "Bob Luge",
                _ => "Attraction"
            };

            return contractType == ContractType.BidContract
                ? $"Appel d'offres — {coasterName}"
                : $"Commande — {coasterName}";
        }

        private string GenerateDescription(CoasterType type, ContractDifficulty difficulty)
        {
            string[] easyDesc   = { "Attraction familiale pour un public jeune.", "Coaster accessible pour tous les âges.", "Manège doux pour familles avec enfants." };
            string[] mediumDesc = { "Attraction grand public avec quelques sensations.", "Coaster équilibré entre plaisir et accessibilité.", "Attraction polyvalente pour tout public." };
            string[] hardDesc   = { "Attraction à sensations fortes pour amateurs.", "Coaster intense nécessitant une expertise technique.", "Attraction de haute performance." };
            string[] expertDesc = { "Chef-d'œuvre technique de renommée mondiale.", "Coaster record-breaking d'exception.", "Attraction iconique destinée à marquer l'histoire." };

            return difficulty switch
            {
                ContractDifficulty.Easy   => easyDesc[UnityEngine.Random.Range(0, easyDesc.Length)],
                ContractDifficulty.Medium => mediumDesc[UnityEngine.Random.Range(0, mediumDesc.Length)],
                ContractDifficulty.Hard   => hardDesc[UnityEngine.Random.Range(0, hardDesc.Length)],
                ContractDifficulty.Expert => expertDesc[UnityEngine.Random.Range(0, expertDesc.Length)],
                _ => ""
            };
        }

        // ===================================================================
        // DEBUG
        // ===================================================================

#if UNITY_EDITOR
        [ContextMenu("Forcer génération contrats")]
        private void DebugGenerate() => GenerateMonthlyContracts(
            CoasterInc.Core.TimeManager.Instance?.CurrentYear ?? 1950,
            CoasterInc.Core.TimeManager.Instance?.CurrentMonth ?? 1
        );

        [ContextMenu("Accepter premier contrat")]
        private void DebugAcceptFirst()
        {
            if (availableContracts.Count > 0) AcceptContract(availableContracts[0].id);
        }

        [ContextMenu("Afficher contrats disponibles")]
        private void DebugPrintContracts()
        {
            foreach (var c in availableContracts)
                Debug.Log($"[ContractSystem] #{c.id} {c.title} | {c.budget:N0}€ | {c.durationMonths} mois | {c.difficulty}");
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

        [Header("Finances")]
        public float budget;
        public float advancePayment;

        [Header("Délais")]
        public int durationMonths;
        public int monthsRemaining;
        public int expiryYear;
        public int expiryMonth;

        [Header("Exigences")]
        public ContractRequirements requirements;

        [Header("Récompenses")]
        public float reputationReward;

        [Header("Métadonnées")]
        public int creationYear;
        public int creationMonth;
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
    /// Données de livraison fournies par le joueur pour évaluer un contrat
    /// </summary>
    [Serializable]
    public struct ContractDelivery
    {
        [Tooltip("Vitesse maximale du coaster livré (km/h)")]
        public float maxSpeed;

        [Tooltip("Longueur du circuit livré (mètres)")]
        public float trackLength;

        [Tooltip("Nombre d'inversions du coaster livré")]
        public int inversions;

        [Tooltip("Score de qualité global entre 0 et 1 (influence les bonus)")]
        [Range(0f, 1f)]
        public float qualityScore;
    }
}
