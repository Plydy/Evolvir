using System;
using UnityEngine;
using UnityEngine.UI;
using static Evolvir.ExpeditionText;

namespace Evolvir
{
    public sealed partial class ExpeditionHud
    {
        internal static readonly Color Ink=new(.029f,.065f,.079f);
        static readonly Color Amber=new(1f,.694f,.348f);
        static readonly Color Muted=new(.54f,.69f,.68f);
        static readonly Color Rule=new(.16f,.31f,.313f);
        RectTransform titleStage,noticePlate,hintPlate,enemyPlate,commandPlate;
        Text hpCount,cellCount;
        int previousHealth=-1,previousCells=-1;

        static void Line(Transform parent,Color tint,float ax,float ay,float x,float y,float w,float h)
        {
            Place(Box(parent,"Trim",tint),ax,ay,x,y,w,h);
        }

        Text Type(Transform parent,string value,int size,Color tint,TextAnchor alignment=TextAnchor.MiddleLeft)
        {
            var text=Label(parent,value,size,alignment);
            text.color=tint;
            text.fontStyle=FontStyle.Bold;
            text.GetComponent<Outline>().enabled=false;
            return text;
        }

        static void Edge(Transform parent,Color color,float width)
        {
            var edge=Box(parent,"Edge",color);
            edge.anchorMin=Vector2.zero; edge.anchorMax=Vector2.up;
            edge.offsetMin=Vector2.zero; edge.offsetMax=new(width,0);
        }

        void Emblem(Transform parent,float x,float y,float size,Color tint,bool wordmark=false,bool spin=false)
        {
            var rect=Rect(parent,"Biomasa scan");
            Place(rect,.5f,.5f,x,y,size,wordmark?size*.182f:size);
            var art=rect.gameObject.AddComponent<ExpeditionDial>();
            art.wordmark=wordmark;
            art.rotating=spin;
            art.color=tint;
            art.raycastTarget=false;
        }

        void FitTitle()
        {
            if(!titleStage) return;
            Vector2 s=safe.rect.size;
            titleStage.localScale=Vector3.one*Mathf.Min(s.x/1230f,s.y/681f);
        }

        void Title()
        {
            bool pl=Language=="pl";
            var background=Box(modal,"Incubator",Ink);
            Stretch(background);
            titleStage=Rect(background,"Title composition");
            Place(titleStage,.5f,.5f,0,0,1240,680);
            FitTitle();
            void Caption(string value,float x,float y,int size,Color color,float width=510)
            {
                var field=Type(titleStage,value,size,color);
                Place(field.rectTransform,0,.5f,x+width/2,y,width,36);
            }
            Line(titleStage,Rule,.5f,.5f,0,281,1110,2);
            Line(titleStage,Rule,.5f,.5f,0,-278,1110,2);
            for(int i=0;i<5;i++)
                Line(titleStage,i==0?Amber:Teal,0,.5f,70+i*11,303,6,14);
            Caption(pl?"ARCHIWUM  GENOMU":"GENOME  ARCHIVE",136,303,15,Muted);
            Caption("B M  /  0 1",1079,303,16,Teal,110);
            Emblem(titleStage,-327,159,454,TextColor,true);
            Caption(pl?"STREFA ODPADÓW":"WASTE BASIN",69,78,17,Amber);
            var description=Label(titleStage,"Wake in the waste basin. Find a way into Azyl.",21,TextAnchor.MiddleLeft);
            description.color=Muted;
            Place(description.rectTransform,0,.5f,304,33,470,56);
            int index=0;
            void Entry(string text,Action action)
            {
                bool main=index==0;
                var row=Button(titleStage,text,action,false);
                Place(row,0,.5f,270,-42-57*index,405,49);
                row.GetComponent<Image>().color=main?Teal:Panel;
                Edge(row,main?TextColor:Rule,4);
                var caption=Type(row,text,22,main?Ink:TextColor);
                Place(caption.rectTransform,0,.5f,180,0,308,46);
                var arrow=Type(row,">",26,main?Ink:Teal,TextAnchor.MiddleCenter);
                Place(arrow.rectTransform,1,.5f,-33,0,42,42);
                index++;
            }
            if(HasCheckpoint) Entry("Continue",()=>session.StartRun(true));
            Entry("Begin expedition",()=>session.StartRun(false));
            Entry("Settings",OpenSettings);
            Entry("Quit game",QuitGame);
            if(!HasCheckpoint && !Application.isMobilePlatform)
                Caption(pl?"WASD   Ruch       F   Atak       E   Interakcja":"WASD   Move       F   Strike       E   Interact",68,-201,17,Muted);

            var portrait=Rect(titleStage,"Specimen");
            Place(portrait,.5f,.5f,282,13,514,514);
            portrait.gameObject.AddComponent<TitleSpecimen>().Build();
            Emblem(titleStage,282,13,466,Rule);
            Emblem(titleStage,282,13,422,Teal,false,true);
            foreach(int d in new[]{-1,1})
            {
                Line(titleStage,Teal,.5f,.5f,282+d*238,13,47,2);
                Line(titleStage,Teal,.5f,.5f,282,13+d*232,2,32);
            }
            Caption("01    /    BIOMASA",826,-251,17,Teal,190);
            Caption(pl?"EKSPEDYCJA   /   AZYL":"EXPEDITION   /   AZYL",66,-303,15,Muted);
            Caption(pl?"PL":"EN",1142,-303,16,Teal,45);
            if(!string.IsNullOrEmpty(session.Notice) && Time.unscaledTime<session.NoticeEnds)
            {
                var note=Label(titleStage,session.Notice,17,TextAnchor.MiddleLeft);
                Place(note.rectTransform,0,.5f,327,-254,518,36);
            }
        }

