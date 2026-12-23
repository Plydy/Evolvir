using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Evolvir.ExpeditionText;

namespace Evolvir
{
    public enum ExpeditionPage { None, Title, Pause, Death, Lab, Board, Trade, Inventory, Journal, Map, Settings }

    public sealed partial class ExpeditionHud : MonoBehaviour
    {
        private static readonly Color Background = new(0.045f, 0.075f, 0.082f, 0.97f);
        private static readonly Color Panel = new(0.07f, 0.13f, 0.14f, 0.95f);
        private static readonly Color Teal = new(0.33f, 0.91f, 0.72f);
        private static readonly Color TextColor = new(0.89f, 0.96f, 0.92f);

        private ExpeditionSession session;
        private ExpeditionPage page;
        private ExpeditionPage settingsBack;
        private Font font;
        private RectTransform safe;
        private RectTransform modal;
        private RectTransform gameplay;
        private RectTransform touch;
        private RectTransform content;
        private RectTransform healthFill;
        private RectTransform staminaFill;
        private RectTransform dashButton;
        private RectTransform sprintButton;
        private GenomeDefinition recipe;
        private ContractDefinition selectedContract;
        private float previousMax;
        private Text objective;
        private Text location;
        private Text enemy;
        private Text hint;
        private Text notice;
        private Text ability;
        private Rect safeRect;
        private bool forceTouch;
        private bool touchVisible;

        public ExpeditionPage Page => page;
        public bool ModalOpen => page != ExpeditionPage.None;
        public bool HasCheckpoint { get; set; }

        public void Initialize(ExpeditionSession game, bool checkpoint)
        {
            session = game;
            HasCheckpoint = checkpoint;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Expedition Interface", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.55f;

            safe = Rect(root.transform, "Safe area");
            gameplay = Rect(safe, "Field HUD");
            Stretch(gameplay);
            BuildGameplay();
            modal = Rect(safe, "Modal");
            Stretch(modal);
            var shade = modal.gameObject.AddComponent<Image>();
            shade.color = new Color(0.015f, 0.035f, 0.045f, 0.88f);
            Open(ExpeditionPage.Title);
        }

        private void BuildGameplay()
        {
            touch = Rect(gameplay, "Touch controls");
            Stretch(touch);

            RectTransform cameraPad = Box(touch, "Swipe to orbit", new Color(0, 0, 0, 0.001f));
            cameraPad.anchorMin = new Vector2(0.43f, 0.18f);
            cameraPad.anchorMax = new Vector2(1f, 0.81f);
            cameraPad.offsetMin = Vector2.zero;
            cameraPad.offsetMax = Vector2.zero;
            cameraPad.GetComponent<Image>().raycastTarget = true;
            cameraPad.gameObject.AddComponent<ExpeditionTouch>().input = session.input;

            var joystick = Box(touch, "Move joystick", new Color(0.08f, 0.23f, 0.22f, 0.82f));
            Place(joystick, 0, 0, 110, 110, 146, 146);
            joystick.GetComponent<Image>().raycastTarget = true;
            var thumb = Box(joystick, "Thumb", Teal);
            Place(thumb, 0.5f, 0.5f, 0, 0, 55, 55);
            var drag = joystick.gameObject.AddComponent<ExpeditionTouch>();
            drag.input = session.input;
            drag.thumb = thumb;

            Place(Button(touch, "Strike", () => session.Attack()), 1, 0, -83, 100, 134, 58);
            dashButton = Button(touch, "Dash", session.input.RequestDash);
            Place(dashButton, 1, 0, -220, 100, 112, 58);
            sprintButton = Box(touch, "Sprint", Panel);
            sprintButton.GetComponent<Image>().raycastTarget = true;
            Stretch(Label(sprintButton, "Hold sprint", 18, TextAnchor.MiddleCenter).rectTransform);
            sprintButton.gameObject.AddComponent<ExpeditionSprintButton>().input = session.input;
            Place(sprintButton, 1, 0, -337, 100, 108, 58);
            Place(Button(touch, "Interact", () => session.Interact()), 1, 0, -83, 164, 134, 54);
            Place(Button(touch, "Patch", () => session.UsePatch()), 1, 0, -220, 164, 112, 54);
            Place(Button(touch, "Spit", () => session.UseAbility(MutationAbility.Spit)), 1, 0, -83, 227, 134, 49);
            Place(Button(touch, "Surge", () => session.UseAbility(MutationAbility.Surge)), 1, 0, -220, 227, 112, 49);
            Place(Button(touch, "Scan", () => session.UseAbility(MutationAbility.Scan)), 1, 0, -340, 227, 112, 49);

            FieldPanel();
        }

