using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Winter429.EditorTools
{
    public static class WinterPaintings429
    {
        const string Out = "Assets/Themes/Christmas/Story429/";
        const string Mat = "Assets/Themes/Christmas/Materials/";
        static readonly string[] Names = {"01-Scarf","02-Spring","03-Coal","04-Shadow"};

        [MenuItem("Tools/429 Game/Christmas/Prepare story paintings")]
        static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var folder = EditorUtility.OpenFolderPanel("Select the extracted Paintings folder","","");
            if (string.IsNullOrEmpty(folder)) return;
            foreach(var name in Names)
                if (!File.Exists(Path.Combine(folder,name+".png"))) throw new FileNotFoundException(name);
            if(Directory.Exists(Out) && Directory.GetFileSystemEntries(Out).Length>0) throw new IOException("Review existing Story429 output before regenerating.");
            Directory.CreateDirectory(Out);
            AssetDatabase.Refresh();
            foreach(var name in Names)
            {
                var src = new Texture2D(2,2,TextureFormat.RGBA32,false);
                try
                {
                    if (!src.LoadImage(File.ReadAllBytes(Path.Combine(folder,name+".png"))))
                        throw new InvalidDataException(name);
                    int w=src.width, h=src.height;
                    bool wide=name==Names[3];
                    if (Mathf.Abs((float)w/h-(wide?16f/9:1f))>.01f) throw new InvalidDataException("Wrong aspect "+name);
                    var p=src.GetPixels32();
                    for(int y=0;y<h;y++)
                    for(int x=0;x<w;x++)
                        if(x<2 || y<2 || x>=w-2 || y>=h-2) p[y*w+x]=new Color32(78,50,30,255);
                    var upright=Write(name,w,h,p,wide?2048:1024);
                    if (!wide)
                    {
                        if (name==Names[0]) Template("Holiday_Jigsaw_Mat",name,upright);
                        continue;
                    }
                    // Unity pixel arrays start at bottom left. RandomPuzzlePicture.Show uses transpose.
                    var t=new Color32[p.Length];
                    for(int y=0;y<h;y++)
                    for(int x=0;x<w;x++) t[x*h+y]=p[y*w+x];
                    Write(name+"_Turned",h,w,t,2048);
                    // Holiday_Jigsaw_Big_Mat has positive UV scales. Rotate clockwise instead.
                    for(int y=0;y<h;y++)
                    for(int x=0;x<w;x++) t[(w-1-x)*h+y]=p[y*w+x];
                    Template("Holiday_Jigsaw_Big_Mat",name,Write(name+"_CW",h,w,t,2048));
                }
                finally { UnityEngine.Object.DestroyImmediate(src); }
            }
            Debug.Log("Story textures prepared in "+Out+" Check warnings. No prefab, pool or theme row was changed.");
        }

        static Texture2D Write(string name,int w,int h,Color32[] pixels,int max)
        {
            string path=Out+name+".png";
            if(File.Exists(path)) throw new IOException("Output already exists. Review before regenerating: "+path);
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
            try
            {
                tex.SetPixels32(pixels); tex.Apply(false);
                File.WriteAllBytes(path,tex.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode=TextureWrapMode.Clamp;
            imp.npotScale=TextureImporterNPOTScale.None;
            imp.maxTextureSize=max;
            imp.sRGBTexture=true;
            imp.mipmapEnabled=true;
            imp.isReadable=false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Template(string source,string name,Texture2D image)
        {
            var template=AssetDatabase.LoadAssetAtPath<Material>(Mat+source+".mat");
            if (!template || !template.HasProperty("_BaseMap"))
            {
                Debug.LogWarning("No compatible "+source+". Only textures available for "+name);
                return;
            }
            string path=Out+name+".mat";
            if(File.Exists(path)) throw new IOException("Existing material "+path);
            var m=new Material(template){name=name};
            foreach(string property in new[]{"_BaseMap","_MainTex","_EmissionMap"})
                if(m.HasProperty(property)) m.SetTexture(property,image);
            AssetDatabase.CreateAsset(m,path);
        }
    }
}
