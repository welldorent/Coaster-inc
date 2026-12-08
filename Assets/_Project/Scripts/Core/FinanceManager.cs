using UnityEngine;
using System;
using System.Collections.Generic;

namespace CoasterInc.Core
{
    /// <summary>
    /// Manager gérant toutes les finances du jeu.
    /// Argent, dépenses et revenus mensuels, prêts, découvert et faillite.
    ///
    /// Règle du découvert (décision du 07/12/2026) : les dépenses obligatoires
    /// (frais de bureau, construction, pénalités) peuvent rendre la trésorerie négative.
    /// Le découvert coûte des agios chaque mois. Faillite si le joueur reste à découvert
    /// BANKRUPTCY_MONTHS_IN_DEBT mois d'affilée, ou si la dette dépasse BANKRUPTCY_DEBT_LIMIT.
    /// Les dépenses volontaires (recherche…) exigent d'avoir les fonds.
    /// </summary>
    public class FinanceManager : MonoBehaviour
    {
        // ===================================================================
        // ÉTAT FINANCIER
        // ===================================================================

        [Header("=== FINANCES ACTUELLES ===")]

        [Tooltip("Argent disponible (€)")]
        [SerializeField] private float currentMoney = GameConstants.STARTING_MONEY;

        [Tooltip("Revenus récurrents mensuels (€)")]
        [SerializeField] private float monthlyIncome = 0f;

        [Tooltip("Dépenses récurrentes mensuelles hors bureau (€)")]
        [SerializeField] private float monthlyExpenses = 0f;

        [Tooltip("Revenus totaux depuis le début de la partie")]
        [SerializeField] private float totalLifetimeRevenue = 0f;

        [Tooltip("Dépenses totales depuis le début de la partie")]
        [SerializeField] private float totalLifetimeExpenses = 0f;

        [Header("=== DÉCOUVERT ===")]

        [Tooltip("Nombre de mois consécutifs terminés à découvert")]
        [SerializeField] private int monthsInDebt = 0;

        [Tooltip("La société a fait faillite")]
        [SerializeField] private bool isBankrupt = false;

        // Propriétés publiques en lecture seule
        public float CurrentMoney => currentMoney;
        public float MonthlyIncome => monthlyIncome;

        /// <summary>Frais de bureau du mois courant (inflatés)</summary>
        public float OfficeCost => Mathf.Round(GameConstants.OFFICE_BASE_MONTHLY_COST * InflationNow() / 10f) * 10f;

        /// <summary>Dépenses récurrentes totales (bureau compris)</summary>
        public float MonthlyExpenses => monthlyExpenses + OfficeCost;
        public float MonthlyBalance => monthlyIncome - MonthlyExpenses;
        public float TotalRevenue => totalLifetimeRevenue;
        public float TotalExpenses => totalLifetimeExpenses;
        public float NetWorth => currentMoney - totalLoans;
        public int MonthsInDebt => monthsInDebt;
        public bool IsBankrupt => isBankrupt;
        public bool IsInDebt => currentMoney < 0f;

        // ===================================================================
        // HISTORIQUE DES TRANSACTIONS
        // ===================================================================

        [Header("=== HISTORIQUE ===")]

        [Tooltip("Nombre maximum de transactions à conserver en mémoire")]
        [SerializeField] private int maxTransactionHistory = 100;

        private Queue<FinanceTransaction> transactionHistory = new Queue<FinanceTransaction>();

        /// <summary>
        /// Structure représentant une transaction financière (datée avec la date du jeu)
        /// </summary>
        [System.Serializable]
        public struct FinanceTransaction
        {
            public float amount;
            public string description;
            public TransactionType type;
            public int year;
            public int month;
            public int day;

            public FinanceTransaction(float amount, string description, TransactionType type, int year, int month, int day)
            {
                this.amount = amount;
                this.description = description;
                this.type = type;
                this.year = year;
                this.month = month;
                this.day = day;
            }
        }

        public enum TransactionType
        {
            Income,         // Revenu
            Expense,        // Dépense
            Investment,     // Investissement
            Loan,           // Prêt
            LoanPayment     // Remboursement de prêt
        }

