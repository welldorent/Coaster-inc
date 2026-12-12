using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CoasterInc.Data.History
{
    /// <summary>Résultat d'une vérification de la base historique</summary>
    public class ValidationReport
    {
        public readonly List<string> Errors = new List<string>();     // doublons, références cassées, années sans assez de concurrents
        public readonly List<string> Warnings = new List<string>();   // incohérences probables à vérifier
        public readonly List<string> Infos = new List<string>();      // statistiques

        public bool IsValid => Errors.Count == 0;
    }

    /// <summary>
    /// Vérification de la base historique (C# pur) : doublons (identifiants et noms normalisés),
    /// références (parcs, types, sous-types, entreprises), dates, et nombre de concurrents actifs
    /// par année et par rôle (au moins GameConstants.MIN_ACTIVE_COMPETITORS de 1950 à 2030).
    /// Utilisée par la fenêtre de l'éditeur et vérifiable hors de Unity.
    /// </summary>
    public static class HistoryValidator
    {
        public const int FIRST_YEAR = 1950;
        public const int LAST_YEAR = 2030;

        // Minimums demandés pour la première version de la base
        public const int MIN_ATTRACTIONS = 50;
        public const int MIN_TYPES = 15;
        public const int MIN_SUBTYPES = 20;
        public const int MIN_PARKS = 20;

        public static ValidationReport Validate(HistoryData db)
        {
            var r = new ValidationReport();
            var typeById = new Dictionary<string, AttractionType>();
            var parkById = new Dictionary<string, Park>();
            var companyById = new Dictionary<string, Company>();

            // --- Identifiants uniques ---
            CheckIds(r, "type", db.types, t => t.id);
            CheckIds(r, "parc", db.parks, p => p.id);
            CheckIds(r, "entreprise", db.companies, c => c.id);
            CheckIds(r, "attraction", db.attractions, a => a.id);
            foreach (AttractionType t in db.types) if (!typeById.ContainsKey(t.id)) typeById[t.id] = t;
            foreach (Park p in db.parks) if (!parkById.ContainsKey(p.id)) parkById[p.id] = p;
            foreach (Company c in db.companies) if (!companyById.ContainsKey(c.id)) companyById[c.id] = c;

            // --- Types et sous-types ---
            var subtypeIds = new HashSet<string>();
            int subtypeCount = 0;
            foreach (AttractionType t in db.types)
                foreach (AttractionSubtype s in t.subtypes)
                {
                    subtypeCount++;
                    if (!subtypeIds.Add(s.id)) r.Errors.Add($"Sous-type en double : « {s.id} »");
                }
            CheckNames(r, "type", db.types, t => new[] { t.name }, t => "");

            // --- Parcs ---
            CheckNames(r, "parc", db.parks, p => Concat(p.name, p.formerNames), p => "");
            foreach (Park p in db.parks)
            {
                if (!HistoryDates.IsValid(p.opened)) r.Errors.Add($"Parc « {p.id} » : date d'ouverture invalide « {p.opened} »");
                foreach (OperatorPeriod o in p.operators)
                {
                    if (!string.IsNullOrEmpty(o.companyId) && !companyById.ContainsKey(o.companyId))
                        r.Errors.Add($"Parc « {p.id} » : exploitant inconnu « {o.companyId} »");
                    if (string.IsNullOrEmpty(o.companyId) && string.IsNullOrEmpty(o.name))
                        r.Errors.Add($"Parc « {p.id} » : exploitant sans identifiant ni nom");
                }
                var years = new HashSet<int>();
                foreach (AttendancePoint a in p.attendance)
                    if (!years.Add(a.year)) r.Errors.Add($"Parc « {p.id} » : fréquentation {a.year} en double");
            }

            // --- Entreprises ---
            CheckNames(r, "entreprise", db.companies, c => NamesOf(c), c => "");
            foreach (Company c in db.companies)
            {
                if (c.role != CompanyRoles.MANUFACTURER && c.role != CompanyRoles.OPERATOR)
                    r.Errors.Add($"Entreprise « {c.id} » : rôle inconnu « {c.role} »");
                if (c.names == null || c.names.Count == 0) r.Errors.Add($"Entreprise « {c.id} » : aucun nom");
                if (!string.IsNullOrEmpty(c.successorId) && !companyById.ContainsKey(c.successorId))
                    r.Errors.Add($"Entreprise « {c.id} » : successeur inconnu « {c.successorId} »");
                if (c.activeTo != 0 && c.activeTo < c.activeFrom)
                    r.Errors.Add($"Entreprise « {c.id} » : période active inversée ({c.activeFrom}-{c.activeTo})");
                foreach (CompanyEvent e in c.events)
                    if (!string.IsNullOrEmpty(e.relatedId) && !companyById.ContainsKey(e.relatedId))
                        r.Errors.Add($"Entreprise « {c.id} » : événement {e.year} lié à « {e.relatedId} », inconnue");
                for (int i = 1; i < c.names.Count; i++)
                    if (c.names[i - 1].to != c.names[i].from)
                        r.Warnings.Add($"Entreprise « {c.id} » : noms non contigus ({c.names[i - 1].name} → {c.names[i].name})");
                bool hasValue = false;
                foreach (FinancialPoint f in c.financials)
                    if (f.metric == "revenue" || f.metric == "parks_segment_revenue") hasValue = true;
                if (!hasValue) r.Warnings.Add($"Entreprise « {c.id} » : aucun chiffre d'affaires (valeur nulle dans le jeu)");
            }

            // --- Attractions ---
            CheckNames(r, "attraction", db.attractions, a => Concat(a.name, a.formerNames), a => a.parkId);
            foreach (Attraction a in db.attractions)
            {
                string tag = $"Attraction « {a.id} »";
                if (!parkById.ContainsKey(a.parkId)) r.Errors.Add($"{tag} : parc inconnu « {a.parkId} »");
                if (!typeById.TryGetValue(a.typeId, out AttractionType type)) r.Errors.Add($"{tag} : type inconnu « {a.typeId} »");
                else if (type.subtypes.Find(s => s.id == a.subtypeId) == null)
                    r.Errors.Add($"{tag} : le sous-type « {a.subtypeId} » n'appartient pas au type « {a.typeId} »");
                if (string.IsNullOrEmpty(a.rideTypeId)) r.Warnings.Add($"{tag} : type d'attraction du jeu (rideTypeId) manquant");
                if (!HistoryDates.IsValid(a.opened) || a.OpenedYear == 0) r.Errors.Add($"{tag} : date d'ouverture invalide « {a.opened} »");
                if (!HistoryDates.IsValid(a.closed)) r.Errors.Add($"{tag} : date de fermeture invalide « {a.closed} »");
                if (a.ClosedYear > 0 && a.ClosedYear < a.OpenedYear) r.Errors.Add($"{tag} : fermée avant d'ouvrir");
                if (a.HasCost && a.costCurrency.Length != 3) r.Errors.Add($"{tag} : devise invalide « {a.costCurrency} »");

                if (!string.IsNullOrEmpty(a.manufacturerId))
                {
                    if (!companyById.TryGetValue(a.manufacturerId, out Company m))
                        r.Errors.Add($"{tag} : constructeur inconnu « {a.manufacturerId} »");
                    else
                    {
                        if (m.role != CompanyRoles.MANUFACTURER) r.Errors.Add($"{tag} : « {m.id} » n'est pas un constructeur");
                        if (a.OpenedYear > 0 && (a.OpenedYear < m.foundedYear || (m.activeTo != 0 && a.OpenedYear > m.activeTo + 1)))
                            r.Warnings.Add($"{tag} : ouverte en {a.OpenedYear}, hors de la période d'activité de {m.CurrentName}");
                    }
                }
                if (a.partial) continue;
                if (a.typeId == "roller_coaster" && (a.speedKmh < 0f || a.heightM < 0f && a.dropM < 0f))
                    r.Warnings.Add($"{tag} : coaster sans vitesse ou sans hauteur");
            }

            // --- Concurrents actifs par année ---
            foreach (string role in new[] { CompanyRoles.MANUFACTURER, CompanyRoles.OPERATOR })
            {
                int min = int.MaxValue, minYear = 0;
                for (int y = FIRST_YEAR; y <= LAST_YEAR; y++)
                {
                    int n = 0;
                    foreach (Company c in db.companies) if (c.role == role && c.IsActive(y)) n++;
                    if (n < GameConstants.MIN_ACTIVE_COMPETITORS)
                        r.Errors.Add($"{RoleName(role)} : seulement {n} concurrents actifs en {y} (minimum {GameConstants.MIN_ACTIVE_COMPETITORS})");
                    if (n < min) { min = n; minYear = y; }
                }
                r.Infos.Add($"{RoleName(role)} : au moins {min} concurrents actifs chaque année de {FIRST_YEAR} à {LAST_YEAR} (minimum atteint en {minYear})");
            }

            // --- Volumes ---
            CheckMinimum(r, "attractions", db.attractions.Count, MIN_ATTRACTIONS);
            CheckMinimum(r, "types d'attractions", db.types.Count, MIN_TYPES);
            CheckMinimum(r, "sous-types", subtypeCount, MIN_SUBTYPES);
            CheckMinimum(r, "parcs", db.parks.Count, MIN_PARKS);
            int partialA = db.attractions.FindAll(a => a.partial).Count, partialP = db.parks.FindAll(p => p.partial).Count;
            int manufacturers = db.companies.FindAll(c => c.role == CompanyRoles.MANUFACTURER).Count;
            r.Infos.Add($"{db.companies.Count} entreprises ({manufacturers} constructeurs, {db.companies.Count - manufacturers} exploitants)");
            r.Infos.Add($"Fiches minimales à compléter : {partialA} attractions, {partialP} parcs");
            return r;
        }

        // ===================================================================
        // DOUBLONS
        // ===================================================================

        private static void CheckIds<T>(ValidationReport r, string label, List<T> items, Func<T, string> id)
        {
            var seen = new HashSet<string>();
            foreach (T item in items)
            {
                string key = id(item);
                if (string.IsNullOrEmpty(key)) r.Errors.Add($"Un(e) {label} n'a pas d'identifiant");
                else if (!seen.Add(key)) r.Errors.Add($"Identifiant de {label} en double : « {key} »");
            }
        }

        /// <summary>
        /// Deux fiches dont un nom (actuel ou ancien) se normalise pareil, dans le même groupe (le même parc pour
        /// les attractions), sont des doublons. Entre parcs différents, un même nom n'est qu'un avertissement
        /// (copies d'une même attraction dans plusieurs parcs).
        /// </summary>
        private static void CheckNames<T>(ValidationReport r, string label, List<T> items, Func<T, IEnumerable<string>> names, Func<T, string> group)
        {
            var byKey = new Dictionary<string, List<int>>();
            for (int i = 0; i < items.Count; i++)
            {
                var keys = new HashSet<string>();
                foreach (string n in names(items[i]))
                {
                    string k = Normalize(n);
                    if (k.Length > 0) keys.Add(k);
                }
                foreach (string k in keys)
                {
                    if (!byKey.TryGetValue(k, out List<int> list)) byKey[k] = list = new List<int>();
                    list.Add(i);
                }
            }
            var reported = new HashSet<string>();
            foreach (var kv in byKey)
            {
                if (kv.Value.Count < 2) continue;
                for (int a = 0; a < kv.Value.Count; a++)
                    for (int b = a + 1; b < kv.Value.Count; b++)
                    {
                        T x = items[kv.Value[a]], y = items[kv.Value[b]];
                        string pair = $"{kv.Value[a]}-{kv.Value[b]}";
                        if (!reported.Add(pair)) continue;
                        string nx = First(names(x)), ny = First(names(y));
                        if (group(x) == group(y))
                            r.Errors.Add($"Doublon probable ({label}) : « {nx} » et « {ny} »{(group(x) != "" ? $" dans « {group(x)} »" : "")}");
                        else
                            r.Warnings.Add($"Même nom ({label}) : « {nx} » ({group(x)}) et « {ny} » ({group(y)}) : vérifier qu'il s'agit bien de deux attractions");
                    }
            }
        }

        /// <summary>Minuscules, sans accents, sans ponctuation ni article anglais initial</summary>
        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char ch in d)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(ch) || ch == ' ') sb.Append(ch);
            }
            string res = sb.ToString().Trim();
            if (res.StartsWith("the ")) res = res.Substring(4);
            return res.Replace(" ", "");
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        private static IEnumerable<string> Concat(string name, List<NamePeriod> former)
        {
            yield return name;
            if (former != null) foreach (NamePeriod n in former) yield return n.name;
        }

        private static IEnumerable<string> Concat(string name, List<string> former)
        {
            yield return name;
            if (former != null) foreach (string n in former) yield return StripParenthesis(n);
        }

        private static IEnumerable<string> NamesOf(Company c)
        {
            if (c.names != null) foreach (NamePeriod n in c.names) yield return n.name;
        }

        /// <summary>« Top Thrill 2 (depuis 2024) » → « Top Thrill 2 »</summary>
        private static string StripParenthesis(string s)
        {
            int i = s.IndexOf(" (", StringComparison.Ordinal);
            return i > 0 ? s.Substring(0, i) : s;
        }

        private static string First(IEnumerable<string> names)
        {
            foreach (string n in names) return n;
            return "";
        }

        private static void CheckMinimum(ValidationReport r, string label, int count, int min)
        {
            if (count < min) r.Errors.Add($"Seulement {count} {label} (objectif : {min})");
            else r.Infos.Add($"{count} {label} (objectif : {min})");
        }

        public static string RoleName(string role) => role == CompanyRoles.OPERATOR ? "Exploitants de parcs" : "Bureaux d'études / constructeurs";
    }
}
