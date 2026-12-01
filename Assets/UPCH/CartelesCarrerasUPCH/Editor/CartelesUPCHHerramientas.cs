#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace UPCH.CartelesCarreras
{
    public static class CartelesUPCHHerramientas
    {
        static string Raiz()
        {
            foreach (string guid in AssetDatabase.FindAssets("CartelesUPCHHerramientas t:MonoScript"))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                const string tail="/Editor/CartelesUPCHHerramientas.cs";
                if(path.EndsWith(tail,StringComparison.Ordinal))return path.Substring(0,path.Length-tail.Length);
            }
            throw new InvalidOperationException("No se encuentra CartelesCarrerasUPCH.");
        }
        static void Folder(string parent,string name)
        {if(!AssetDatabase.IsValidFolder(parent+"/"+name))AssetDatabase.CreateFolder(parent,name);}
        [MenuItem("UPCH/Carteles de carreras/Generar los 24 prefabs")]
        public static void Generar()
        {
            string root=Raiz();Folder(root,"Generados");string dest=root+"/Generados";
            Folder(dest,"Materiales");Folder(dest,"Prefabs");
            string meshPath=dest+"/Plano_Cartel.asset";
            Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(mesh==null)
            {
                mesh=new Mesh {name="Plano_Cartel"};
                mesh.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)};
                mesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
                // Independent front/back faces ensure both sides render with Standard as fallback.
                mesh.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};
                mesh.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,meshPath);
            }
            Shader sh=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Texture");
            if(sh==null)throw new InvalidOperationException("No se encuentra URP Unlit ni Unlit/Texture.");
            string[] textures=AssetDatabase.FindAssets("t:Texture2D",new[]{root+"/Texturas"})
                .Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".png",StringComparison.OrdinalIgnoreCase)).OrderBy(p=>p).ToArray();
            int created=0;
            foreach(string path in textures)
            {
                string name=Path.GetFileNameWithoutExtension(path);
                string prefabPath=dest+"/Prefabs/"+name+".prefab";
                // Re-running the menu must not overwrite a prefab already customized by the user.
                if(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)!=null)continue;
                TextureImporter imp=AssetImporter.GetAtPath(path) as TextureImporter;
                if(imp!=null)
                {
                    imp.textureType=TextureImporterType.Default;imp.maxTextureSize=4096;
                    imp.mipmapEnabled=true;imp.sRGBTexture=true;imp.wrapMode=TextureWrapMode.Clamp;
                    imp.textureCompression=TextureImporterCompression.Uncompressed;imp.anisoLevel=4;imp.SaveAndReimport();
                }
                Texture2D tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(tex==null)throw new InvalidOperationException("No se carga "+path);
                string matPath=dest+"/Materiales/"+name+".mat";
                Material mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if(mat==null)
                {
                    mat=new Material(sh){name=name,color=Color.white,mainTexture=tex};
                    if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",tex);
                    if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",Color.white);
                    if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",2);
                    AssetDatabase.CreateAsset(mat,matPath);
                }
                GameObject o=new GameObject(name);
                try
                {
                    o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;
                    float width=.9f,height=width*tex.height/tex.width;
                    o.transform.localScale=new Vector3(width,height,1);
                    PrefabUtility.SaveAsPrefabAsset(o,prefabPath);created++;
                }
                finally {UnityEngine.Object.DestroyImmediate(o);}
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(dest+"/Prefabs");
            EditorUtility.DisplayDialog("Carteles UPCH",created+" prefabs creados. Arrastra cada cartel de Generados/Prefabs a Campus. Los anteriores se conservan.","Aceptar");
        }
    }
}
#endif
