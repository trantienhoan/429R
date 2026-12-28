using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
using System.Collections.Generic;

namespace Clover429
{
    // On the original panel, built once per scene instance. The existing PauseMenu owns all game actions.
    [DisallowMultipleComponent]
    public sealed class CloverPause : MonoBehaviour
    {
        public Texture2D front, back;
        public TMP_FontAsset font;
        public Button resume, quit, returnFromQuit;
        public GameObject quitPanel, resetPanel;
        public Transform[] original;
        public Button[] actions;
        public TMP_Text[] labels;
        public bool showClover = true;
        readonly List<GameObject> wasActive = new List<GameObject>();
        RectTransform page, home, settings;
        RawImage knight;
        TMP_Text[] values;
        Button[] mirrors;
        TMP_Text exitLabel;
        bool initialized;
        static readonly Color Gold=new Color(1,.79f,.22f), Teal=new Color(.055f,.43f,.35f),
            Ink=new Color(.025f,.15f,.105f), Cream=new Color(1,.96f,.81f);

        RectTransform Box(Transform parent,string id,float x,float y,float w,float h)
        {
            var t=(RectTransform)new GameObject(id,typeof(RectTransform)).transform;
            t.SetParent(parent,false);
            t.sizeDelta=new Vector2(w,h);
            t.anchoredPosition=new Vector2(x,y);
            return t;
        }

        CloverPlate Paint(RectTransform t,Color c,bool shield=false)
        {
            var p=t.gameObject.AddComponent<CloverPlate>();
            p.shield=shield; p.color=c; p.raycastTarget=false;
            return p;
        }

