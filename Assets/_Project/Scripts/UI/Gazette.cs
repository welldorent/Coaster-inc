using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Data;
using CoasterInc.Data.History;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// Polices du journal, chargées depuis Resources/Fonts et converties en polices TextMeshPro
    /// dynamiques au premier usage (aucune manipulation dans l'éditeur).
    /// Polices libres (SIL Open Font License) : UnifrakturMaguntia (titre du journal),
    /// Old Standard TT (titres, texte, légendes). Repli sur la police par défaut si absentes.
    /// </summary>
    public static class NewsFonts
    {
        private static TMP_FontAsset masthead, headline, body, italic;
        private static bool loaded;

        public static TMP_FontAsset Masthead { get { Load(); return masthead; } }
        public static TMP_FontAsset Headline { get { Load(); return headline; } }
        public static TMP_FontAsset Body     { get { Load(); return body; } }
        public static TMP_FontAsset Italic   { get { Load(); return italic; } }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            body     = Create("Fonts/OldStandard-Regular");
            headline = Or(Create("Fonts/OldStandard-Bold"), body);
            italic   = Or(Create("Fonts/OldStandard-Italic"), body);
            masthead = Or(Create("Fonts/UnifrakturMaguntia-Book"), headline);
        }

        // (pas d'opérateur ?? sur des objets Unity)
        private static TMP_FontAsset Or(TMP_FontAsset a, TMP_FontAsset b) => a != null ? a : b;

        private static TMP_FontAsset Create(string path)
        {
            Font font = Resources.Load<Font>(path);
            if (font == null)
            {
                Debug.LogWarning($"[NewsFonts] Police introuvable : Resources/{path}");
                return null;
            }
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font);
            if (asset == null) return null;
            asset.name = font.name;
            // Caractères absents de la police : repli sur la police par défaut de TextMeshPro
            if (TMP_Settings.defaultFontAsset != null)
                asset.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return asset;
        }
    }

    /// <summary>
    /// Une de « La Gazette des Manèges » : papier journal texturé, titre gothique, attraction la plus
    /// chère du semestre (gravure + synthèse), derniers brevets, classement des entreprises par valeur.
    /// </summary>
    public static class GazettePage
    {
        public static readonly Color Ink = new Color32(0x22, 0x1E, 0x1A, 0xFF);
        public static readonly Color InkSoft = new Color32(0x4A, 0x42, 0x38, 0xFF);
        private static readonly Color PaperBase = new Color32(0xF1, 0xE6, 0xCD, 0xFF);
        private static readonly Color PaperGrain = new Color(1f, 0.97f, 0.9f, 0.6f);
        private static readonly Color Highlight = new Color(1f, 0.72f, 0.01f, 0.28f);

        private const float PAGE_PADDING = 34f;
        private const float ENGRAVING_HEIGHT = 380f;
        private const int RECENT_PATENTS = 4;
        private const int RECENT_BUSINESS_NEWS = 4;
        private const int BUSINESS_NEWS_MONTHS = 12;
        private const int RANKING_ROWS = 10;           // concurrents affichés (le joueur est toujours montré)

        private static Texture2D paperTexture, vignetteTexture;

        // ===================================================================
        // PAGE
        // ===================================================================

        public static void Build(Transform parent, string companyName)
        {
            int year = GameManager.Time.CurrentYear, month = GameManager.Time.CurrentMonth;
            CompetitorManager comp = GameManager.Competitors;

            RectTransform page = BuildPaper(parent);

            // --- En-tête ---
            RectTransform top = Row(page, 30f);
            Text(top, $"Édition de {TimeManager.GetMonthName(month).ToLowerInvariant()} {year}", NewsFonts.Italic, 19f, TextAlignmentOptions.MidlineLeft);
            Text(top, $"N° {(year - GameConstants.STARTING_YEAR) * 12 + month}", NewsFonts.Headline, 19f, TextAlignmentOptions.Center);
            Text(top, $"Prix : {PriceText(year)}", NewsFonts.Italic, 19f, TextAlignmentOptions.MidlineRight);
            Rule(page, 1.5f);

            TextMeshProUGUI title = Text(page, "La Gazette des Manèges", NewsFonts.Masthead, 92f, TextAlignmentOptions.Center);
            title.enableAutoSizing = true;
            title.fontSizeMin = 48f;
            title.fontSizeMax = 92f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetHeight(title.rectTransform, 104f);

            DoubleRule(page);
            Text(page, "Le journal de l'industrie des montagnes russes  ·  Fondé en 1950", NewsFonts.Italic, 20f, TextAlignmentOptions.Center);
            Rule(page, 1f);

            // Écran large (PC) : la Une à gauche, le reste du journal à droite, comme une double page
            RectTransform front = page, rest = page;
            if (UIFactory.IsLandscape)
            {
                RectTransform spread = UIFactory.CreateRect(page, "Spread");
                HorizontalLayoutGroup sh = UIFactory.AddHorizontal(spread.gameObject, 22f);
                sh.childForceExpandWidth = false;
                sh.childForceExpandHeight = false;
                sh.childAlignment = TextAnchor.UpperLeft;
                front = Column(spread);
                VerticalRule(spread);
                rest = Column(spread);
            }

            // --- À la Une : l'attraction la plus chère du semestre ---
            BuildFrontStory(front, comp, companyName, year);

            if (front == rest) DoubleRule(page);

            // --- Vie des affaires (rachats, fusions, faillites...) ---
            BuildBusinessNews(rest, comp);

            // --- Deux colonnes : brevets récents | votre entreprise ---
            // (écran large : sous la Une, pour équilibrer la double page avec le classement à droite)
            if (front != rest) DoubleRule(front);
            RectTransform columns = UIFactory.CreateRect(front != rest ? front : rest, "Columns");
            HorizontalLayoutGroup h = UIFactory.AddHorizontal(columns.gameObject, 18f);
            h.childForceExpandWidth = false;
            h.childAlignment = TextAnchor.UpperLeft;
            RectTransform left = Column(columns);
            VerticalRule(columns);
            RectTransform right = Column(columns);
            BuildPatentColumn(left, comp);
            BuildCompanyColumn(right, comp, companyName);

            if (front == rest) DoubleRule(rest);

            // --- Classement ---
            // Bureau d'études toujours ; exploitants en plus dès que le joueur exploite une attraction (GDD § 2.0)
            BuildRanking(rest, comp, companyName, CompanyRoles.MANUFACTURER);
            if (comp.PlayerIsOperator)
            {
                DoubleRule(rest);
                BuildRanking(rest, comp, companyName, CompanyRoles.OPERATOR);
            }

            Rule(page, 1f);
            Text(page, "Cotations boursières : prochainement dans ces colonnes.", NewsFonts.Italic, 18f, TextAlignmentOptions.Center, InkSoft);
        }

        private static string PriceText(int year)
        {
            float price = 0.2f * CalculationSystem.Inflation(year);
            return price < 1f ? $"{Mathf.RoundToInt(price * 100f)} centimes" : $"{price:0.00} €";
        }

        // ===================================================================
        // À LA UNE
        // ===================================================================

        private static void BuildFrontStory(RectTransform page, CompetitorManager comp, string companyName, int year)
        {
            Kicker(page, "À LA UNE");
            IndustryCoaster c = comp.GetMostExpensiveRecent(GameConstants.NEWS_PERIOD_MONTHS);

            if (c == null)
            {
                IndustryCoaster last = comp.Coasters.Count > 0 ? comp.Coasters[comp.Coasters.Count - 1] : null;
                Text(page, last == null ? $"{year} : l'industrie des montagnes russes cherche un nouveau souffle"
                                        : "Calme plat sur les chantiers ce semestre", NewsFonts.Headline, 42f, TextAlignmentOptions.Left);
                Engraving.Create(page, last != null ? last.coasterId : "wooden", last != null ? last.inversions : 0, ENGRAVING_HEIGHT * 0.8f);
                Text(page, last == null
                    ? "Les parcs d'attractions rêvent de sensations nouvelles, mais aucun bureau d'études n'a encore relevé le défi. " +
                      $"Les premiers contrats arrivent : à qui reviendra la gloire ?"
                    : $"Aucune inauguration depuis six mois. Le dernier grand chantier, « {last.name} » ({last.companyName}), " +
                      $"date de {TimeManager.GetMonthName(last.month).ToLowerInvariant()} {last.year}. Les investisseurs s'impatientent.",
                    NewsFonts.Body, 23f, TextAlignmentOptions.Justified);
                return;
            }

            string type = TypeName(c.coasterId);
            string headline = c.isPlayer
                ? $"« {c.name} » : {companyName} frappe un grand coup"
                : $"{c.companyName} inaugure « {c.name} », l'attraction la plus chère du semestre";
            Text(page, headline, NewsFonts.Headline, 42f, TextAlignmentOptions.Left);

            Engraving.Create(page, c.coasterId, c.inversions, ENGRAVING_HEIGHT);
            Text(page, $"Notre gravure : « {c.name} », {type}, {TimeManager.GetMonthName(c.month).ToLowerInvariant()} {c.year}.",
                 NewsFonts.Italic, 18f, TextAlignmentOptions.Center, InkSoft);

            string when = $"{TimeManager.GetMonthName(c.month).ToLowerInvariant()} {c.year}";
            string inversions = c.inversions > 0 ? $", avec {c.inversions} inversion{(c.inversions > 1 ? "s" : "")}" : "";
            string length = c.trackLength > 0f ? $" de {c.trackLength:0} mètres" : "";
            string speed = c.maxSpeed > 0f ? $" filant à {c.maxSpeed:0} km/h" : "";
            string costLabel = c.costEstimated ? "Coût estimé du chantier" : "Coût du chantier";
            string verdict = c.isPlayer && c.publicScore >= 0f
                ? $" Le public lui décerne la note de <b>{c.publicScore:0.0}/10</b>."
                : " La concurrence est prévenue : il faudra viser plus haut, plus vite, plus fort.";

            string story;
            if (c.isReal)
            {
                string where = string.IsNullOrEmpty(c.parkName) ? "" :
                    $" au parc {c.parkName}{(string.IsNullOrEmpty(c.country) ? "" : $" ({c.country})")}";
                story = $"<b>{c.companyName}</b> a livré en {when} « {c.name} »{where}, {LowerFirst(type)}{length}{speed}{inversions}. ";
            }
            else
            {
                string who = c.isPlayer ? companyName : $"{c.companyName}{(string.IsNullOrEmpty(c.country) ? "" : $" ({c.country})")}";
                story = $"<b>{who}</b> a inauguré en {when} « {c.name} », {LowerFirst(type)}{length}{speed}{inversions}. ";
            }
            Text(page, story + $"{costLabel} : <b>{UIFactory.Money(c.cost)}</b>.{verdict}", NewsFonts.Body, 23f, TextAlignmentOptions.Justified);
        }

        // ===================================================================
        // VIE DES AFFAIRES
        // ===================================================================

        /// <summary>Créations, rachats, fusions, faillites et changements de nom des concurrents (12 derniers mois)</summary>
        private static void BuildBusinessNews(RectTransform page, CompetitorManager comp)
        {
            List<BusinessNews> news = comp.GetRecentBusinessNews(BUSINESS_NEWS_MONTHS);
            if (news.Count == 0) return;
            Kicker(page, "VIE DES AFFAIRES");
            for (int i = 0; i < news.Count && i < RECENT_BUSINESS_NEWS; i++)
            {
                BusinessNews n = news[i];
                Text(page, $"<b>{n.companyName}</b> {LowerFirstIfVerb(n.text)} <i><size=17>({TimeManager.GetMonthName(n.month).ToLowerInvariant()} {n.year})</size></i>",
                     NewsFonts.Body, 20f, TextAlignmentOptions.Left);
            }
            DoubleRule(page);
        }

        /// <summary>« Rachète X » → « rachète X » (le texte suit le nom de l'entreprise) ; « : » si le texte est une phrase complète</summary>
        private static string LowerFirstIfVerb(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (char.IsLower(text[0])) return text;
            return ": " + text;
        }

        // ===================================================================
        // COLONNES
        // ===================================================================

        private static void BuildPatentColumn(RectTransform col, CompetitorManager comp)
        {
            Kicker(col, "BREVETS RÉCENTS");
            IReadOnlyList<PatentNews> news = comp.PatentNews;
            if (news.Count == 0)
            {
                Text(col, "Aucun brevet déposé pour l'instant. Les laboratoires sont en ébullition.", NewsFonts.Italic, 19f, TextAlignmentOptions.Left, InkSoft);
                return;
            }
            for (int i = news.Count - 1, shown = 0; i >= 0 && shown < RECENT_PATENTS; i--, shown++)
            {
                PatentNews n = news[i];
                PatentData p = GameDatabase.GetPatent(n.patentId);
                if (p == null) continue;
                Text(col, p.patentName, NewsFonts.Headline, 20f, TextAlignmentOptions.Left);
                Text(col, $"{(n.isPlayer ? "<b>" + n.companyName + "</b>" : n.companyName)}, {TimeManager.GetMonthName(n.month).ToLowerInvariant()} {n.year}",
                     NewsFonts.Italic, 17f, TextAlignmentOptions.Left, InkSoft);
            }
        }

        private static void BuildCompanyColumn(RectTransform col, CompetitorManager comp, string companyName)
        {
            Kicker(col, "VOTRE ENTREPRISE");
            List<RankingEntry> ranking = comp.GetRanking(companyName);
            int rank = ranking.FindIndex(r => r.isPlayer) + 1;
            float change = comp.PlayerYearChange;
            Text(col, companyName, NewsFonts.Headline, 22f, TextAlignmentOptions.Left);
            Text(col, $"Valeur estimée : <b>{UIFactory.Money(comp.GetPlayerValue())}</b>", NewsFonts.Body, 19f, TextAlignmentOptions.Left);
            Text(col, $"Rang : <b>{rank}{(rank == 1 ? "er" : "e")}</b> sur {ranking.Count}", NewsFonts.Body, 19f, TextAlignmentOptions.Left);
            Text(col, $"Sur un an : {ChangeText(change)}", NewsFonts.Body, 19f, TextAlignmentOptions.Left);
            Text(col, rank == 1 ? "Le numéro un du secteur : tout le monde vous regarde."
                                : $"Encore {UIFactory.Money(ranking[rank - 2].value - ranking[rank - 1].value)} pour dépasser {ranking[rank - 2].name}.",
                 NewsFonts.Italic, 17f, TextAlignmentOptions.Left, InkSoft);
            Text(col, "Détail du calcul : Journal > Mon entreprise.", NewsFonts.Italic, 15f, TextAlignmentOptions.Left, InkSoft);
        }

        private static void BuildRanking(RectTransform page, CompetitorManager comp, string companyName, string role)
        {
            Kicker(page, role == CompanyRoles.OPERATOR
                ? "CLASSEMENT DES EXPLOITANTS DE PARCS (VALEUR TOTALE)"
                : "CLASSEMENT DES BUREAUX D'ÉTUDES (VALEUR TOTALE)");
            List<RankingEntry> ranking = comp.GetRanking(companyName, role);
            int playerIndex = ranking.FindIndex(x => x.isPlayer);
            for (int i = 0; i < ranking.Count; i++)
            {
                // Les RANKING_ROWS premiers, plus le joueur s'il est plus loin
                if (i >= RANKING_ROWS && i != playerIndex) continue;
                RankingEntry r = ranking[i];
                RectTransform row = Row(page, 38f);
                if (r.isPlayer)
                {
                    Image bg = row.gameObject.AddComponent<Image>();
                    bg.color = Highlight;
                    bg.raycastTarget = false;
                }
                var h = row.GetComponent<HorizontalLayoutGroup>();
                h.childForceExpandWidth = false;
                h.padding = new RectOffset(6, 6, 0, 0);

                TextMeshProUGUI rank = Text(row, $"{i + 1}.", NewsFonts.Headline, 21f, TextAlignmentOptions.MidlineLeft);
                UIFactory.SetWidth(rank.rectTransform, 46f);
                string country = string.IsNullOrEmpty(r.country) || r.isPlayer ? "" : $" <size=16><i>{r.country}</i></size>";
                TextMeshProUGUI name = Text(row, (r.isPlayer ? $"<b>{r.name}</b>" : r.name) + country, NewsFonts.Body, 21f, TextAlignmentOptions.MidlineLeft);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.overflowMode = TextOverflowModes.Ellipsis;
                UIFactory.SetWidth(name.rectTransform, 300f, 1f);
                TextMeshProUGUI value = Text(row, UIFactory.Money(r.value), NewsFonts.Headline, 21f, TextAlignmentOptions.MidlineRight);
                UIFactory.SetWidth(value.rectTransform, 190f);
                TextMeshProUGUI change = Text(row, ChangeText(r.yearChange), NewsFonts.Body, 18f, TextAlignmentOptions.MidlineRight);
                UIFactory.SetWidth(change.rectTransform, 110f);
                bool more = i < Mathf.Min(ranking.Count, RANKING_ROWS) - 1 || (playerIndex > i && playerIndex >= RANKING_ROWS);
                if (more) DottedRule(page);
            }
        }

        private static string ChangeText(float change)
        {
            if (Mathf.Abs(change) < 0.0005f) return "=";
            return (change > 0f ? "+" : "") + $"{change * 100f:0.0} %";
        }

        // ===================================================================
        // PAPIER (texture libre de droits + vieillissement procédural)
        // ===================================================================

        private static RectTransform BuildPaper(Transform parent)
        {
            RectTransform page = UIFactory.CreatePanel(parent, "Gazette", PaperBase);
            var shadow = page.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.25f, 0.18f, 0.08f, 0.35f);
            shadow.effectDistance = new Vector2(4f, -6f);

            // Grain du papier journal (ambientCG Paper002, CC0)
            if (paperTexture == null) paperTexture = Resources.Load<Texture2D>("Textures/newsprint");
            if (paperTexture != null)
            {
                RawImage grain = Layer(page, "Grain").gameObject.AddComponent<RawImage>();
                grain.texture = paperTexture;
                grain.color = PaperGrain;
                grain.raycastTarget = false;
            }

            // Bords jaunis
            RawImage vignette = Layer(page, "Vignette").gameObject.AddComponent<RawImage>();
            vignette.texture = VignetteTexture();
            vignette.raycastTarget = false;

            // Pli horizontal du journal, au milieu
            RectTransform fold = Layer(page, "Fold");
            fold.anchorMin = new Vector2(0f, 0.5f);
            fold.anchorMax = new Vector2(1f, 0.5f);
            fold.sizeDelta = new Vector2(0f, 3f);
            fold.offsetMin = new Vector2(0f, -1.5f);
            fold.offsetMax = new Vector2(0f, 1.5f);
            fold.gameObject.AddComponent<Image>().color = new Color(0.35f, 0.27f, 0.15f, 0.12f);
            fold.GetComponent<Image>().raycastTarget = false;

            UIFactory.AddVertical(page.gameObject, 10f,
                new RectOffset((int)PAGE_PADDING, (int)PAGE_PADDING, 22, (int)PAGE_PADDING), fitHeight: false);
            return page;
        }

        /// <summary>Calque décoratif étiré sur toute la page, ignoré par la mise en page</summary>
        private static RectTransform Layer(Transform page, string name)
        {
            RectTransform rt = UIFactory.CreateRect(page, name);
            UIFactory.Stretch(rt);
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return rt;
        }

        /// <summary>Dégradé brun transparent au centre, plus marqué dans les coins (papier vieilli)</summary>
        private static Texture2D VignetteTexture()
        {
            if (vignetteTexture != null) return vignetteTexture;
            const int size = 128;
            vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "GazetteVignette" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.9f + dy * dy * 0.9f);
                    float edge = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d)) * 0.45f
                            + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.93f, 1f, edge)) * 0.25f;
                    pixels[y * size + x] = new Color32(0x8A, 0x63, 0x2E, (byte)(Mathf.Clamp01(a) * 255));
                }
            vignetteTexture.SetPixels32(pixels);
            vignetteTexture.Apply();
            return vignetteTexture;
        }

        // ===================================================================
        // TYPOGRAPHIE ET FILETS
        // ===================================================================

        private static TextMeshProUGUI Text(Transform parent, string text, TMP_FontAsset font, float size, TextAlignmentOptions align, Color? color = null)
        {
            TextMeshProUGUI t = UIFactory.CreateText(parent, text, size, color ?? Ink, align);
            if (font != null) t.font = font;
            t.fontStyle = FontStyles.Normal;
            t.lineSpacing = -8f;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Surtitre de rubrique en capitales espacées</summary>
        private static void Kicker(Transform parent, string text)
        {
            TextMeshProUGUI t = Text(parent, text, NewsFonts.Headline, 18f, TextAlignmentOptions.Left, InkSoft);
            t.characterSpacing = 6f;
        }

        private static RectTransform Row(Transform parent, float height)
        {
            RectTransform row = UIFactory.CreateRow(parent, height, 8f);
            return row;
        }

        private static RectTransform Column(Transform parent)
        {
            RectTransform col = UIFactory.CreateRect(parent, "Column");
            UIFactory.AddVertical(col.gameObject, 4f, new RectOffset(), fitHeight: false);
            var le = col.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.preferredWidth = 100f;
            return col;
        }

        private static void Rule(Transform parent, float thickness)
        {
            RectTransform r = UIFactory.CreatePanel(parent, "Rule", Ink);
            UIFactory.SetHeight(r, thickness);
        }

        private static void DoubleRule(Transform parent)
        {
            RectTransform box = UIFactory.CreateRect(parent, "DoubleRule");
            UIFactory.AddVertical(box.gameObject, 3f, new RectOffset(), fitHeight: false);
            Rule(box, 4f);
            Rule(box, 1f);
        }

        private static void DottedRule(Transform parent)
        {
            RectTransform r = UIFactory.CreatePanel(parent, "Dots", new Color(Ink.r, Ink.g, Ink.b, 0.25f));
            UIFactory.SetHeight(r, 1f);
        }

        private static void VerticalRule(Transform parent)
        {
            RectTransform r = UIFactory.CreatePanel(parent, "VRule", Ink);
            var le = r.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 1.5f;
            le.flexibleWidth = 0f;
        }

        private static string TypeName(string coasterId)
        {
            CoasterData d = GameDatabase.GetCoaster(coasterId);
            return d != null ? d.coasterName : "montagne russe";
        }

        private static string LowerFirst(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);
    }

    /// <summary>
    /// Gravure à l'encre d'une montagne russe (profil selon le type, loopings si inversions),
    /// façon illustration de journal : ciel hachuré, soleil, structure, sol hachuré.
    /// Tracée quand la taille est connue.
    /// </summary>
    public class Engraving : MonoBehaviour
    {
        private const int SAMPLES = 70;
        private const float SUPPORT_STEP = 26f;

        private string coasterId;
        private int inversions;
        private Vector2 builtSize;
        private RectTransform canvas;

        public static Engraving Create(Transform parent, string coasterId, int inversions, float height)
        {
            RectTransform frame = UIFactory.CreatePanel(parent, "Engraving", GazettePage.Ink);
            UIFactory.SetHeight(frame, height);
            RectTransform inner = UIFactory.CreatePanel(frame, "Plate", new Color32(0xF4, 0xEA, 0xD2, 0xFF));
            UIFactory.Stretch(inner, 3f, 3f, 3f, 3f);
            inner.gameObject.AddComponent<RectMask2D>();

            var e = frame.gameObject.AddComponent<Engraving>();
            e.coasterId = string.IsNullOrEmpty(coasterId) ? "wooden" : coasterId;
            e.inversions = inversions;
            e.canvas = UIFactory.CreateRect(inner, "Drawing");
            UIFactory.Stretch(e.canvas);
            return e;
        }

        private void LateUpdate()
        {
            if (canvas == null) return;
            Vector2 size = canvas.rect.size;
            if (size.x <= 1f || size == builtSize) return;
            builtSize = size;
            for (int i = canvas.childCount - 1; i >= 0; i--) Destroy(canvas.GetChild(i).gameObject);
            Draw(size);
        }

        private void Draw(Vector2 size)
        {
            Color ink = GazettePage.Ink;
            float w = size.x, h = size.y;
            float ground = -h / 2f + h * 0.16f;
            Vector2 P(float x, float y) => new Vector2(-w / 2f + x * w, ground + y * (h * 0.74f));

            // Ciel : hachures horizontales, plus denses vers le haut
            for (float y = h / 2f - 6f; y > ground + h * 0.25f; y -= 7f)
            {
                float k = Mathf.InverseLerp(ground + h * 0.25f, h / 2f, y);
                Line(new Vector2(-w / 2f, y), new Vector2(w / 2f, y), 1f, new Color(ink.r, ink.g, ink.b, 0.05f + 0.12f * k));
            }

            // Soleil (anneau + rayons)
            Vector2 sun = new Vector2(w / 2f - w * 0.12f, h / 2f - h * 0.2f);
            RectTransform ring = UIFactory.CreatePanel(canvas, "Sun", ink);
            Image ri = ring.GetComponent<Image>();
            ri.sprite = UISprites.Ring;
            ri.preserveAspect = true;
            ri.raycastTarget = false;
            ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.5f);
            ring.sizeDelta = new Vector2(52f, 52f);
            ring.anchoredPosition = sun;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Line(sun + d * 34f, sun + d * 46f, 1.5f, ink);
            }

            // Profil de la piste
            List<Vector2> track = BuildTrack(size, P);

            // Structure : poteaux (et croisillons pour le bois) sous la piste
            bool wooden = coasterId == "wooden";
            float lastX = float.MinValue;
            Vector2 lastTop = Vector2.zero;
            foreach (Vector2 p in track)
            {
                if (p.x - lastX < SUPPORT_STEP || p.y <= ground + 4f) continue;
                Line(new Vector2(p.x, ground), p, wooden ? 2f : 2.5f, new Color(ink.r, ink.g, ink.b, 0.8f));
                if (wooden && lastX > float.MinValue && Mathf.Abs(p.x - lastX) < SUPPORT_STEP * 2f)
                {
                    Line(new Vector2(lastX, ground), p, 1f, new Color(ink.r, ink.g, ink.b, 0.45f));
                    Line(lastTop, new Vector2(p.x, ground), 1f, new Color(ink.r, ink.g, ink.b, 0.45f));
                }
                lastX = p.x;
                lastTop = p;
            }

            // Rails : deux traits parallèles
            for (int i = 0; i < track.Count - 1; i++)
            {
                Vector2 a = track[i], b = track[i + 1];
                Vector2 n = Vector2.Perpendicular((b - a).normalized) * 3.5f;
                Line(a + n, b + n, 2.5f, ink);
                Line(a - n, b - n, 1.5f, ink);
            }

            // Train sur la montée
            int start = Mathf.Clamp(Mathf.RoundToInt(track.Count * 0.08f), 0, track.Count - 2);
            for (int k = 0; k < 3; k++)
            {
                int i = Mathf.Clamp(start + k * 2, 0, track.Count - 2);
                Vector2 a = track[i], b = track[i + 1];
                float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                RectTransform car = UIFactory.CreatePanel(canvas, "Car", ink);
                car.GetComponent<Image>().raycastTarget = false;
                car.anchorMin = car.anchorMax = new Vector2(0.5f, 0.5f);
                car.sizeDelta = new Vector2(20f, 11f);
                car.anchoredPosition = a + Vector2.Perpendicular((b - a).normalized) * 9f;
                car.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            // Sol hachuré et arbres
            Line(new Vector2(-w / 2f, ground), new Vector2(w / 2f, ground), 2f, ink);
            for (float x = -w / 2f + 4f; x < w / 2f; x += 9f)
                Line(new Vector2(x, ground - 2f), new Vector2(x - 8f, ground - h * 0.14f), 1f, new Color(ink.r, ink.g, ink.b, 0.35f));
            foreach (float tx in new[] { 0.03f, 0.97f, 0.9f })
            {
                Vector2 basePos = new Vector2(-w / 2f + tx * w, ground);
                Line(basePos, basePos + new Vector2(0f, 26f), 2f, ink);
                RectTransform crown = UIFactory.CreatePanel(canvas, "Tree", ink);
                UISprites.MakeCircle(crown.GetComponent<Image>());
                crown.GetComponent<Image>().raycastTarget = false;
                crown.anchorMin = crown.anchorMax = new Vector2(0.5f, 0.5f);
                crown.sizeDelta = new Vector2(30f, 30f);
                crown.anchoredPosition = basePos + new Vector2(0f, 38f);
            }
        }

        /// <summary>Points de la piste en pixels (centre du dessin = origine)</summary>
        private List<Vector2> BuildTrack(Vector2 size, System.Func<float, float, Vector2> P)
        {
            Vector2[] keys = Profile(coasterId);
            var points = new List<Vector2>();
            for (int i = 0; i <= SAMPLES; i++)
            {
                float u = (float)i / SAMPLES;
                points.Add(Sample(keys, u, P));
            }

            // Loopings : insérés aux points bas de la seconde moitié
            int loops = Mathf.Min(inversions, 2);
            if (loops > 0)
            {
                float radius = size.y * 0.16f;
                var lows = new List<int>();
                for (int i = SAMPLES / 3; i < SAMPLES - 3; i++)
                    if (points[i].y < points[i - 1].y && points[i].y <= points[i + 1].y) lows.Add(i);
                for (int l = Mathf.Min(loops, lows.Count) - 1; l >= 0; l--)
                {
                    int at = lows[l];
                    Vector2 bottom = points[at];
                    Vector2 center = bottom + new Vector2(0f, radius);
                    var circle = new List<Vector2>();
                    for (int s = 1; s <= 24; s++)
                    {
                        float a = -Mathf.PI / 2f + s * Mathf.PI * 2f / 24f;
                        circle.Add(center + new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius) + new Vector2(s * 0.6f, 0f));
                    }
                    points.InsertRange(at + 1, circle);
                    for (int k = at + 1 + circle.Count; k < points.Count; k++) points[k] += new Vector2(24 * 0.6f, 0f);
                }
            }
            return points;
        }

        /// <summary>Interpolation douce (cosinus) entre les points clés</summary>
        private static Vector2 Sample(Vector2[] keys, float u, System.Func<float, float, Vector2> P)
        {
            for (int i = 0; i < keys.Length - 1; i++)
            {
                if (u > keys[i + 1].x) continue;
                float t = Mathf.InverseLerp(keys[i].x, keys[i + 1].x, u);
                float s = (1f - Mathf.Cos(t * Mathf.PI)) / 2f;
                return P(u, Mathf.Lerp(keys[i].y, keys[i + 1].y, s));
            }
            return P(u, keys[keys.Length - 1].y);
        }

        /// <summary>Points clés (x, hauteur) de 0 à 1 selon le type de coaster</summary>
        private static Vector2[] Profile(string id) => id switch
        {
            "wild_mouse" => new[] { V(0f, 0.05f), V(0.14f, 0.7f), V(0.26f, 0.7f), V(0.3f, 0.55f), V(0.42f, 0.55f), V(0.46f, 0.4f),
                                    V(0.58f, 0.4f), V(0.62f, 0.27f), V(0.75f, 0.27f), V(0.8f, 0.12f), V(1f, 0.08f) },
            "launched"   => new[] { V(0f, 0.04f), V(0.3f, 0.04f), V(0.42f, 1f), V(0.52f, 0.04f), V(0.64f, 0.45f), V(0.74f, 0.1f),
                                    V(0.86f, 0.3f), V(1f, 0.06f) },
            "inverted"   => new[] { V(0f, 0.05f), V(0.18f, 0.95f), V(0.3f, 0.08f), V(0.42f, 0.5f), V(0.54f, 0.06f), V(0.68f, 0.45f),
                                    V(0.8f, 0.08f), V(1f, 0.15f) },
            "steel"      => new[] { V(0f, 0.05f), V(0.18f, 0.9f), V(0.3f, 0.06f), V(0.42f, 0.6f), V(0.54f, 0.08f), V(0.66f, 0.4f),
                                    V(0.78f, 0.08f), V(0.88f, 0.22f), V(1f, 0.06f) },
            _            => new[] { V(0f, 0.05f), V(0.18f, 0.82f), V(0.3f, 0.1f), V(0.42f, 0.6f), V(0.52f, 0.14f), V(0.64f, 0.45f),
                                    V(0.74f, 0.14f), V(0.85f, 0.3f), V(1f, 0.08f) }
        };

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private void Line(Vector2 a, Vector2 b, float thickness, Color color) =>
            OfficeScene.Line(canvas, a, b, thickness, color).raycastTarget = false;
    }
}