        private void LateUpdate()
        {
            var currentSafe = Screen.safeArea;
            if (currentSafe != safeRect && Screen.width > 0 && Screen.height > 0)
            {
                safeRect = currentSafe;
                var dimensions = new Vector2(Screen.width, Screen.height);
                safe.anchorMin = currentSafe.min / dimensions;
                safe.anchorMax = currentSafe.max / dimensions;
                safe.offsetMin = safe.offsetMax = Vector2.zero;
            }

            if (page == ExpeditionPage.Title) FitTitle();
            if (page != ExpeditionPage.None || session.Progress == null)
                return;

            touchVisible = forceTouch || Application.isMobilePlatform || Touchscreen.current != null;
            touch.gameObject.SetActive(touchVisible);
            Fill(healthFill, session.Health.CurrentHealth / session.Health.MaxHealth);
            bool traversal = session.Progress.HasTraversal;
            dashButton.gameObject.SetActive(traversal);
            sprintButton.gameObject.SetActive(traversal);
            Fill(staminaFill, session.Stamina / PlayerStamina.Maximum);
            int hp = Mathf.CeilToInt(session.Health.CurrentHealth);
            if (previousHealth != hp || previousMax != session.Health.MaxHealth)
            {
                previousHealth = hp;
                previousMax = session.Health.MaxHealth;
                hpCount.text = (Language == "pl" ? "PZ  " : "HP  ") + hp + " / " + previousMax;
            }
            if (previousCells != session.Progress.State.cells)
            {
                previousCells = session.Progress.State.cells;
                cellCount.text = (Language == "pl" ? "Komórki  " : "Cells  ") + previousCells;
            }
            UpdateMission(Tr(session.Region?.displayName ?? "The Wasteland"), TrackedObjective());
            var focus = session.FocusEnemy;
            enemy.text = focus == null ? "" : $"{Tr(focus.Definition.displayName)}   {Mathf.CeilToInt(focus.HealthFraction * 100)}%";
            string action = session.InteractionLabel;
            hint.text = action.Length == 0 ? "" : (touchVisible ? Tr("Interact  •  ") : "E  •  ") + action;
            notice.text = Time.unscaledTime < session.NoticeEnds ? session.Notice : "";
            enemyPlate.gameObject.SetActive(focus != null);
            noticePlate.gameObject.SetActive(notice.text.Length > 0);
            hintPlate.gameObject.SetActive(action.Length > 0);
            commandPlate.gameObject.SetActive(!touchVisible);
            hintPlate.anchoredPosition = new Vector2(0, touchVisible ? 278 : 90);
            string movement = traversal ? Tr("   Space Dash   Shift Sprint") : "";
            ability.text = touchVisible ? "" : Fmt($"F Strike   E Interact{movement}   H Patch   Q / 1–3 {session.AbilityLabel}");
        }

