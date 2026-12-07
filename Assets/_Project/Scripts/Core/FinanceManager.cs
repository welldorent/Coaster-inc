using UnityEngine;
using System;
using System.Collections.Generic;

namespace CoasterInc.Core
{
    /// <summary>
    /// Manager gérant toutes les finances du jeu
    /// Gère l'argent, les dépenses, les revenus et les transactions
    /// </summary>
    public class FinanceManager : MonoBehaviour
    {
        // ===================================================================
        // ÉTAT FINANCIER
        // ===================================================================
        
        [Header("=== FINANCES ACTUELLES ===")]
        
        [Tooltip("Argent disponible (€)")]
        [SerializeField] private float currentMoney = GameConstants.STARTING_MONEY;
        
        [Tooltip("Revenus mensuels (€)")]
        [SerializeField] private float monthlyIncome = 0f;
        
        [Tooltip("Dépenses mensuelles (€)")]
        [SerializeField] private float monthlyExpenses = 0f;
        
        [Tooltip("Revenus totaux depuis le début de la partie")]
        [SerializeField] private float totalLifetimeRevenue = 0f;
        
        [Tooltip("Dépenses totales depuis le début de la partie")]
        [SerializeField] private float totalLifetimeExpenses = 0f;

        // Propriétés publiques en lecture seule
        public float CurrentMoney => currentMoney;
        public float MonthlyIncome => monthlyIncome;
        public float MonthlyExpenses => monthlyExpenses;
        public float MonthlyBalance => monthlyIncome - monthlyExpenses;
        public float TotalRevenue => totalLifetimeRevenue;
        public float TotalExpenses => totalLifetimeExpenses;
        public float NetWorth => currentMoney + totalLifetimeRevenue - totalLifetimeExpenses;

        // ===================================================================
        // HISTORIQUE DES TRANSACTIONS
        // ===================================================================
        
        [Header("=== HISTORIQUE ===")]
        
        [Tooltip("Nombre maximum de transactions à conserver en mémoire")]
        [SerializeField] private int maxTransactionHistory = 100;
        
        private Queue<FinanceTransaction> transactionHistory = new Queue<FinanceTransaction>();
        
        /// <summary>
        /// Structure représentant une transaction financière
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
        private List<Loan> activeLoans = new List<Loan>();
        
        /// <summary>
        /// Structure représentant un prêt bancaire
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
        
        /// <summary>Déclenché quand le joueur est en faillite</summary>
        public event Action OnBankruptcy;
        
        /// <summary>Déclenché au début de chaque mois (pour calculer revenus/dépenses)</summary>
        public event Action OnMonthlyFinancesCalculated;

        // ===================================================================
        // INITIALISATION
        // ===================================================================
        
        /// <summary>
        /// Initialise le manager
        /// </summary>
        public void Initialize()
        {
            currentMoney = GameConstants.STARTING_MONEY;
            monthlyIncome = 0f;
            monthlyExpenses = GameConstants.OFFICE_MONTHLY_COST; // Frais de bureau de base
            totalLifetimeRevenue = 0f;
            totalLifetimeExpenses = 0f;
            totalLoans = 0f;
            
            transactionHistory.Clear();
            activeLoans.Clear();
            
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
            
            // Enregistrer la transaction
            RecordTransaction(amount, description, TransactionType.Income);
            
            OnMoneyChanged?.Invoke(currentMoney);
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] +{amount:N0}€ ({description}) | Total: {currentMoney:N0}€");
        }

        /// <summary>
        /// Retire de l'argent (dépense)
        /// Retourne true si la transaction a réussi, false si fonds insuffisants
        /// </summary>
        public bool RemoveMoney(float amount, string description = "Dépense")
        {
            if (amount <= 0)
            {
                Debug.LogWarning($"[FinanceManager] Tentative de retrait d'un montant invalide: {amount}");
                return false;
            }
            
            // Vérifier les fonds disponibles
            if (!CanAfford(amount))
            {
                if (GameConstants.DEBUG_MODE)
                    Debug.LogWarning($"[FinanceManager] Fonds insuffisants pour {description}: {amount:N0}€ (Disponible: {currentMoney:N0}€)");
                
                return false;
            }
            
            currentMoney -= amount;
            totalLifetimeExpenses += amount;
            
            // Enregistrer la transaction
            RecordTransaction(-amount, description, TransactionType.Expense);
            
            OnMoneyChanged?.Invoke(currentMoney);
            
            // Vérifier la faillite
            CheckBankruptcy();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] -{amount:N0}€ ({description}) | Total: {currentMoney:N0}€");
            
