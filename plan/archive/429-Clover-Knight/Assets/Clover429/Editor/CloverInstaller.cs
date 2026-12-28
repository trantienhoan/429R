using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.Menus;

namespace Clover429.EditorTools
{
    public static class CloverInstaller
    {
        const string Menu="Tools/429 Game/Clover Knight/";
        static readonly string[] Buttons = {
            "armSwing","heightDown","heightUp","vignette","damageNumbers",
            "health","highEye","fps","volumeDown","volumeUp"
        };
        static readonly string[] Labels = {
            "armSwing","height","vignette","damageNumbers","health","highEye","fps","volume"
        };

        [MenuItem(Menu+"Check selected Pause Menu")]
        static void Check() => Wire(false);

        [MenuItem(Menu+"Install on selected Pause Menu")]
        static void Install() => Wire(true);

        static void Wire(bool install)
        {
            var go=Selection.activeGameObject;
            if(EditorApplication.isPlayingOrWillChangePlaymode || !go || EditorUtility.IsPersistent(go)
                || !go.scene.IsValid() || !go.TryGetComponent<PauseMenu>(out var owner))
                throw new InvalidOperationException("In Edit Mode select the scene object containing Game.Menus.PauseMenu.");
            var so=new SerializedObject(owner);
            T Read<T>(string key) where T:UnityEngine.Object
            {
                if (so.FindProperty(key)?.objectReferenceValue is T obj && obj) return obj;
                throw new InvalidOperationException("Check PauseMenu."+key+" before installing.");
            }
            Texture2D Art(string name)
            {
                var t=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Clover429/Knight"+name+".png");
                return t ? t : throw new InvalidOperationException("Missing Knight"+name+".png");
            }
            var panel=Read<GameObject>("panel");
            var root=panel.transform;
            var title=root.Find("Title");
            var quit=Read<GameObject>("quitPanel");
            var reset=Read<GameObject>("resetConfirmPanel");
            var back=Read<Button>("quitBackButton");
            var resume=Read<Button>("resumeButton");
            var exit=Read<Button>("quitButton");
            var options=Buttons.Select(k=>Read<Button>(k+"Button")).ToArray();
            var labels=Labels.Select(k=>Read<TMP_Text>(k+"Text")).ToArray();
            var frontArt=Art("Front"); var backArt=Art("Back");
            if(!title || !title.TryGetComponent<TMP_Text>(out var heading) || !heading.font ||
               !panel.TryGetComponent<Canvas>(out var canvas) || canvas.renderMode!=RenderMode.WorldSpace ||
               root.GetComponent<LayoutGroup>() || root.GetComponent<Mask>() || root.GetComponent<RectMask2D>() ||
               quit.transform.parent!=root || reset.transform.parent!=root || !back.transform.IsChildOf(quit.transform))
                throw new InvalidOperationException("Unexpected title, canvas, mask, layout or dialog hierarchy. Inspect local changes.");
            string[] names={"Background","Title","Tip","Buttons","Options"};
            var original=names.Select(n=>root.Find(n)).ToArray();
            if(original.Any(t=>!t) || !resume.transform.IsChildOf(original[3]) || !exit.transform.IsChildOf(original[3])
               || options.Any(b=>!b.transform.IsChildOf(original[4])))
                throw new InvalidOperationException("Pause hierarchy has changed. Map the new controls before installing.");
            foreach(Transform t in root)
                if (!original.Contains(t) && t!=quit.transform && t!=reset.transform && t.gameObject.activeSelf)
                    throw new InvalidOperationException("Review extra visible panel child: "+t.name);
            if(panel.GetComponent<CloverPause>())
            {
                Debug.Log("Clover already attached. No changes. Check serialized fields before use.",panel);
                return;
            }
            if(!install){Debug.Log("Clover hierarchy and references checked. Play Mode tests still required.",panel);return;}
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Install Clover pause");
            try
            {
                var ui=Undo.AddComponent<CloverPause>(panel);
                Undo.RecordObject(ui,"Bind Clover");
                ui.original=original; ui.front=frontArt; ui.back=backArt;
                ui.font=heading.font; ui.quitPanel=quit; ui.resetPanel=reset;
                ui.resume=resume; ui.quit=exit; ui.returnFromQuit=back;
                ui.actions=options; ui.labels=labels;
                if(PrefabUtility.IsPartOfPrefabInstance(ui)) PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
                EditorUtility.SetDirty(ui);
                Undo.CollapseUndoOperations(group);
                Debug.Log("Clover attached. Scene unsaved. Test pause, settings and both exit paths. Undo or remove CloverPause to revert.",ui);
            }
            catch {Undo.RevertAllDownToGroup(group);throw;}
        }
    }
}
