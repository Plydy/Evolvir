using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Evolvir.ExpeditionText;

namespace Evolvir
{
    public sealed partial class ExpeditionHud
    {
        private GenomeDefinition selectedGenome;
        private MutationDefinition selectedMutation;

        private void Inventory()
        {
            var progress = session.Progress;
            var save = progress.State;
            Paragraph(Points(progress.Development));
            Paragraph(Fmt($"Adaptive cells {save.cells}  •  Biomass {save.biomass}  •  Patches {save.patches}  •  Cargo {save.courierCrates}"));

            Paragraph("Genomes");
            var genomes = progress.OwnedGenomes.SelectMany(genome =>
                genome.mutations.Select(mutation => (Genome: genome, Mutation: mutation))).ToArray();
            if (genomes.Length == 0)
                Paragraph("No genomes");
            for (int start = 0; start < genomes.Length; start += 3)
            {
                var row = Rect(content, "Genome grid row");
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 114;
                var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 8;
                layout.childControlHeight = layout.childControlWidth = true;
                layout.childForceExpandHeight = layout.childForceExpandWidth = true;
                for (int column = 0; column < 3; column++)
                {
                    int index = start + column;
                    if (index >= genomes.Length)
                    {
                        Rect(row, "Empty grid cell");
                        continue;
                    }
                    var item = genomes[index];
                    var cell = Button(row, item.Genome.id + "-" + item.Mutation.id, () =>
                    {
                        selectedGenome = item.Genome;
                        selectedMutation = item.Mutation;
                        Render();
                    }, false);
                    bool equipped = save.installed.Contains(item.Mutation.id);
                    cell.GetComponent<Image>().color = equipped ? new Color(0.11f, 0.27f, 0.24f) : Panel;
                    PreviewImage(cell, item.Mutation, true);
                }
            }

            Paragraph("Genome components");
            if (save.components.Count == 0)
                Paragraph("No genome components");
            foreach (var part in save.components)
                Paragraph($"{progress.ComponentName(part.id)} × {part.count}");
        }

        private void RenderGenomePopup(RectTransform window)
        {
            var genome = selectedGenome;
            var mutation = selectedMutation;
            var progress = session.Progress;
            var equipped = progress.Installed.FirstOrDefault(item => item.slot == mutation.slot);
            bool installed = equipped == mutation;
            string blocked = installed ? null : progress.InstallBlock(mutation);
            bool permanent = mutation.id == ExpeditionProgress.MovementMutationId;

            var shade = Box(window, "Genome popup overlay", new Color(0.015f, 0.03f, 0.03f, 0.78f));
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = new Vector2(0.6f, 1);
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            shade.GetComponent<Image>().raycastTarget = true;
            var popup = Box(shade, "Genome popup", Panel);
            popup.anchorMin = new Vector2(0.045f, 0.09f);
            popup.anchorMax = new Vector2(0.955f, 0.86f);
            popup.offsetMin = popup.offsetMax = Vector2.zero;
            var layout = popup.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 12, 12);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 5;

            var previousContent = content;
            content = popup;
            Paragraph($"{Tr(genome.displayName)}  •  {Tr(mutation.displayName)}");
            Paragraph(Fmt($"Slot: {mutation.slot}"));
            Paragraph(mutation.description);
            var bonuses = MutationBonuses(mutation);
            if (bonuses.Count > 0) Paragraph(string.Join("  ·  ", bonuses));
            if (equipped != null && !installed)
                Paragraph(Fmt($"Currently equipped: {equipped.displayName}"));
            if (blocked != null) Paragraph(blocked);
            if (permanent)
                Paragraph("Permanent");
            else if (blocked == null)
            {
                string action = installed ? "Remove" : equipped == null ? "Equip" : "Replace";
                Row(action, "", () =>
                {
                    if (session.Install(mutation, installed))
                    {
                        selectedGenome = null;
                        selectedMutation = null;
                    }
                    Render();
                });
            }
            Row("Close", "", DismissGenomePopup);
            content = previousContent;
        }

        private void DismissGenomePopup()
        {
            selectedGenome = null;
            selectedMutation = null;
            Render();
        }