        TMP_Text TextAt(Transform parent,string caption,float x,float y,float w,float h,float size,Color c)
        {
            var t=Box(parent,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font=font; t.text=caption; t.color=c; t.alignment=TextAlignmentOptions.Center;
            t.raycastTarget=false; t.enableAutoSizing=true; t.fontSizeMax=size; t.fontSizeMin=18;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            return t;
        }

        Button Key(Transform parent,string caption,float x,float y,float w,float h,bool main,UnityAction click)
        {
            var t=Box(parent,caption,x,y,w,h);
            var g=Paint(t,main?Gold:Teal); g.raycastTarget=true;
            var b=t.gameObject.AddComponent<Button>(); b.targetGraphic=g;
            var colors=b.colors;
            colors.normalColor=new Color(.91f,.91f,.91f);
            colors.highlightedColor=Color.white;
            colors.pressedColor=new Color(.72f,.8f,.74f);
            colors.fadeDuration=.07f; b.colors=colors;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            TextAt(t,caption,0,0,w-10,h-4,h*.56f,main?Ink:Cream);
            b.onClick.AddListener(click);
            return b;
        }

        bool Valid()
        {
            if (!front || !back || !font || !resume || !quit || !returnFromQuit ||
                !quitPanel || !resetPanel || original==null || original.Length==0 ||
                actions==null || actions.Length!=10 || labels==null || labels.Length!=8) return false;
            foreach(var t in original) if (!t || t.parent!=transform) return false;
            foreach(var b in actions) if (!b) return false;
            foreach(var l in labels) if (!l) return false;
            return quitPanel.transform.parent==transform && resetPanel.transform.parent==transform;
        }

        void Build()
        {
            page=Box(transform,"Clover UI",0,0,780,480);
            page.gameObject.SetActive(false);
            page.SetAsFirstSibling();
            Paint(page,Gold,true);
            Paint(Box(page,"Enamel",0,0,762,462),Ink,true);
            // Three lobes and a stem echo the Knight's insignia without another texture.
            var leaf = new Color(.47f,.85f,.20f);
            Paint(Box(page,"Stem",0,179,5,20),leaf);
            Paint(Box(page,"Leaf L",-10,190,18,14),leaf,true);
            Paint(Box(page,"Leaf R",10,190,18,14),leaf,true);
            Paint(Box(page,"Leaf Top",0,200,15,17),leaf,true);
            home=Box(page,"Home",0,0,780,480);
            TextAt(home,"Paused",148,135,300,70,55,Cream);
            knight=Box(home,"Knight", -168,25,264,264).gameObject.AddComponent<RawImage>();
            knight.texture=front; knight.raycastTarget=true;
            var spin=knight.gameObject.AddComponent<Button>(); spin.targetGraphic=knight;
            spin.onClick.AddListener(Flip);
            Key(home,"My Knight",-168,-122,212,49,true,Flip);
            Key(home,"Resume",148,53,286,66,true,()=>Forward(resume));
            Key(home,"Settings",148,-26,286,62,false,()=>Show(true));
            exitLabel=Key(home,"Rest & Exit",148,-103,286,62,false,OpenExit).GetComponentInChildren<TMP_Text>(true);
            settings=Box(page,"Settings",0,0,780,480);
            TextAt(settings,"Settings",0,154,290,55,40,Cream);
            mirrors=new Button[10]; values=new TMP_Text[8];
            int i=0;
            for(int row=0;row<8;row++)
            {
                float x=row<4?-168:168, y=91-(row%4)*61;
                if(row==1 || row==7)
                {
                    mirrors[i]=Proxy(i,"-",x-132,y,50); i++;
                    values[row]=TextAt(settings,"",x,y,208,48,23,Cream);
                    mirrors[i]=Proxy(i,"+",x+132,y,50); i++;
                }
                else
                {
                    mirrors[i]=Proxy(i,"Option "+row,x,y,315);
                    values[row]=mirrors[i].GetComponentInChildren<TMP_Text>(true);
                    i++;
                }
            }
            Key(settings,"Back",0,-157,174,50,true,()=>Show(false));
            initialized=true;
        }

        Button Proxy(int id,string title,float x,float y,float w)
        {
            return Key(settings,title,x,y,w,51,false,()=>{Forward(actions[id]); Refresh();});
        }

        // The original controls are visually hidden. Retain the controller's registered listeners.
        static void Forward(Button b)
        {
            if (b && b.enabled && b.interactable) b.onClick.Invoke();
        }
        void Flip() => knight.texture=knight.texture==front ? back : front;
        void Refresh()
        {
            for(int i=0;i<8;i++) values[i].text=labels[i].text;
            for(int i=0;i<10;i++) mirrors[i].interactable=actions[i].enabled && actions[i].interactable;
        }
        void Show(bool options)
        {
            if (options) Refresh();
            home.gameObject.SetActive(!options);
            settings.gameObject.SetActive(options);
        }
        void OpenExit()
        {
            if (!quitPanel || !returnFromQuit) return;
            Forward(quit);
            if (quitPanel.activeSelf) page.gameObject.SetActive(false);
        }
        void ReturnHome()
        {
            if (!isActiveAndEnabled || !initialized) return;
            Show(false); page.gameObject.SetActive(true);
        }
        void OnEnable()
        {
            if (!showClover || !Valid()) return;
            if (!initialized)
            {
                try { Build(); }
                catch (System.Exception ex)
                {
                    if (page) {page.gameObject.SetActive(false); Destroy(page.gameObject);}
                    Debug.LogException(ex,this); return;
                }
            }
            exitLabel.text=Game.Saving.Checkpoints.AtBoss ? "Leave Run" : "Rest & Exit";
            knight.texture=front;
            foreach(var t in original) if(t.gameObject.activeSelf)
            {
                wasActive.Add(t.gameObject);
                t.gameObject.SetActive(false);
            }
            returnFromQuit.onClick.AddListener(ReturnHome);
            ReturnHome();
        }
        void OnDisable()
        {
            if(returnFromQuit) returnFromQuit.onClick.RemoveListener(ReturnHome);
            if(page) page.gameObject.SetActive(false);
            foreach(var go in wasActive) if(go) go.SetActive(true);
            wasActive.Clear();
        }
    }
}
