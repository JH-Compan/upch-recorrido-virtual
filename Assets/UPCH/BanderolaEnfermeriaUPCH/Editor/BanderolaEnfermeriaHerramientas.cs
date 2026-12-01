#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
namespace UPCH.BanderolaEnfermeria
{
    public static class BanderolaEnfermeriaHerramientas
    {
        [MenuItem("UPCH/Banderola Enfermeria/Crear banderola y guardar prefab")]
        public static void Crear()
        {
            string root=null;
            const string end="/Editor/BanderolaEnfermeriaHerramientas.cs";
            foreach(string g in AssetDatabase.FindAssets("BanderolaEnfermeriaHerramientas t:MonoScript"))
            {string p=AssetDatabase.GUIDToAssetPath(g);if(p.EndsWith(end,StringComparison.Ordinal)){root=p.Substring(0,p.Length-end.Length);break;}}
            if(root==null)throw new InvalidOperationException("No se encuentra BanderolaEnfermeriaUPCH.");
            string tp=root+"/Texturas/Banderola_Cayetano.png";
            var imp=AssetImporter.GetAtPath(tp) as TextureImporter;
            if(imp==null)throw new InvalidOperationException("Falta la textura "+tp);
            imp.textureType=TextureImporterType.Default;imp.maxTextureSize=4096;imp.mipmapEnabled=true;
            imp.sRGBTexture=true;imp.wrapMode=TextureWrapMode.Clamp;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.anisoLevel=4;imp.SaveAndReimport();
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
            Shader shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Texture");
            if(shader==null)throw new InvalidOperationException("Falta shader URP Unlit o Unlit/Texture.");
            if(!AssetDatabase.IsValidFolder(root+"/Generados"))AssetDatabase.CreateFolder(root,"Generados");
            string dest=AssetDatabase.GenerateUniqueAssetPath(root+"/Generados/Banderola");
            AssetDatabase.CreateFolder(root+"/Generados",dest.Substring(dest.LastIndexOf('/')+1));
            var mat=new Material(shader){name="Banderola_Rojo_Amarillo",mainTexture=tex,color=Color.white};
            if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",tex);
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",Color.white);
            if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",2);
            AssetDatabase.CreateAsset(mat,dest+"/Banderola.mat");
            // Original image is preserved. UV window excludes its white outside margins.
            float u0=118f/757f,u1=641f/757f,v0=5f/2078f,v1=2073f/2078f;
            float width=1.2f,height=width*(2068f/523f);
            Mesh mesh=new Mesh{name="Plano_Banderola"};
            mesh.vertices=new[]{new Vector3(-width/2,-height/2,0),new Vector3(-width/2,height/2,0),new Vector3(width/2,height/2,0),new Vector3(width/2,-height/2,0)};
            mesh.uv=new[]{new Vector2(u0,v0),new Vector2(u0,v1),new Vector2(u1,v1),new Vector2(u1,v0)};
            mesh.triangles=new[]{0,1,2,0,2,3,2,1,0,3,2,0};
            mesh.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,dest+"/Plano_Banderola.asset");
            GameObject obj=new GameObject("Banderola_Enfermeria_Cayetano");
            Undo.RegisterCreatedObjectUndo(obj,"Crear banderola Enfermeria");
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
            PrefabUtility.SaveAsPrefabAssetAndConnect(obj,dest+"/Banderola_Enfermeria.prefab",InteractionMode.UserAction);
            AssetDatabase.SaveAssets();Selection.activeGameObject=obj;
            if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log("Banderola creada en el origen. Ajusta Position y Rotation y guarda Campus. Prefab: "+dest,obj);
        }
    }
}
#endif