        private static List<string> MutationBonuses(MutationDefinition mutation)
        {
            var values = new List<string>();
            string Signed(float value) => value.ToString("+0.##;-0.##");
            string Percent(float value) => Signed(value * 100) + "%";
            if (mutation.health != 0) values.Add(Fmt($"{Signed(mutation.health)} health"));
            if (mutation.melee != 0) values.Add(Fmt($"{Signed(mutation.melee)} melee damage"));
            if (mutation.defense != 0) values.Add(Fmt($"{Percent(mutation.defense)} defense"));
            if (mutation.movement != 0) values.Add(Fmt($"{Percent(mutation.movement)} movement"));
            if (mutation.regeneration != 0) values.Add(Fmt($"{Signed(mutation.regeneration)} health/s"));
            if (mutation.toxinResistance != 0) values.Add(Fmt($"{Percent(mutation.toxinResistance)} toxin resistance"));
            if (mutation.radiationResistance != 0) values.Add(Fmt($"{Percent(mutation.radiationResistance)} radiation resistance"));
            if (mutation.development.strength != 0) values.Add(Fmt($"{Signed(mutation.development.strength)} strength"));
            if (mutation.development.mobility != 0) values.Add(Fmt($"{Signed(mutation.development.mobility)} mobility"));
            if (mutation.development.utility != 0) values.Add(Fmt($"{Signed(mutation.development.utility)} utility"));
            return values;
        }

        private void RenderPreview(RectTransform window, MutationDefinition candidate)
        {
            bool inventory = page == ExpeditionPage.Inventory;
            var studio = Box(window, "Biomasa preview", Panel);
            studio.anchorMin = new Vector2(0.60f, 0);
            studio.anchorMax = Vector2.one;
            studio.offsetMin = new Vector2(0, 22);
            studio.offsetMax = new Vector2(-23, -75);

            string title = inventory ? "Biomasa" : candidate?.displayName ?? "Select a recipe to preview its mutation.";
            var caption = Label(studio, title, candidate == null && !inventory ? 18 : 22, TextAnchor.MiddleCenter);
            caption.rectTransform.anchorMin = new Vector2(0.03f, inventory || candidate != null ? 0.87f : 0.43f);
            caption.rectTransform.anchorMax = new Vector2(0.97f, inventory || candidate != null ? 1 : 0.57f);
            caption.rectTransform.offsetMin = caption.rectTransform.offsetMax = Vector2.zero;

            if (!inventory && candidate == null)
                return;

            var frame = Rect(studio, "Preview frame");
            frame.anchorMin = new Vector2(0.05f, inventory ? 0.45f : 0.04f);
            frame.anchorMax = new Vector2(0.95f, 0.87f);
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            PreviewImage(frame, candidate, false);

            if (inventory)
                RenderSlots(studio);
        }

        private void PreviewImage(RectTransform frame, MutationDefinition mutation, bool still)
        {
            var view = Rect(frame, still ? "Genome thumbnail" : "3D model");
            Stretch(view);
            var aspect = view.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            view.gameObject.AddComponent<RawImage>().raycastTarget = false;
            view.gameObject.AddComponent<BiomasaPreview>().Show(session, mutation, still);
        }

        private void RenderSlots(RectTransform studio)
        {
            var label = Label(studio, "Mutation slots", 18, TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = new Vector2(0, 0.37f);
            label.rectTransform.anchorMax = new Vector2(1, 0.45f);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            var equipped = session.Progress.Installed.ToDictionary(item => item.slot);
            foreach (MutationSlot slot in Enum.GetValues(typeof(MutationSlot)))
            {
                int index = (int)slot;
                float left = index % 2 == 0 ? 0.03f : 0.51f;
                float bottom = 0.025f + (3 - index / 2) * 0.084f;
                bool selected = selectedMutation != null && selectedMutation.slot == slot;
                var cell = Box(studio, slot.ToString(), selected ? new Color(0.19f, 0.40f, 0.33f) : Background);
                cell.anchorMin = new Vector2(left, bottom);
                cell.anchorMax = new Vector2(left + 0.46f, bottom + 0.078f);
                cell.offsetMin = cell.offsetMax = Vector2.zero;
                string value = equipped.TryGetValue(slot, out var mutation) ? Tr(mutation.displayName) : Tr("Empty");
                var caption = Label(cell, Tr(slot.ToString()) + "\n" + value, 13, TextAnchor.MiddleCenter);
                caption.verticalOverflow = VerticalWrapMode.Truncate;
                Stretch(caption.rectTransform);
            }
        }
    }
}