        // ===================================================================
        // PRÊTS
        // ===================================================================

        [Header("=== PRÊTS ===")]

        [Tooltip("Montant total des prêts actifs")]
        [SerializeField] private float totalLoans = 0f;

        [Tooltip("Liste des prêts actifs")]
        [SerializeField] private List<Loan> activeLoans = new List<Loan>();

        /// <summary>
        /// Prêt bancaire amortissable
        /// </summary>
        [System.Serializable]
        public class Loan
        {
            public float principal;           // Montant emprunté
            public float remainingBalance;    // Reste à payer
            public float interestRate;        // Taux d'intérêt annuel
            public float monthlyPayment;      // Mensualité
            public int durationMonths;        // Durée en mois
            public int monthsRemaining;       // Mois restants

            /// <summary>Constructeur vide requis par la sérialisation</summary>
            public Loan() { }

            public Loan(float amount, float rate, int months)
            {
                principal = amount;
                remainingBalance = amount;
                interestRate = rate;
                durationMonths = months;
                monthsRemaining = months;

                // Calcul de la mensualité (formule de prêt amortissable)
                float monthlyRate = rate / 12f;
                monthlyPayment = amount * (monthlyRate * Mathf.Pow(1 + monthlyRate, months)) /
                                (Mathf.Pow(1 + monthlyRate, months) - 1);
            }
        }

        public float TotalLoans => totalLoans;
        public int ActiveLoansCount => activeLoans.Count;

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        /// <summary>Déclenché quand l'argent change</summary>
        public event Action<float> OnMoneyChanged;

        /// <summary>Déclenché quand une transaction est effectuée</summary>
        public event Action<FinanceTransaction> OnTransactionMade;

        /// <summary>Déclenché une seule fois quand la société fait faillite</summary>
        public event Action OnBankruptcy;

        /// <summary>Déclenché après le traitement des finances du mois</summary>
        public event Action OnMonthlyFinancesCalculated;

        // ===================================================================
        // INITIALISATION
        // ===================================================================

        /// <summary>
        /// Initialise le manager pour une nouvelle partie
        /// </summary>
        public void Initialize()
        {
            currentMoney = GameConstants.STARTING_MONEY;
            monthlyIncome = 0f;
            monthlyExpenses = 0f;
            totalLifetimeRevenue = 0f;
            totalLifetimeExpenses = 0f;
            totalLoans = 0f;
            monthsInDebt = 0;
            isBankrupt = false;

            transactionHistory.Clear();
            activeLoans.Clear();

            OnMoneyChanged?.Invoke(currentMoney);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] Initialisé avec {currentMoney:N0}€");
        }

        /// <summary>
        /// Réinitialise le manager
        /// </summary>
        public void Reset()
        {
            Initialize();
        }

        // ===================================================================
        // GESTION DE L'ARGENT
        // ===================================================================