            return true;
        }

        /// <summary>
        /// Vérifie si le joueur peut se permettre un montant
        /// </summary>
        public bool CanAfford(float amount)
        {
            return currentMoney >= amount;
        }

        /// <summary>
        /// Définit directement le montant d'argent (pour chargement de sauvegarde)
        /// </summary>
        public void SetMoney(float amount)
        {
            currentMoney = amount;
            OnMoneyChanged?.Invoke(currentMoney);
        }

        // ===================================================================
        // REVENUS & DÉPENSES MENSUELS
        // ===================================================================
        
        /// <summary>
        /// Ajoute un revenu récurrent mensuel
        /// </summary>
        public void AddMonthlyIncome(float amount)
        {
            monthlyIncome += amount;
        }

        /// <summary>
        /// Retire un revenu récurrent mensuel
        /// </summary>
        public void RemoveMonthlyIncome(float amount)
        {
            monthlyIncome = Mathf.Max(0, monthlyIncome - amount);
        }

        /// <summary>
        /// Ajoute une dépense récurrente mensuelle
        /// </summary>
        public void AddMonthlyExpense(float amount)
        {
            monthlyExpenses += amount;
        }

        /// <summary>
        /// Retire une dépense récurrente mensuelle
        /// </summary>
        public void RemoveMonthlyExpense(float amount)
        {
            monthlyExpenses = Mathf.Max(0, monthlyExpenses - amount);
        }

        /// <summary>
        /// Calcule et applique les finances mensuelles
        /// Appelé par le TimeManager chaque début de mois
        /// </summary>
        public void ProcessMonthlyFinances()
        {
            // Calculer le solde mensuel
            float monthlyBalance = monthlyIncome - monthlyExpenses;
            
            // Traiter les remboursements de prêts
            float loanPayments = ProcessLoanPayments();
            monthlyBalance -= loanPayments;
            
            // Appliquer le solde
            if (monthlyBalance > 0)
            {
                AddMoney(monthlyBalance, "Solde mensuel");
            }
            else if (monthlyBalance < 0)
            {
                RemoveMoney(-monthlyBalance, "Dépenses mensuelles");
            }
            
            OnMonthlyFinancesCalculated?.Invoke();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] Finances mensuelles traitées | Revenus: {monthlyIncome:N0}€ | Dépenses: {monthlyExpenses:N0}€ | Prêts: {loanPayments:N0}€ | Solde: {monthlyBalance:N0}€");
        }

        // ===================================================================
        // SYSTÈME DE PRÊTS
        // ===================================================================
        
        /// <summary>
        /// Demande un prêt bancaire
        /// </summary>
        public bool TakeLoan(float amount, int durationMonths = 24)
        {
            // Vérifications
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
            
            // Créer le prêt
            Loan newLoan = new Loan(amount, GameConstants.LOAN_INTEREST_RATE, durationMonths);
            activeLoans.Add(newLoan);
            totalLoans += amount;
            
            // Ajouter l'argent
            AddMoney(amount, $"Prêt bancaire ({durationMonths} mois)");
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[FinanceManager] Prêt accordé: {amount:N0}€ sur {durationMonths} mois (Mensualité: {newLoan.monthlyPayment:N0}€)");
            
            return true;
        }

        /// <summary>
        /// Traite les remboursements mensuels de tous les prêts actifs
        /// </summary>
        private float ProcessLoanPayments()
        {
            float totalPayment = 0f;
            
            for (int i = activeLoans.Count - 1; i >= 0; i--)
            {
                Loan loan = activeLoans[i];
                
                // Payer la mensualité
                totalPayment += loan.monthlyPayment;
                loan.remainingBalance -= loan.monthlyPayment;
                loan.monthsRemaining--;
                
                // Vérifier si le prêt est remboursé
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
        /// Enregistre une transaction dans l'historique
        /// </summary>
        private void RecordTransaction(float amount, string description, TransactionType type)
        {
            // TODO: Utiliser le TimeManager quand il sera créé
            // Pour l'instant, on utilise la date système
            var now = System.DateTime.Now;
            
            var transaction = new FinanceTransaction(
                amount,
                description,
                type,
                now.Year,
                now.Month,
                now.Day
            );
            
            transactionHistory.Enqueue(transaction);
            
            // Limiter la taille de l'historique
            while (transactionHistory.Count > maxTransactionHistory)
            {
                transactionHistory.Dequeue();
            }
            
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
        /// Vérifie si le joueur est en faillite
        /// </summary>
        private void CheckBankruptcy()
        {
            // Faillite si argent négatif et dettes importantes
            if (currentMoney < -10000f)
            {
                if (GameConstants.DEBUG_MODE)
                    Debug.LogError("[FinanceManager] FAILLITE!");
                
                OnBankruptcy?.Invoke();
            }
        }

        /// <summary>
        /// Retourne true si le joueur est proche de la faillite
        /// </summary>
        public bool IsNearBankruptcy()
        {
            return currentMoney < monthlyExpenses * 2; // Moins de 2 mois de dépenses
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================
        
        /// <summary>
        /// Retourne un résumé financier formaté
        /// </summary>
        public string GetFinancialSummary()
        {
            return $"=== RÉSUMÉ FINANCIER ===\n" +
                   $"Trésorerie: {currentMoney:N0}€\n" +
                   $"Revenus mensuels: {monthlyIncome:N0}€\n" +
                   $"Dépenses mensuelles: {monthlyExpenses:N0}€\n" +
                   $"Solde mensuel: {MonthlyBalance:N0}€\n" +
                   $"Prêts actifs: {activeLoans.Count} ({totalLoans:N0}€)\n" +
                   $"Valeur nette: {NetWorth:N0}€\n" +
                   $"Revenus totaux: {totalLifetimeRevenue:N0}€\n" +
                   $"Dépenses totales: {totalLifetimeExpenses:N0}€";
        }

#if UNITY_EDITOR
        [ContextMenu("Afficher Résumé Financier")]
        private void DebugFinancialSummary()
        {
            Debug.Log(GetFinancialSummary());
        }

        [ContextMenu("Ajouter 50k€")]
        private void DebugAddMoney()
        {
            AddMoney(50000f, "Debug");
        }

        [ContextMenu("Prendre Prêt 100k€")]
        private void DebugTakeLoan()
        {
            TakeLoan(100000f, 24);
        }
#endif
    }
}
