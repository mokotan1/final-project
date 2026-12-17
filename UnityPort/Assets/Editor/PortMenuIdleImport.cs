using System.IO;
using UnityEditor;
using UnityEngine;
namespace CushionChallenge.Editor
{
    public static class PortMenuIdleImport
    {
        public static void Import()
        {
            const string path="Assets/Resources/GameArt/Opening/spr_assistant_bar_idle.png";
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../sprites/spr_assistant_bar_idle"));
            var ids=new[]{"7e1c1d3e-8e9b-4c4f-9b4e-6a8f6ed5d1a1","6b9b2b7f-5f57-4d0c-97d2-422c3a7bc8d4","1c3bc4fd-6f3e-45a0-a34b-89f943c5e6c2"};
            var sheet=new Texture2D(1536,512,TextureFormat.RGBA32,false);
            var slices=new SpriteMetaData[3];
            for(var i=0;i<3;i++)
            {
                var frame=new Texture2D(2,2); frame.LoadImage(File.ReadAllBytes(Path.Combine(folder,ids[i]+".png")));
                sheet.SetPixels(i*512,0,512,512,frame.GetPixels()); Object.DestroyImmediate(frame);
                slices[i]=new SpriteMetaData { name="spr_assistant_bar_idle_"+i, rect=new Rect(i*512,0,512,512), alignment=(int)SpriteAlignment.Custom,pivot=new Vector2(.5f,0) };
            }
            sheet.Apply(); File.WriteAllBytes(path,sheet.EncodeToPNG()); Object.DestroyImmediate(sheet);
            AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit=1; importer.filterMode=FilterMode.Point; importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed; importer.maxTextureSize=2048;
#pragma warning disable 618
            importer.spritesheet=slices;
#pragma warning restore 618
            importer.SaveAndReimport();
        }
    }
}