        /// <summary>
        /// Ajoute de l'argent (revenu)
        /// </summary>
        public void AddMoney(float amount, string description = "Revenu")
        {
            if (amount <= 0)
            {
                Debug.LogWarning($"[FinanceManager] Tentative d'ajout d'un montant invalide: {amount}");
                return;
            }

            currentMoney += amount;
            totalLifetimeRevenue += amount;

            RecordTransaction(amount, description, TransactionType.Income);
            OnMoneyChanged?.Invoke(currentMoney);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] +{amount:N0}€ ({description}) | Total: {currentMoney:N0}€");
        }

        /// <summary>
        /// Retire de l'argent (dépense).
        /// </summary>
        /// <param name="allowDebt">true pour une dépense obligatoire qui peut créer un découvert</param>
        /// <returns>true si la dépense a été appliquée, false si fonds insuffisants (sans allowDebt)</returns>
        public bool RemoveMoney(float amount, string description = "Dépense", bool allowDebt = false)
        {
            if (amount <= 0)
            {
                Debug.LogWarning($"[FinanceManager] Tentative de retrait d'un montant invalide: {amount}");
                return false;
            }

            if (!allowDebt && !CanAfford(amount))
            {
                if (GameConstants.DEBUG_MODE)
                    Debug.LogWarning($"[FinanceManager] Fonds insuffisants pour {description}: {amount:N0}€ (Disponible: {currentMoney:N0}€)");
                return false;
            }

            currentMoney -= amount;
            totalLifetimeExpenses += amount;

            RecordTransaction(-amount, description, TransactionType.Expense);
            OnMoneyChanged?.Invoke(currentMoney);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] -{amount:N0}€ ({description}) | Total: {currentMoney:N0}€");

            return true;
        }

        /// <summary>
        /// Vérifie si le joueur peut se permettre un montant
        /// </summary>
        public bool CanAfford(float amount)
        {
            return GameConstants.DEBUG_INFINITE_MONEY || currentMoney >= amount;
        }

        /// <summary>
        /// Définit directement le montant d'argent (debug)
        /// </summary>
        public void SetMoney(float amount)
        {
            currentMoney = amount;
            OnMoneyChanged?.Invoke(currentMoney);
        }

        // ===================================================================
        // REVENUS & DÉPENSES MENSUELS
        // ===================================================================

        /// <summary>Ajoute un revenu récurrent mensuel</summary>
        public void AddMonthlyIncome(float amount) => monthlyIncome += amount;

        /// <summary>Retire un revenu récurrent mensuel</summary>
        public void RemoveMonthlyIncome(float amount) => monthlyIncome = Mathf.Max(0, monthlyIncome - amount);

        /// <summary>Ajoute une dépense récurrente mensuelle (salaires…)</summary>
        public void AddMonthlyExpense(float amount) => monthlyExpenses += amount;

        /// <summary>Retire une dépense récurrente mensuelle</summary>
        public void RemoveMonthlyExpense(float amount) => monthlyExpenses = Mathf.Max(0, monthlyExpenses - amount);

        /// <summary>
        /// Tick mensuel (appelé par le GameManager) : revenus et dépenses récurrents,
        /// prêts, agios, puis contrôle de faillite.
        /// </summary>
        public void OnMonthTick(int year, int month)
        {
            ProcessMonthlyFinances();
        }

        /// <summary>
        /// Calcule et applique les finances mensuelles
        /// </summary>
        public void ProcessMonthlyFinances()
        {
            if (isBankrupt) return;

            if (monthlyIncome > 0f) AddMoney(monthlyIncome, "Revenus mensuels");

            RemoveMoney(OfficeCost, "Frais de bureau", allowDebt: true);
            if (monthlyExpenses > 0f) RemoveMoney(monthlyExpenses, "Dépenses mensuelles", allowDebt: true);

            float loanPayments = ProcessLoanPayments();
            if (loanPayments > 0f) RemoveMoney(loanPayments, "Remboursement de prêts", allowDebt: true);

            // Agios sur le découvert
            if (currentMoney < 0f)
            {
                float agios = Mathf.Round(-currentMoney * GameConstants.OVERDRAFT_MONTHLY_RATE);
                if (agios > 0f) RemoveMoney(agios, "Agios (découvert)", allowDebt: true);
            }

            CheckBankruptcy();
            OnMonthlyFinancesCalculated?.Invoke();
        }

        // ===================================================================
        // SYSTÈME DE PRÊTS
        // ===================================================================

        /// <summary>
        /// Demande un prêt bancaire
        /// </summary>
        public bool TakeLoan(float amount, int durationMonths = 24)
        {
            if (amount <= 0 || amount > GameConstants.MAX_LOAN_AMOUNT)
            {
                Debug.LogWarning($"[FinanceManager] Montant de prêt invalide: {amount:N0}€");
                return false;
            }

            if (durationMonths < 12 || durationMonths > 120)
            {
                Debug.LogWarning($"[FinanceManager] Durée de prêt invalide: {durationMonths} mois");
                return false;
            }

            Loan newLoan = new Loan(amount, GameConstants.LOAN_INTEREST_RATE, durationMonths);
            activeLoans.Add(newLoan);
            totalLoans += amount;

            AddMoney(amount, $"Prêt bancaire ({durationMonths} mois)");

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] Prêt accordé: {amount:N0}€ sur {durationMonths} mois (Mensualité: {newLoan.monthlyPayment:N0}€)");

            return true;
        }

        /// <summary>
        /// Calcule les mensualités de tous les prêts actifs et met à jour leur solde
        /// </summary>
        private float ProcessLoanPayments()
        {
            float totalPayment = 0f;

            for (int i = activeLoans.Count - 1; i >= 0; i--)
            {
                Loan loan = activeLoans[i];

                totalPayment += loan.monthlyPayment;
                loan.remainingBalance -= loan.monthlyPayment;
                loan.monthsRemaining--;

                if (loan.monthsRemaining <= 0 || loan.remainingBalance <= 0)
                {
                    activeLoans.RemoveAt(i);
                    totalLoans -= loan.principal;

                    if (GameConstants.DEBUG_MODE)
                        Debug.Log($"[FinanceManager] Prêt remboursé: {loan.principal:N0}€");
                }
            }

            return totalPayment;
        }

        /// <summary>
        /// Rembourse un prêt par anticipation
        /// </summary>
        public bool PayOffLoan(int loanIndex)
        {
            if (loanIndex < 0 || loanIndex >= activeLoans.Count)
                return false;

            Loan loan = activeLoans[loanIndex];

            if (!CanAfford(loan.remainingBalance))
            {
                Debug.LogWarning($"[FinanceManager] Fonds insuffisants pour rembourser le prêt");
                return false;
            }

            RemoveMoney(loan.remainingBalance, "Remboursement anticipé de prêt");
            activeLoans.RemoveAt(loanIndex);
            totalLoans -= loan.principal;

            return true;
        }

        // ===================================================================
        // HISTORIQUE & STATISTIQUES
        // ===================================================================

        /// <summary>
        /// Enregistre une transaction dans l'historique, datée avec la date du jeu
        /// </summary>
        private void RecordTransaction(float amount, string description, TransactionType type)
        {
            TimeManager time = TimeManager.Instance;
            var transaction = new FinanceTransaction(
                amount,
                description,
                type,
                time != null ? time.CurrentYear  : GameConstants.STARTING_YEAR,
                time != null ? time.CurrentMonth : 1,
                time != null ? time.CurrentDay   : 1
            );

            transactionHistory.Enqueue(transaction);

            while (transactionHistory.Count > maxTransactionHistory)
                transactionHistory.Dequeue();

            OnTransactionMade?.Invoke(transaction);
        }

        /// <summary>
        /// Retourne l'historique complet des transactions
        /// </summary>
        public FinanceTransaction[] GetTransactionHistory()
        {
            return transactionHistory.ToArray();
        }

        /// <summary>
        /// Retourne les N dernières transactions
        /// </summary>
        public FinanceTransaction[] GetRecentTransactions(int count)
        {
            var history = transactionHistory.ToArray();
            int start = Mathf.Max(0, history.Length - count);
            int length = Mathf.Min(count, history.Length);

            FinanceTransaction[] recent = new FinanceTransaction[length];
            Array.Copy(history, start, recent, 0, length);

            return recent;
        }

        // ===================================================================
        // FAILLITE
        // ===================================================================

        /// <summary>
        /// Contrôle mensuel de la faillite (découvert prolongé ou dette trop lourde)
        /// </summary>
        private void CheckBankruptcy()
        {
            if (isBankrupt) return;

            monthsInDebt = currentMoney < 0f ? monthsInDebt + 1 : 0;
            float debtLimit = GameConstants.BANKRUPTCY_DEBT_LIMIT * InflationNow();

            if (monthsInDebt >= GameConstants.BANKRUPTCY_MONTHS_IN_DEBT || currentMoney < -debtLimit)
            {
                isBankrupt = true;
                Debug.LogWarning($"[FinanceManager] FAILLITE ! Trésorerie : {currentMoney:N0}€, {monthsInDebt} mois à découvert");
                OnBankruptcy?.Invoke();
            }
        }

        /// <summary>
        /// Retourne true si le joueur est proche de la faillite
        /// </summary>
        public bool IsNearBankruptcy()
        {
            return currentMoney < MonthlyExpenses * 2; // Moins de 2 mois de dépenses
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        private static float InflationNow()
        {
            int year = TimeManager.Instance != null ? TimeManager.Instance.CurrentYear : GameConstants.STARTING_YEAR;
            return Mathf.Pow(1f + GameConstants.ANNUAL_INFLATION, Mathf.Max(0, year - GameConstants.STARTING_YEAR));
        }

        /// <summary>
        /// Retourne un résumé financier formaté
        /// </summary>
        public string GetFinancialSummary()
        {
            return $"=== RÉSUMÉ FINANCIER ===\n" +
                   $"Trésorerie: {currentMoney:N0}€\n" +
                   $"Revenus mensuels: {monthlyIncome:N0}€\n" +
                   $"Dépenses mensuelles: {MonthlyExpenses:N0}€ (dont bureau {OfficeCost:N0}€)\n" +
                   $"Prêts actifs: {activeLoans.Count} ({totalLoans:N0}€)\n" +
                   $"Mois à découvert: {monthsInDebt}/{GameConstants.BANKRUPTCY_MONTHS_IN_DEBT}\n" +
                   $"Revenus totaux: {totalLifetimeRevenue:N0}€\n" +
                   $"Dépenses totales: {totalLifetimeExpenses:N0}€";
        }

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        /// <summary>Retourne les données financières pour la sauvegarde</summary>
        public FinanceData GetSaveData()
        {
            return new FinanceData
            {
                currentMoney = currentMoney,
                monthlyIncome = monthlyIncome,
                monthlyExpenses = monthlyExpenses,
                totalLifetimeRevenue = totalLifetimeRevenue,
                totalLifetimeExpenses = totalLifetimeExpenses,
                totalLoans = totalLoans,
                monthsInDebt = monthsInDebt,
                isBankrupt = isBankrupt,
                activeLoans = new List<Loan>(activeLoans),
                transactions = new List<FinanceTransaction>(transactionHistory)
            };
        }

        /// <summary>Recharge les données financières depuis une sauvegarde</summary>
        public void LoadFromSaveData(FinanceData data)
        {
            currentMoney = data.currentMoney;
            monthlyIncome = data.monthlyIncome;
            monthlyExpenses = data.monthlyExpenses;
            totalLifetimeRevenue = data.totalLifetimeRevenue;
            totalLifetimeExpenses = data.totalLifetimeExpenses;
            totalLoans = data.totalLoans;
            monthsInDebt = data.monthsInDebt;
            isBankrupt = data.isBankrupt;
            activeLoans = new List<Loan>(data.activeLoans);
            transactionHistory = new Queue<FinanceTransaction>(data.transactions);
            OnMoneyChanged?.Invoke(currentMoney);
        }

#if UNITY_EDITOR
        [ContextMenu("Afficher Résumé Financier")]
        private void DebugFinancialSummary() => Debug.Log(GetFinancialSummary());

        [ContextMenu("Ajouter 50k€")]
        private void DebugAddMoney() => AddMoney(50000f, "Debug");

        [ContextMenu("Prendre Prêt 100k€")]
        private void DebugTakeLoan() => TakeLoan(100000f, 24);
#endif
    }

    /// <summary>
    /// Données du FinanceManager sérialisables pour la sauvegarde JSON
    /// </summary>
    [Serializable]
    public class FinanceData
    {
        public float currentMoney;
        public float monthlyIncome;
        public float monthlyExpenses;
        public float totalLifetimeRevenue;
        public float totalLifetimeExpenses;
        public float totalLoans;
        public int monthsInDebt;
        public bool isBankrupt;
        public List<FinanceManager.Loan> activeLoans = new List<FinanceManager.Loan>();
        public List<FinanceManager.FinanceTransaction> transactions = new List<FinanceManager.FinanceTransaction>();
    }
}
