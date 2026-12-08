using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;

namespace CoasterInc.UI
{
    /// <summary>
    /// Présentation du mode de jeu au début d'une partie : quelques pages illustrées
    /// (société, contrats, Atelier, chantier et points, inauguration, recherche, argent).
    /// La première page permet de nommer la société. Le jeu reste en pause pendant la présentation.
    /// </summary>
    public class IntroPanel : MonoBehaviour
    {
        private struct Page
        {
            public string title, body, icon;
            public Color color;
            public bool askCompanyName, showPoints;
        }

        private Page[] pages;
        private int index;
        private RectTransform card;
        private TMP_InputField nameInput;
        private string companyName;
        private Action onClose;

        /// <summary>Affiche la présentation par-dessus l'interface</summary>
        public static IntroPanel Show(Transform canvas, Action onClose)
        {
            RectTransform overlay = UIFactory.CreatePanel(canvas, "Intro", new Color(0.1f, 0.12f, 0.2f, 0.75f), raycast: true);
            UIFactory.Stretch(overlay);
            var panel = overlay.gameObject.AddComponent<IntroPanel>();
            panel.onClose = onClose;
            panel.companyName = GameManager.Instance.CompanyName;
            panel.BuildPages();
            panel.ShowPage(0);
            return panel;
        }

        private void BuildPages()
        {
            FinanceManager f = GameManager.Finance;
            pages = new[]
            {
                new Page
                {
                    title = "Bienvenue en 1950 !", icon = "1950", color = UIFactory.Sensation, askCompanyName = true,
                    body = "Vous venez de fonder un petit bureau d'études de montagnes russes. Les parcs d'attractions vont faire appel à vous : " +
                           "à vous d'écrire l'histoire des coasters, de 1950 à 2030.\n\nComment s'appelle votre société ?"
                },
                new Page
                {
                    title = "Les contrats", icon = "€", color = UIFactory.TabColors[1],
                    body = "Des parcs vous proposent des contrats : un type de coaster, une vitesse et une longueur minimales, une date limite et vos honoraires.\n\n" +
                           "Vous êtes un bureau d'études : le client paie la construction, vous n'avancez rien. Vos honoraires sont versés à la livraison, " +
                           $"avec une prime si la qualité est excellente. En retard, une partie est retenue ; après {GameConstants.CONTRACT_LATE_MAX_MONTHS} mois de retard, le client résilie."
                },
                new Page
                {
                    title = "L'Atelier", icon = "PLAN", color = UIFactory.Primary,
                    body = "Dans l'Atelier, dessinez le coaster du client : longueur, vitesse, inversions et options (airtime, thématisation...). " +
                           "Le coût de construction (plafonné par le client), le délai et la qualité prévue s'affichent en direct.\n\n" +
                           "La page <b>Planning</b> montre la difficulté technique du projet, sa durée théorique et le nombre de salariés requis mois par mois."
                },
                new Page
                {
                    title = "La production", icon = "", color = UIFactory.Engineering, showPoints = true,
                    body = "Chaque projet avance sur trois axes : <b>Ingénierie & structure</b>, <b>Thématisation & décors</b> et <b>Sécurité & automatisation</b>. " +
                           "Sur chaque graphique, les pointillés indiquent le nombre idéal de salariés, qui évolue au fil du projet.\n\n" +
                           "Avec + et -, suivez cette ligne au plus près : <b>aligné</b>, tout va bien ; <b>trop</b> de monde, des bugs ; " +
                           $"<b>pas assez</b>, l'axe ralentit et des <b><color={UIFactory.Hex(UIFactory.Defect)}>bugs</color></b> apparaissent.\n\n" +
                           "Une fois les trois axes terminés, c'est vous qui touchez <b>Livrer</b> : attendre permet de corriger les derniers bugs, mais gare au retard !"
                },
                new Page
                {
                    title = "L'inauguration", icon = "8/10", color = UIFactory.Gold,
                    body = "Une fois le chantier terminé, le coaster ouvre au public, qui lui donne une note sur 10.\n\n" +
                           "Une belle note rapporte une prime et de la réputation. Avec la réputation viennent des clients plus prestigieux, et des contrats plus difficiles."
                },
                new Page
                {
                    title = "La recherche", icon = "R&D", color = UIFactory.Research,
                    body = "Recherchez de nouvelles technologies : barres de maintien, rails en acier, loopings, lancements...\n\n" +
                           "Certaines exigent un <b>brevet</b> : une découverte générale (un matériau, l'automate programmable...). " +
                           "Financez-la auprès d'un bureau de recherche externe avant la concurrence : " +
                           $"pendant {GameConstants.PATENT_DURATION_YEARS} ans, ceux qui l'exploitent vous versent {GameConstants.PATENT_ROYALTY_RATE:P0} de redevance. Sinon, c'est vous qui payez."
                },
                new Page
                {
                    title = "L'argent", icon = "€", color = UIFactory.Danger,
                    body = $"Votre bureau coûte {UIFactory.Money(f.OfficeCost)} par mois (salaires, loyer) : avec la recherche, ce sont vos seules dépenses.\n\n" +
                           "Si la trésorerie passe sous zéro, la banque vous accorde un découvert, avec des intérêts. " +
                           $"Mais après {GameConstants.BANKRUPTCY_MONTHS_IN_DEBT} mois d'affilée dans le rouge, c'est la faillite !"
                },
                new Page
                {
                    title = "À vous de jouer !", icon = "GO", color = UIFactory.Success,
                    body = "Pour bien démarrer : acceptez une offre <b>[Facile]</b>, concevez le coaster dans l'Atelier, " +
                           "puis lancez une recherche (la barre de maintien ventrale est un bon début).\n\n" +
                           $"Le temps démarre quand vous touchez <b>Lecture</b> en haut à droite : un mois dure {GameConstants.MONTH_SECONDS:0} secondes, <b>x2</b> et <b>x3</b> l'accélèrent. " +
                           "Il se met en pause tout seul sur les événements importants (réglable dans les Options). " +
                           "Vous pourrez revoir cette présentation depuis le Journal."
                }
            };
        }