        void Frame(RectTransform window)
        {
            var trim=Box(window,"Header rule",Rule);
            trim.anchorMin=Vector2.up; trim.anchorMax=Vector2.one;
            trim.offsetMin=new(23,-65); trim.offsetMax=new(-23,-63);
            var tint=page==ExpeditionPage.Board?Amber:Teal;
            Line(window,tint,0,1,77,-64,108,3);
            for(int i=0;i<3;i++) Line(window,i==0?tint:Rule,0,1,27+i*8,-33,5,21);
        }

        RectTransform Plate(string name,float x,float y,float width,float height,Color accent)
        {
            var plate=Box(gameplay,name,new Color(.021f,.052f,.065f,.92f));
            Place(plate,.5f,0,x,y,width,height);
            Edge(plate,accent,3);
            return plate;
        }

        RectTransform mission;

        void UpdateMission(string region, string goal)
        {
            bool compact = string.IsNullOrWhiteSpace(goal);
            bool resize = location.text != region || objective.gameObject.activeSelf == compact;
            location.text = region;
            objective.text = goal;
            if (!resize) return;

            objective.gameObject.SetActive(!compact);
            if (compact)
            {
                float width = Mathf.Max(108, Mathf.Ceil(location.preferredWidth) + 40);
                Place(mission, .5f, 1, 0, -34, width, 38);
            }
            else
            {
                mission.anchorMin = new(.32f, 1);
                mission.anchorMax = new(.68f, 1);
                mission.offsetMin = new(0, -113);
                mission.offsetMax = new(0, -15);
            }
            enemyPlate.anchoredPosition = new(0, compact ? -76 : -136);
        }

        void FieldPanel()
        {
            var vitals=Box(gameplay,"Biomasa status",Background);
            Place(vitals,0,1,157,-63,282,96);
            Edge(vitals,Teal,4);
            hpCount=Type(vitals,"",18,TextColor);
            Place(hpCount.rectTransform,0,1,83,-21,135,27);
            cellCount=Type(vitals,"",16,Teal,TextAnchor.MiddleRight);
            Place(cellCount.rectTransform,1,1,-78,-21,128,26);
            var healthTrack=Box(vitals,"Health",Rule);
            Place(healthTrack,.5f,1,0,-49,250,15);
            healthFill=Box(healthTrack,"Tissue",new(.94f,.318f,.401f));
            var staminaTrack=Box(vitals,"Stamina",Rule);
            Place(staminaTrack,.5f,1,0,-73,250,8);
            staminaFill=Box(staminaTrack,"Energy",Amber);
            for(int i=1;i<5;i++) Line(healthTrack,Ink,0,.5f,i*50,0,2,15);
            previousHealth=previousCells=-1;
            mission=Box(gameplay,"Field objective",Background);
            location=Type(mission,"",18,Teal,TextAnchor.MiddleCenter);
            Place(location.rectTransform,.5f,1,0,-19,320,30);
            objective=Label(mission,"",17,TextAnchor.MiddleCenter);
            Stretch(objective.rectTransform);
            objective.rectTransform.offsetMin=new(12,5);objective.rectTransform.offsetMax=new(-12,-34);
            objective.resizeTextForBestFit=true; objective.resizeTextMinSize=13;objective.resizeTextMaxSize=17;
            enemyPlate=Plate("Enemy",0,0,292,33,new(1,.5f,.32f));
            Place(enemyPlate,.5f,1,0,-136,292,33);
            enemy=Type(enemyPlate,"",17,Amber,TextAnchor.MiddleCenter);
            Stretch(enemy.rectTransform);
            noticePlate=Plate("Notice",0,151,546,58,Teal);
            Place(noticePlate,0,1,157,-169,282,99);
            notice=Label(noticePlate,"",17,TextAnchor.MiddleLeft);
            notice.resizeTextForBestFit=true;
            notice.resizeTextMinSize=13;
            notice.resizeTextMaxSize=17;
            Stretch(notice.rectTransform);
            notice.rectTransform.offsetMin=new(10,0); notice.rectTransform.offsetMax=new(-10,0);
            hintPlate=Plate("Context",0,93,364,39,Amber);
            hint=Type(hintPlate,"",18,Amber,TextAnchor.MiddleCenter);
            Stretch(hint.rectTransform);
            commandPlate=Plate("Actions",0,32,662,36,Rule);
            ability=Label(commandPlate,"",16,TextAnchor.MiddleCenter);
            Stretch(ability.rectTransform);
            ability.resizeTextForBestFit=true;ability.resizeTextMaxSize=16;ability.resizeTextMinSize=12;
            desktopShortcuts = Rect(gameplay,"Keyboard shortcuts");
            Stretch(desktopShortcuts);
            void Shortcut(string key,string label,int index,ExpeditionPage destination)
            {
                var control=Button(desktopShortcuts,label,()=>Open(destination),false);
                Place(control,1,1,-90,-36-46*index,148,41);
                var badge=Type(control,key,15,Teal,TextAnchor.MiddleCenter);
                Place(badge.rectTransform,0,.5f,23,0,40,36);
                Line(control,Rule,0,.5f,45,0,1,22);
                var name=Type(control,label,16,TextColor);
                Place(name.rectTransform,0,.5f,99,0,89,36);
            }
            Shortcut("I","Pack",0,ExpeditionPage.Inventory);
            Shortcut("M","Map",1,ExpeditionPage.Map);
            Shortcut("J","Journal",2,ExpeditionPage.Journal);
            Shortcut("Esc","Pause",3,ExpeditionPage.Pause);
        }
    }
}
