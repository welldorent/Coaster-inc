#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using CoasterInc.Data.History;

namespace CoasterInc.EditorTools
{
    /// <summary>
    /// Fenêtre de consultation de la base historique : menu « Coaster Inc > Base de données ».
    /// Tableaux filtrables (attractions, parcs, entreprises, types), concurrents actifs par année,
    /// et rapport de vérification (doublons, références cassées, couverture des concurrents).
    /// Les lignes en double sont surlignées en rouge, les homonymes dans des parcs différents en jaune.
    /// </summary>
    public class HistoryDatabaseWindow : EditorWindow
    {
        private const string DATA_FOLDER = "Assets/_Project/Resources/Data/History";
        private static readonly string[] TABS = { "Vérification", "Attractions", "Parcs", "Entreprises", "Types", "Concurrents par année" };
        private static readonly string[] ATTRACTION_SORTS = { "Nom", "Ouverture", "Parc", "Type", "Constructeur" };
        private static readonly Color DUPLICATE_COLOR = new Color(1f, 0.45f, 0.45f, 0.35f);
        private static readonly Color HOMONYM_COLOR = new Color(1f, 0.85f, 0.3f, 0.3f);
        private static readonly Color ZEBRA_COLOR = new Color(0.5f, 0.5f, 0.5f, 0.08f);

        private int tab;
        private string search = "";
        private int attractionSort;
        private bool onlyCoasters;
        private bool onlyPartial;
        private int year = 1990;
        private Vector2 scroll;

        private ValidationReport report;
        private HashSet<string> duplicateAttractions = new HashSet<string>();
        private HashSet<string> homonymAttractions = new HashSet<string>();
        private HashSet<string> duplicateParks = new HashSet<string>();

        [MenuItem("Coaster Inc/Base de données")]
        public static void Open()
        {
            var w = GetWindow<HistoryDatabaseWindow>("Base de données");
            w.minSize = new Vector2(900f, 400f);
            w.Reload();
        }

        private void OnEnable() => Reload();

        private void Reload()
        {
            HistoryDatabase.Reload();
            report = HistoryValidator.Validate(HistoryDatabase.Data);
            ComputeDuplicates();
            Repaint();
        }

        // ===================================================================
        // INTERFACE
        // ===================================================================

        private void OnGUI()
        {
            HistoryData db = HistoryDatabase.Data;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                tab = GUILayout.Toolbar(tab, TABS, EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Relire les fichiers", EditorStyles.toolbarButton)) Reload();
                if (GUILayout.Button("Ouvrir le dossier", EditorStyles.toolbarButton))
                    EditorUtility.RevealInFinder(DATA_FOLDER + "/companies.json");
            }

            string status = report.IsValid
                ? $"Base valide : {db.attractions.Count} attractions, {db.parks.Count} parcs, {db.companies.Count} entreprises, {db.types.Count} types"
                : $"{report.Errors.Count} erreur(s) : voir l'onglet Vérification";
            EditorGUILayout.HelpBox(status + $"  ·  {report.Warnings.Count} alerte(s)", report.IsValid ? MessageType.Info : MessageType.Error);

            if (tab >= 1 && tab <= 4)
                search = EditorGUILayout.TextField("Rechercher", search);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case 0: DrawReport(); break;
                case 1: DrawAttractions(db); break;
                case 2: DrawParks(db); break;
                case 3: DrawCompanies(db); break;
                case 4: DrawTypes(db); break;
                case 5: DrawCompetitorsByYear(db); break;
            }
            EditorGUILayout.EndScrollView();
        }

        // ------------------------------------------------------------ Vérification