        private void ShowPage(int i)
        {
            if (nameInput != null) companyName = nameInput.text;
            index = Mathf.Clamp(i, 0, pages.Length - 1);
            if (card != null) Destroy(card.gameObject);
            nameInput = null;

            Page page = pages[index];

            card = UIFactory.CreateCard(transform);
            card.anchorMin = new Vector2(0.06f, 0.1f);
            card.anchorMax = new Vector2(0.94f, 0.9f);
            card.offsetMin = card.offsetMax = Vector2.zero;
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 48, 40);
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.UpperCenter;

            // Bandeau de couleur
            RectTransform band = UIFactory.CreatePanel(card, "Band", page.color);
            UISprites.MakeRounded(band.GetComponent<Image>(), 6f);
            UIFactory.SetHeight(band, 12f);

            // Illustration
            RectTransform illus = UIFactory.CreateRow(card, 200f, 30f);
            var h = illus.GetComponent<HorizontalLayoutGroup>();
            h.childForceExpandWidth = false;
            h.childControlWidth = h.childControlHeight = true;
            h.childAlignment = TextAnchor.MiddleCenter;
            if (page.showPoints)
            {
                PointIcon(illus, AxisChart.AxisColor(ProductionAxis.Engineering), "3", "Ingénierie");
                PointIcon(illus, AxisChart.AxisColor(ProductionAxis.Theming), "2", "Décors");
                PointIcon(illus, AxisChart.AxisColor(ProductionAxis.Safety), "1", "Sécurité");
                PointIcon(illus, UIFactory.Defect, "!", "Bug");
            }
            else
            {
                Image circle = UIFactory.CreateCircle(illus, page.color, 190f);
                TextMeshProUGUI t = UIFactory.CreateText(circle.transform, page.icon, page.icon.Length > 3 ? 52f : 72f,
                                                         UIFactory.ContrastText(page.color), TextAlignmentOptions.Center, true);
                UIFactory.Stretch(t.rectTransform);
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }

