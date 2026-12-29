using System;
using UnityEngine;
using UnityEngine.UI;
using Symbol = Evolvir.TouchGlyph.Symbol;

namespace Evolvir
{
    public sealed partial class ExpeditionHud
    {
        private RectTransform desktopShortcuts;
        private Button attackTouch, dashTouch, interactTouch, patchTouch;
        private RectTransform sprintTouch;
        private readonly Button[] mutationTouch = new Button[4];

        private static TouchGlyph Glyph(RectTransform rect, Symbol symbol, Color tint)
        {
            var glyph = rect.gameObject.AddComponent<TouchGlyph>();
            glyph.symbol = symbol;
            glyph.accent = tint;
            glyph.raycastTarget = symbol != Symbol.Thumb;
            return glyph;
        }

        private void BuildTouchControls()
        {
            var stick = Rect(touch, "Move joystick");
            Place(stick,0,0,115,112,162,162);
            Glyph(stick,Symbol.Stick,Teal);
            var thumb = Rect(stick,"Thumb");
            Place(thumb,.5f,.5f,0,0,62,62);
            Glyph(thumb,Symbol.Thumb,Teal);
            var drag = stick.gameObject.AddComponent<ExpeditionTouch>();
            drag.input = session.input;
            drag.thumb = thumb;

            Button Icon(Symbol symbol, float x, float y, float size, Color tint, Action action, bool top=false)
            {
                var rect = Rect(touch,symbol.ToString());
                Place(rect,1,top ? 1 : 0,-x,top ? -y : y,size,size);
                var graphic = Glyph(rect,symbol,tint);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = graphic;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                var colors = button.colors;
                colors.pressedColor = new Color(.52f,.76f,.7f);
                colors.disabledColor = new Color(.62f,.65f,.67f,.55f);
                colors.fadeDuration = .06f;
                button.colors = colors;
                button.onClick.AddListener(() => { session.PlayCue(Cue.Confirm); action(); });
                return button;
            }

            attackTouch = Icon(Symbol.Strike,86,87,122,Amber,()=>session.Attack());
            interactTouch = Icon(Symbol.Interact,70,202,86,Teal,()=>session.Interact());
            patchTouch = Icon(Symbol.Patch,65,298,78,new Color(1,.42f,.48f),()=>session.UsePatch());
            dashTouch = Icon(Symbol.Dash,206,70,94,Teal,session.input.RequestDash);
            sprintTouch = Rect(touch,"Sprint");
            Place(sprintTouch,1,0,-309,66,86,86);
            Glyph(sprintTouch,Symbol.Sprint,Teal);
            sprintTouch.gameObject.AddComponent<ExpeditionSprintButton>().input = session.input;

            void Ability(MutationAbility ability, Symbol symbol, int x, int y, Color tint)
            {
                mutationTouch[(int)ability] = Icon(symbol,x,y,86,tint,()=>session.UseAbility(ability));
            }
            Ability(MutationAbility.Spit,Symbol.Spit,176,182,new Color(.72f,1,.4f));
            Ability(MutationAbility.Surge,Symbol.Surge,274,173,Amber);
            Ability(MutationAbility.Scan,Symbol.Scan,372,160,new Color(.38f,.85f,1));

            Icon(Symbol.Pack,239,49,60,Teal,()=>Open(ExpeditionPage.Inventory),true);
            Icon(Symbol.Map,175,49,60,Teal,()=>Open(ExpeditionPage.Map),true);
            Icon(Symbol.Journal,111,49,60,Teal,()=>Open(ExpeditionPage.Journal),true);
            Icon(Symbol.Pause,47,49,60,TextColor,()=>Open(ExpeditionPage.Pause),true);
        }

        private void RefreshTouchControls(bool traversal, bool canInteract)
        {
            desktopShortcuts.gameObject.SetActive(!touchVisible);
            if (!touchVisible) return;
            attackTouch.interactable = session.AttackReady;
            dashTouch.gameObject.SetActive(traversal);
            dashTouch.interactable = session.DashReady;
            sprintTouch.gameObject.SetActive(traversal);
            interactTouch.gameObject.SetActive(canInteract);
            patchTouch.gameObject.SetActive(session.CanUsePatch);
            for (int i=1; i<mutationTouch.Length; i++)
            {
                var ability = (MutationAbility)i;
                var button = mutationTouch[i];
                bool installed = session.Progress.HasAbility(ability);
                button.gameObject.SetActive(installed);
                if (installed) button.interactable = session.Stamina >= ExpeditionSession.AbilityCost(ability);
            }
        }
    }
}