        private void DrawReport()
        {
            Section($"Erreurs ({report.Errors.Count})");
            if (report.Errors.Count == 0) EditorGUILayout.LabelField("Aucune erreur : pas de doublon ni de référence cassée.");
            foreach (string e in report.Errors) EditorGUILayout.HelpBox(e, MessageType.Error);

            Section($"Alertes ({report.Warnings.Count})");
            if (report.Warnings.Count == 0) EditorGUILayout.LabelField("Aucune alerte.");
            foreach (string w in report.Warnings) EditorGUILayout.HelpBox(w, MessageType.Warning);

            Section("Statistiques");
            foreach (string i in report.Infos) EditorGUILayout.LabelField("• " + i);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Doublons recherchés : identifiants identiques ; noms (actuels ou anciens) identiques après normalisation " +
                "(sans accents, majuscules, ponctuation ni « The ») dans un même parc. Le même nom dans deux parcs différents " +
                "est signalé en alerte (souvent deux copies réelles d'une attraction).", MessageType.None);
        }

        // ------------------------------------------------------------- Attractions

        private void DrawAttractions(HistoryData db)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                attractionSort = EditorGUILayout.Popup("Trier par", attractionSort, ATTRACTION_SORTS, GUILayout.Width(320f));
                onlyCoasters = GUILayout.Toggle(onlyCoasters, "Montagnes russes seulement", GUILayout.Width(190f));
                onlyPartial = GUILayout.Toggle(onlyPartial, "Fiches à compléter", GUILayout.Width(140f));
            }

            IEnumerable<Attraction> rows = db.attractions.Where(a =>
                Matches(search, a.id, a.name, a.parkId, ParkName(a.parkId), a.subtypeId, ManufacturerLabel(a), string.Join(" ", a.formerNames)));
            if (onlyCoasters) rows = rows.Where(a => a.typeId == "roller_coaster");
            if (onlyPartial) rows = rows.Where(a => a.partial);
            switch (attractionSort)
            {
                case 1: rows = rows.OrderBy(a => a.opened); break;
                case 2: rows = rows.OrderBy(a => ParkName(a.parkId)).ThenBy(a => a.opened); break;
                case 3: rows = rows.OrderBy(a => a.typeId).ThenBy(a => a.subtypeId); break;
                case 4: rows = rows.OrderBy(ManufacturerLabel).ThenBy(a => a.opened); break;
                default: rows = rows.OrderBy(a => HistoryValidator.Normalize(a.name)); break;
            }
            List<Attraction> list = rows.ToList();
            EditorGUILayout.LabelField($"{list.Count} attraction(s)", EditorStyles.miniLabel);

            Header(("Nom", 210), ("Parc", 170), ("Type / sous-type", 190), ("Constructeur", 150), ("Ouverture", 80), ("Fermeture", 80),
                   ("H (m)", 50), ("km/h", 50), ("L (m)", 55), ("Inv.", 35), ("Pers./h", 55), ("Coût réel", 110), ("Estimé (M$)", 80), ("Id", 170));
            HistoryEconomics eco = HistoryDatabase.Economics;
            for (int i = 0; i < list.Count; i++)
            {
                Attraction a = list[i];
                AttractionType type = HistoryDatabase.GetAttractionType(a.typeId);
                AttractionSubtype sub = HistoryDatabase.GetSubtype(a.typeId, a.subtypeId);
                float estimate = eco.EstimateCostUsdAtOpening(a, type);
                Color? bg = duplicateAttractions.Contains(a.id) ? DUPLICATE_COLOR : homonymAttractions.Contains(a.id) ? HOMONYM_COLOR : (Color?)null;
                Row(i, bg, a.name + (a.partial ? "  (à compléter)" : "") + (a.formerNames.Count > 0 ? $"\n  ex : {string.Join(", ", a.formerNames)}" : ""),
                    ParkName(a.parkId), $"{(type != null ? type.name : a.typeId)} / {(sub != null ? sub.name : a.subtypeId)}{(a.indoor ? " (couvert)" : "")}",
                    ManufacturerLabel(a), a.opened, a.closed, Num(a.heightM), Num(a.speedKmh), Num(a.lengthM), Num(a.inversions), Num(a.capacityPerHour),
                    a.HasCost ? $"{a.costMillions:0.###} M {a.costCurrency}{(a.costApprox ? " ~" : "")}" : "?",
                    estimate > 0f ? $"{estimate:0.0}" : "?", a.id);
            }
        }

        // ------------------------------------------------------------------ Parcs

        private void DrawParks(HistoryData db)
        {
            List<Park> list = db.parks.Where(p => Matches(search, p.id, p.name, p.city, p.country, string.Join(" ", p.formerNames.Select(n => n.name))))
                                      .OrderBy(p => p.opened).ToList();
            EditorGUILayout.LabelField($"{list.Count} parc(s)", EditorStyles.miniLabel);
            Header(("Nom", 220), ("Ville", 130), ("Pays", 110), ("Ouverture", 85), ("Fermeture", 80), ("Exploitant actuel", 210),
                   ("Visiteurs (M)", 120), ("Attractions", 75), ("Id", 180));
            for (int i = 0; i < list.Count; i++)
            {
                Park p = list[i];
                OperatorPeriod op = p.operators.Count > 0 ? p.operators[p.operators.Count - 1] : null;
                AttendancePoint att = p.attendance.OrderBy(x => x.year).LastOrDefault();
                int count = db.attractions.Count(a => a.parkId == p.id);
                Row(i, duplicateParks.Contains(p.id) ? DUPLICATE_COLOR : (Color?)null,
                    p.name + (p.partial ? "  (à compléter)" : "") + (p.formerNames.Count > 0 ? $"\n  ex : {string.Join(", ", p.formerNames.Select(n => n.name))}" : ""),
                    p.city, p.country, p.opened, p.closed, op == null ? "?" : OperatorLabel(op),
                    att == null ? "?" : $"{att.millions:0.0#} ({att.year}){(att.approx ? " ~" : "")}", count.ToString(), p.id);
            }
        }

        // ------------------------------------------------------------ Entreprises

        private void DrawCompanies(HistoryData db)
        {
            List<Company> list = db.companies.Where(c => Matches(search, c.id, c.country, c.hq, string.Join(" ", c.names.Select(n => n.name))))
                                             .OrderBy(c => c.role).ThenBy(c => c.activeFrom).ToList();
            EditorGUILayout.LabelField($"{list.Count} entreprise(s)", EditorStyles.miniLabel);
            Header(("Noms successifs", 360), ("Rôle", 110), ("Pays", 90), ("Concurrente", 95), ("Fin", 160), ("Chiffres d'affaires", 210), ("Id", 120));
            for (int i = 0; i < list.Count; i++)
            {
                Company c = list[i];
                string names = string.Join("\n", c.names.Select(n => $"{n.name} ({n.from}-{(n.to == 0 ? "" : n.to.ToString())}){(n.approx ? " ~" : "")}"));
                Company succ = HistoryDatabase.GetCompany(c.successorId);
                string end = c.activeTo == 0 ? "active" : $"{EndLabel(c.endType)}{(succ != null ? " → " + succ.CurrentName : "")}";
                var fin = c.financials.Where(f => f.metric != "employees").ToList();
                int sourced = fin.Count(f => !f.estimate);
                string finText = fin.Count == 0 ? "aucun" : $"{fin.Count} ({sourced} sourcés, {fin.Count - sourced} estimés) {fin.Min(f => f.year)}-{fin.Max(f => f.year)}";
                Row(i, null, names, c.role == CompanyRoles.OPERATOR ? "Exploitant" : "Constructeur", c.country,
                    $"{c.activeFrom}-{(c.activeTo == 0 ? "" : c.activeTo.ToString())}", end, finText, c.id);
            }
        }

        // ------------------------------------------------------------------ Types

        private void DrawTypes(HistoryData db)
        {
            Header(("Type", 200), ("Sous-type", 220), ("Attractions", 80), ("Coef. coût", 80), ("Coaster du jeu", 110), ("Description", 420));
            int i = 0;
            foreach (AttractionType t in db.types)
            {
                if (!Matches(search, t.id, t.name, string.Join(" ", t.subtypes.Select(s => s.name + " " + s.id)))) continue;
                foreach (AttractionSubtype s in t.subtypes)
                {
                    int count = db.attractions.Count(a => a.typeId == t.id && a.subtypeId == s.id);
                    Row(i++, null, $"{t.name}  ({t.id})", $"{s.name}  ({s.id})", count.ToString(), $"× {s.costMultiplier:0.##}",
                        s.gameCoasterId, s.description);
                }
            }
        }

        // ------------------------------------------------------ Concurrents par année

        private void DrawCompetitorsByYear(HistoryData db)
        {
            year = EditorGUILayout.IntSlider("Année", year, HistoryValidator.FIRST_YEAR, HistoryValidator.LAST_YEAR);
            EditorGUILayout.HelpBox("Valeur de tendance (sans aléas) en monnaie du jeu, d'après les chiffres d'affaires de la base. " +
                                    "Le joueur démarre avec 50 000 €.", MessageType.None);
            HistoryEconomics eco = HistoryDatabase.Economics;
            foreach (string role in new[] { CompanyRoles.MANUFACTURER, CompanyRoles.OPERATOR })
            {
                var active = db.companies.Where(c => c.role == role && c.IsActive(year))
                                         .OrderByDescending(c => eco.CompanyGameValue(c, year)).ToList();
                Section($"{HistoryValidator.RoleName(role)} : {active.Count} actifs en {year}");
                Header(("Nom en " + year, 320), ("Pays", 110), ("Valeur (jeu)", 130), ("Id", 140));
                for (int i = 0; i < active.Count; i++)
                    Row(i, active.Count < CoasterInc.GameConstants.MIN_ACTIVE_COMPETITORS ? DUPLICATE_COLOR : (Color?)null,
                        active[i].NameAt(year), active[i].country, $"{eco.CompanyGameValue(active[i], year):N0} €", active[i].id);
            }
        }

        // ===================================================================
        // DOUBLONS (surlignage)
        // ===================================================================

        private void ComputeDuplicates()
        {
            duplicateAttractions.Clear(); homonymAttractions.Clear(); duplicateParks.Clear();
            HistoryData db = HistoryDatabase.Data;

            var byName = new Dictionary<string, List<Attraction>>();
            foreach (Attraction a in db.attractions)
                foreach (string n in new[] { a.name }.Concat(a.formerNames.Select(StripParenthesis)))
                {
                    string k = HistoryValidator.Normalize(n);
                    if (k.Length == 0) continue;
                    if (!byName.TryGetValue(k, out var l)) byName[k] = l = new List<Attraction>();
                    if (!l.Contains(a)) l.Add(a);
                }
            foreach (var l in byName.Values.Where(l => l.Count > 1))
                foreach (Attraction a in l)
                {
                    if (l.Any(b => b != a && b.parkId == a.parkId)) duplicateAttractions.Add(a.id);
                    else homonymAttractions.Add(a.id);
                }
            foreach (var g in db.attractions.GroupBy(a => a.id).Where(g => g.Count() > 1)) duplicateAttractions.Add(g.Key);

            foreach (var g in db.parks.GroupBy(p => HistoryValidator.Normalize(p.name)).Where(g => g.Count() > 1))
                foreach (Park p in g) duplicateParks.Add(p.id);
            foreach (var g in db.parks.GroupBy(p => p.id).Where(g => g.Count() > 1)) duplicateParks.Add(g.Key);
        }

        // ===================================================================
        // UTILITAIRES DE DESSIN
        // ===================================================================

        private (string label, float width)[] columns;

        private void Header(params (string label, float width)[] cols)
        {
            columns = cols;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                foreach (var c in cols) GUILayout.Label(c.label, EditorStyles.boldLabel, GUILayout.Width(c.width));
        }

        private void Row(int index, Color? background, params string[] cells)
        {
            Rect r = EditorGUILayout.BeginHorizontal();
            if (background.HasValue) EditorGUI.DrawRect(r, background.Value);
            else if (index % 2 == 1) EditorGUI.DrawRect(r, ZEBRA_COLOR);
            var style = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = false };
            float height = EditorGUIUtility.singleLineHeight;
            for (int i = 0; i < cells.Length && i < columns.Length; i++)
                height = Mathf.Max(height, style.CalcHeight(new GUIContent(cells[i] ?? ""), columns[i].width));
            for (int i = 0; i < cells.Length && i < columns.Length; i++)
                EditorGUILayout.SelectableLabel(cells[i] ?? "", style, GUILayout.Width(columns[i].width), GUILayout.Height(height));
            EditorGUILayout.EndHorizontal();
        }

        private static void Section(string title)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        private static bool Matches(string query, params string[] fields)
        {
            if (string.IsNullOrWhiteSpace(query)) return true;
            string q = HistoryValidator.Normalize(query);
            foreach (string f in fields)
                if (!string.IsNullOrEmpty(f) && HistoryValidator.Normalize(f).Contains(q)) return true;
            return false;
        }

        private static string ParkName(string id)
        {
            Park p = HistoryDatabase.GetPark(id);
            return p != null ? p.name : $"? {id}";
        }

        private static string ManufacturerLabel(Attraction a)
        {
            Company c = HistoryDatabase.GetCompany(a.manufacturerId);
            if (c != null) return a.OpenedYear > 0 ? c.NameAt(a.OpenedYear) : c.CurrentName;
            if (!string.IsNullOrEmpty(a.manufacturerId)) return $"? {a.manufacturerId}";
            return string.IsNullOrEmpty(a.manufacturerName) ? "?" : a.manufacturerName;
        }

        private static string OperatorLabel(OperatorPeriod o)
        {
            Company c = HistoryDatabase.GetCompany(o.companyId);
            return c != null ? c.CurrentName : (string.IsNullOrEmpty(o.name) ? "?" : o.name);
        }

        private static string EndLabel(string endType)
        {
            switch (endType)
            {
                case "bankruptcy": return "faillite";
                case "merger": return "fusion";
                case "acquisition": return "rachat";
                case "exit": return "retrait";
                default: return string.IsNullOrEmpty(endType) ? "fin" : endType;
            }
        }

        private static string StripParenthesis(string s)
        {
            int i = s.IndexOf(" (", StringComparison.Ordinal);
            return i > 0 ? s.Substring(0, i) : s;
        }

        private static string Num(float v) => v < 0f ? "?" : v.ToString("0.#");
        private static string Num(int v) => v < 0 ? "?" : v.ToString();
    }
}
#endif