            UIFactory.CreateText(card, page.title, 58f, page.color, TextAlignmentOptions.Center, true);
            UIFactory.CreateText(card, page.body, UIFactory.FONT_BODY, UIFactory.TextMain, TextAlignmentOptions.TopLeft);

            if (page.askCompanyName)
                nameInput = CreateInput(card, companyName);

            // Espace flexible : pousse la navigation en bas
            RectTransform spacer = UIFactory.CreateRect(card, "Flex");
            spacer.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // Points de pagination
            RectTransform dots = UIFactory.CreateRow(card, 20f, 14f);
            var dh = dots.GetComponent<HorizontalLayoutGroup>();
            dh.childForceExpandWidth = false;
            dh.childAlignment = TextAnchor.MiddleCenter;
            for (int d = 0; d < pages.Length; d++)
                UIFactory.CreateCircle(dots, d == index ? page.color : UIFactory.Disabled, d == index ? 20f : 14f);

            // Navigation
            RectTransform nav = UIFactory.CreateRow(card, 120f, 20f);
            bool last = index == pages.Length - 1;
            if (index > 0)
                UIFactory.CreateButton(nav, "Retour", () => ShowPage(index - 1), UIFactory.SurfaceAlt, 120f);
            else
                UIFactory.CreateButton(nav, "Passer", Close, UIFactory.SurfaceAlt, 120f);
            UIFactory.CreateButton(nav, last ? "C'est parti !" : "Suivant", () =>
            {
                if (last) Close(); else ShowPage(index + 1);
            }, last ? UIFactory.Success : page.color, 120f);
        }

        private static void PointIcon(Transform parent, Color color, string value, string label)
        {
            RectTransform col = UIFactory.CreateRect(parent, "Point");
            UIFactory.AddVertical(col.gameObject, 8f, new RectOffset(), fitHeight: false);
            col.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            col.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            UIFactory.SetWidth(col, 220f);

            Image c = UIFactory.CreateCircle(col, color, 130f);
            TextMeshProUGUI t = UIFactory.CreateText(c.transform, value, 54f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(t.rectTransform);
            UIFactory.CreateText(col, label, UIFactory.FONT_SMALL, color, TextAlignmentOptions.Center, true);
        }

        /// <summary>Champ de saisie TextMeshPro construit en code</summary>
        private static TMP_InputField CreateInput(Transform parent, string value)
        {
            RectTransform box = UIFactory.CreatePanel(parent, "NameInput", UIFactory.SurfaceAlt, raycast: true);
            UISprites.MakeRounded(box.GetComponent<Image>(), UIFactory.BUTTON_RADIUS);
            UIFactory.SetHeight(box, 110f);

            RectTransform area = UIFactory.CreateRect(box, "TextArea");
            UIFactory.Stretch(area, 28f, 28f, 10f, 10f);
            area.gameObject.AddComponent<RectMask2D>();

            TextMeshProUGUI placeholder = UIFactory.CreateText(area, GameManager.DEFAULT_COMPANY_NAME, UIFactory.FONT_BODY, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            UIFactory.Stretch(placeholder.rectTransform);
            placeholder.fontStyle = FontStyles.Italic;

            TextMeshProUGUI text = UIFactory.CreateText(area, "", UIFactory.FONT_BODY + 4f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            UIFactory.Stretch(text.rectTransform);
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;

            var input = box.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 24;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.text = value;
            return input;
        }

        private void Close()
        {
            if (nameInput != null) companyName = nameInput.text;
            GameManager.Instance.SetCompanyName(companyName);
            Destroy(gameObject);
            onClose?.Invoke();
        }
    }
}