        private string TrackedObjective()
        {
            string tutorial = session.StoryObjective;
            if (tutorial.Length != 0)
                return tutorial;

            var progress = session.Progress;
            var contract = progress.TrackedContract;
            if (contract == null)
                return "";

            var entry = progress.Entry(contract);
            if (entry.count >= contract.required)
                return Tr(contract.displayName) + "\n" + Tr("Return to a guild board for the reward.");

            string step = contract.objective == ContractObjective.Deliver
                ? Tr(progress.State.courierCrates == 0 ? "Seal the cargo with the trader in Azyl." : "Deliver the cargo to the Foundry.")
                : Tr(contract.objectiveText);
            return Tr(contract.displayName) + "\n" + step + $"  {entry.count}/{contract.required}";
        }

        public void TogglePause()
        {
            if (page is ExpeditionPage.Title or ExpeditionPage.Death)
                return;
            if (page == ExpeditionPage.Inventory && selectedMutation != null)
            {
                DismissGenomePopup();
                return;
            }
            if (page == ExpeditionPage.None) Open(ExpeditionPage.Pause);
            else Close();
        }

        public void Close() => Open(page == ExpeditionPage.Settings ? settingsBack : ExpeditionPage.None);

        public void Open(ExpeditionPage next)
        {
            if (page != next)
            {
                recipe = null;
                selectedContract = null;
                selectedGenome = null;
                selectedMutation = null;
            }
            page = next;
            bool isModal = next != ExpeditionPage.None;
            gameplay.gameObject.SetActive(!isModal);
            modal.gameObject.SetActive(isModal);
            Time.timeScale = isModal ? 0f : 1f;
            if (isModal)
                Render();
        }

        private void Render()
        {
            for (int index = modal.childCount - 1; index >= 0; index--)
            {
                GameObject child = modal.GetChild(index).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            if (page == ExpeditionPage.Title)
            {
                Title();
                return;
            }

            string title = page switch
            {
                ExpeditionPage.Death => "Biomasa has fallen",
                ExpeditionPage.Lab => "Genetic laboratory",
                ExpeditionPage.Board => "Contract board",
                ExpeditionPage.Trade => "Field supply exchange",
                ExpeditionPage.Inventory => "Field inventory",
                ExpeditionPage.Journal => "Expedition journal",
                ExpeditionPage.Map => "Wasteland map",
                ExpeditionPage.Settings => "Settings",
                _ => "Expedition paused"
            };

            var window = Box(modal, title, Background);
            bool preview = page is ExpeditionPage.Lab or ExpeditionPage.Inventory;
            window.anchorMin = new Vector2(preview ? 0.07f : 0.18f, 0.09f);
            window.anchorMax = new Vector2(preview ? 0.93f : 0.82f, 0.91f);
            window.offsetMin = window.offsetMax = Vector2.zero;
            Frame(window);
            var heading = Type(window, title, 26, TextColor);
            Place(heading.rectTransform, 0, 1, 275, -33, 438, 51);
            if (page is not (ExpeditionPage.Title or ExpeditionPage.Death))
                Place(Button(window, "Close", Close), 1, 1, -65, -36, 98, 42);

            var viewport = Rect(window, "Viewport");
            viewport.anchorMin = new Vector2(0, 0);
            viewport.anchorMax = new Vector2(preview ? 0.60f : 1f, 1);
            viewport.offsetMin = new Vector2(23, 22);
            viewport.offsetMax = new Vector2(-23, -75);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scrollSurface = viewport.gameObject.AddComponent<Image>();
            scrollSurface.color = new Color(0, 0, 0, 0.01f);
            content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 9f;
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;

            switch (page)
            {
                case ExpeditionPage.Pause: Pause(); break;
                case ExpeditionPage.Death:
                    Paragraph("Recover at the last checkpoint. Unsaved progress will be lost.");
                    Row("Recover", "", session.Respawn);
                    break;
                case ExpeditionPage.Lab: Lab(); break;
                case ExpeditionPage.Board: Contracts(true); break;
                case ExpeditionPage.Trade: Trade(); break;
                case ExpeditionPage.Inventory: Inventory(); break;
                case ExpeditionPage.Journal:
                    string tutorial = session.StoryObjective;
                    if (tutorial.Length > 0) Paragraph(tutorial);
                    Contracts(false);
                    break;
                case ExpeditionPage.Map: Map(); break;
                case ExpeditionPage.Settings: Settings(); break;
            }

            if (preview)
                RenderPreview(window, page == ExpeditionPage.Lab ? recipe?.mutations.FirstOrDefault() : null);
            if (page == ExpeditionPage.Inventory && selectedMutation != null)
                RenderGenomePopup(window);

            if (Time.unscaledTime < session.NoticeEnds && session.Notice != null)
                Paragraph(session.Notice);
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
        }

        private void Pause()
        {
            Row("Resume", "", Close);
            Row("Save progress", "", () => { session.Save(); Render(); });
            Row("Settings", "", OpenSettings);
            Row("Touch controls", forceTouch ? "Preview enabled" : "Show a desktop preview",
                () => { forceTouch = !forceTouch; Render(); });
            Row("Return to title", "", () => Open(ExpeditionPage.Title));
        }

        private void OpenSettings()
        {
            settingsBack = page;
            Open(ExpeditionPage.Settings);
        }

        private void ApplyLanguage(string language)
        {
            SetLanguage(language);
            session.ApplyWorldLanguage();
            gameplay.gameObject.SetActive(false);
            Destroy(gameplay.gameObject);
            gameplay = Rect(safe, "Field HUD");
            gameplay.SetAsFirstSibling();
            Stretch(gameplay);
            BuildGameplay();
            gameplay.gameObject.SetActive(false);
            Render();
        }

        private void Lab()
        {
            Paragraph(Fmt($"Adaptive cells {session.Progress.State.cells}  •  Select a recipe to preview the mutation."));
            var progress = session.Progress;
            if (recipe == null)
            {
                foreach (var genome in progress.Recipes)
                {
                    string state = progress.CraftBlock(genome) ?? "Ready to craft";
                    Row(genome.displayName, $"{Tr(genome.rarity.ToString())}  •  {Tr(state)}", () => { recipe = genome; Render(); });
                }
                return;
            }

            var selected = recipe;
            Row("Back to recipes", "", () => { recipe = null; Render(); });
            Paragraph(selected.displayName);
            Paragraph(selected.origin);
            foreach (var mutation in selected.mutations)
                Paragraph(Fmt($"{Tr(mutation.displayName)}  •  {Tr(mutation.slot.ToString())}  •  {Tr(mutation.description)}"));
            Paragraph(Fmt($"{progress.ComponentName(selected.FragmentId)} {progress.ComponentCount(selected.FragmentId)}/{selected.fragments}"));
            Paragraph(Fmt($"Binding tissue {progress.ComponentCount(ExpeditionProgress.BindingTissue)}/{selected.bindingTissue}"));
            if (selected.craftCells > 0) Paragraph(Fmt($"Adaptive cells {progress.State.cells}/{selected.craftCells}"));
            string blocked = progress.CraftBlock(selected);
            Row("Craft genome", blocked ?? "Uses the listed materials", blocked == null ?
                () => { session.Craft(selected); Render(); } : null);
            if (progress.State.genomes.Contains(selected.id))
                Row("Open inventory", "", () => Open(ExpeditionPage.Inventory));
        }

        private void Contracts(bool board)
        {
            var progress = session.Progress;
            if (selectedContract != null)
            {
                ContractDetails(board, selectedContract);
                return;
            }

            if (board)
            {
                var guild = Type(content,Language=="pl" ? "GILDIA   /   ZLECENIA" : "GUILD   /   CONTRACTS",16,Amber);
                guild.gameObject.AddComponent<LayoutElement>().minHeight=24;
            }
            Paragraph(Points(progress.Development));
            if (!board && !progress.Contracts.Any(item => progress.Entry(item) is { claimed: false }))
                Paragraph("No active contracts");
            foreach (var contract in progress.Contracts)
            {
                var entry = progress.Entry(contract);
                if (!board && (entry == null || entry.claimed))
                    continue;
                string status = entry == null ? progress.AcceptanceBlock(contract) ?? "Available" :
                    entry.claimed ? contract.repeatable ? "Completed • repeatable" : "Completed" :
                    Fmt($"In progress {entry.count}/{contract.required}");
                if (progress.TrackedContract == contract) status += "  •  " + Tr("Tracked");
                Row(contract.displayName, $"{Tr(ContractDefinition.FactionName(contract.faction))}  •  {Tr(status)}", () =>
                {
                    selectedContract = contract;
                    if (board) session.InspectContract(contract);
                    Render();
                });
            }
        }

        private void ContractDetails(bool board, ContractDefinition contract)
        {
            var progress = session.Progress;
            var entry = progress.Entry(contract);
            string guild = ContractDefinition.FactionName(contract.faction);
            Row("Back to contracts", "", () => { selectedContract = null; Render(); });
            Paragraph(contract.displayName);
            Paragraph(contract.description);
            Paragraph(Fmt($"Objective  •  {contract.objectiveText}"));
            Paragraph(Fmt($"Development required  •  {Points(contract.minimumDevelopment)}"));
            Paragraph(Fmt($"Your development  •  {Points(progress.Development)}"));
            Paragraph(Fmt($"Reward  •  {contract.rewardCells} adaptive cells"));
            if (contract.rewardGenome != null)
                Paragraph(Fmt($"Materials  •  {progress.ComponentName(contract.rewardGenome.FragmentId)} and binding tissue"));
            Paragraph(Fmt($"Guild reputation  •  {guild} +{contract.rewardReputation} (current {progress.Reputation(contract.faction)})"));
            if (contract.minimumReputation > 0) Paragraph(Fmt($"Minimum reputation  •  {contract.minimumReputation}"));
            if (entry != null) Paragraph(Fmt($"Progress  •  {entry.count}/{contract.required}"));
            if (entry is { claimed: false })
                Row(progress.TrackedContract == contract ? "Stop tracking" : "Track contract", "",
                    () => { session.ToggleContractTracking(contract); Render(); });
            if (!board)
                return;
            if (entry is { claimed: false })
            {
                bool ready = entry.count >= contract.required;
                Row("Claim reward", ready ? "" : "Complete the objective first",
                    ready ? () => { session.Claim(contract); Render(); } : null);
                return;
            }
            string blocked = progress.AcceptanceBlock(contract);
            Row("Accept contract", blocked ?? "", blocked == null ? () => { session.Accept(contract); Render(); } : null);
        }

        private void Trade()
        {
            var save = session.Progress.State;
            int price = session.Progress.Reputation(Faction.Collectors) >= 2 ? 3 : 5;
            Paragraph(Fmt($"Cells {save.cells}  •  Biomass {save.biomass}  •  Tissue patches {save.patches}"));
            Row("Buy a tissue patch", Fmt($"{price} cells"), () => { session.Trade(0); Render(); });
            Row("Sell biomass", "Receive 3 cells", () => { session.Trade(1); Render(); });
            Row("Seal courier cargo", "2 biomass. Requires an active courier contract.", () => { session.Trade(2); Render(); });
        }

        private void Map()
        {
            var map = Box(content, "Map", Panel);
            map.gameObject.AddComponent<LayoutElement>().preferredHeight = 320;
            FieldRegion bounds = session.regions[0];
            Vector2 Project(Vector3 point) => new(
                Mathf.InverseLerp(bounds.transform.position.x - bounds.size.x * 0.5f,
                    bounds.transform.position.x + bounds.size.x * 0.5f, point.x),
                Mathf.InverseLerp(bounds.transform.position.z - bounds.size.y * 0.5f,
                    bounds.transform.position.z + bounds.size.y * 0.5f, point.z));
            foreach (var region in session.regions)
            {
                Vector3 extent = new Vector3(region.size.x, 0, region.size.y) * 0.5f;
                bool seen = session.Progress.State.discovered.Contains(region.id);
                var sector = Box(map, region.displayName, seen ? region.mapColor : new Color(0.11f, 0.17f, 0.18f));
                sector.anchorMin = Project(region.transform.position - extent);
                sector.anchorMax = Project(region.transform.position + extent);
                sector.offsetMin = Vector2.one;
                sector.offsetMax = -Vector2.one;
            }
            foreach (var site in session.sites)
            {
                if (site.kind != SiteKind.Exit || session.Progress.State.stage < site.minimumStage)
                    continue;
                Pin(map, Project(site.transform.position), "▲", Teal);
                Paragraph(Fmt($"Exit  •  {site.displayName}"));
            }
            if (session.Scanning)
                foreach (var enemy in session.enemies)
                    if (enemy.IsAlive)
                        Pin(map, Project(enemy.transform.position), "•", new Color(1f, 0.4f, 0.4f));
            Pin(map, Project(session.PlayerPosition), "◆", Color.white);
            Paragraph("North is up  •  ◆ Biomasa  •  ▲ Zone exit");
        }

        private void Pin(RectTransform parent, Vector2 anchor, string symbol, Color color)
        {
            var marker = Label(parent, symbol, 22, TextAnchor.MiddleCenter);
            marker.color = color;
            Place(marker.rectTransform, anchor.x, anchor.y, 0, 0, 30, 30);
        }

        private void Paragraph(string value)
        {
            Text label = Label(content, value, 18, TextAnchor.MiddleLeft);
            label.gameObject.AddComponent<LayoutElement>().minHeight = 39;
        }

        private void Row(string title, string detail, Action action)
        {
            RectTransform row = action == null ? Box(content, title, Panel) : Button(content, title, action, false);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = detail.Length == 0 ? 53 : 74;
            Color accent = page == ExpeditionPage.Board ? Amber : Teal;
            Edge(row,action == null ? Rule : accent,3);
            if (action != null)
            {
                var arrow = Type(row, ">", 22, accent, TextAnchor.MiddleCenter);
                Place(arrow.rectTransform, 1, .5f, -23, 0, 33, 32);
            }
            var caption = Type(row, title, 20, TextColor);
            Stretch(caption.rectTransform);
            caption.rectTransform.offsetMin = new Vector2(14, detail.Length == 0 ? 0 : 27);
            caption.rectTransform.offsetMax = new Vector2(-40, 0);
            if (detail.Length == 0)
                return;

            var summary = Label(row, detail, 16, TextAnchor.MiddleLeft);
            summary.rectTransform.anchorMin = Vector2.zero;
            summary.rectTransform.anchorMax = new Vector2(1, 0);
            summary.rectTransform.offsetMin = new Vector2(14, 2);
            summary.rectTransform.offsetMax = new Vector2(-41, 36);
            summary.color = Muted;
        }

        private RectTransform Button(Transform parent, string value, Action action, bool addLabel = true)
        {
            var rect = Box(parent, value, Panel);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(.86f,.91f,.92f);
            colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(.82f,1f,.88f);
            colors.pressedColor = new Color(0.29f, 0.7f, 0.55f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                session.PlayCue(Cue.Confirm);
                action();
            });
            if (addLabel) Stretch(Label(rect, value, 18, TextAnchor.MiddleCenter).rectTransform);
            return rect;
        }

        private Text Label(Transform parent, string value, int size, TextAnchor alignment)
        {
            var rect = Rect(parent, "Label");
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.text = Tr(value).Replace((char)7, (char)183);
            label.color = TextColor;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.05f, 0.06f, 0.86f);
            outline.effectDistance = new Vector2(1, -1);
            return label;
        }

        private static RectTransform Box(Transform parent, string name, Color color)
        {
            var rect = Rect(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Fill(RectTransform rect, float fraction)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float ax, float ay, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(ax, ay);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }
    }
}
