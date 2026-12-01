#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UPCH.AccesoModular
{
    public sealed class AccesoUPCHHerramientas : EditorWindow
    {
        float anchoPanel = 2.40f, altoMalla = 2.20f, abertura = 0.14f;
        float anchoPuerta = 0.90f, anchoLogo = 6f;
        int paneles = 2;
        bool puerta = true, remate = true, zocalo = true;
        [MenuItem("UPCH/Acceso y cerco/Abrir generador")]
        public static void Abrir() { GetWindow<AccesoUPCHHerramientas>("Acceso UPCH"); }
        void OnGUI()
        {
            EditorGUILayout.LabelField("CERCO MODULAR", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Medidas iniciales estimadas de la foto. Eje X: largo; Y: altura; Z: profundidad. La puerta es manual, sin automatismo.", MessageType.Info);
            paneles = EditorGUILayout.IntSlider("Paneles fijos", paneles, 1, 12);
            anchoPanel = EditorGUILayout.FloatField("Ancho de cada panel (m)", anchoPanel);
            altoMalla = EditorGUILayout.FloatField("Alto del cerco (m)", altoMalla);
            abertura = EditorGUILayout.FloatField("Paso de rombos (m)", abertura);
            puerta = EditorGUILayout.Toggle("Puerta a la derecha", puerta);
            if (puerta) anchoPuerta = EditorGUILayout.FloatField("Ancho de puerta (m)", anchoPuerta);
            remate = EditorGUILayout.Toggle("Remate y 3 alambres", remate);
            zocalo = EditorGUILayout.Toggle("Zocalo de concreto 15 cm", zocalo);
            if (GUILayout.Button("Crear cerco y guardar prefab")) CrearCerco();
            EditorGUILayout.Space(18);
            EditorGUILayout.LabelField("LETRERO DE FACHADA", EditorStyles.boldLabel);
            anchoLogo = EditorGUILayout.FloatField("Ancho del letrero (m)", anchoLogo);
            EditorGUILayout.HelpBox("Imagen recreada, con transparencia; no es un emblema oficial certificado ni letras 3D extruidas. Quad sin collider. Separar 1-2 cm de la pared.", MessageType.None);
            if (GUILayout.Button("Crear letrero y guardar prefab")) CrearLogo();
        }
        static string CarpetaScript()
        {
            foreach (string g in AssetDatabase.FindAssets("AccesoUPCHHerramientas t:MonoScript"))
            {
                string s=AssetDatabase.GUIDToAssetPath(g);
                if(s.EndsWith("/Editor/AccesoUPCHHerramientas.cs", StringComparison.Ordinal))
                    return s.Substring(0,s.Length-"/Editor/AccesoUPCHHerramientas.cs".Length);
            }
            throw new InvalidOperationException("No se encuentra la carpeta AccesoUPCH.");
        }
        static string NuevaCarpeta(string tipo)
        {
            string parent=CarpetaScript();
            if(!AssetDatabase.IsValidFolder(parent+"/Generados")) AssetDatabase.CreateFolder(parent,"Generados");
            string dest=AssetDatabase.GenerateUniqueAssetPath(parent+"/Generados/"+tipo);
            AssetDatabase.CreateFolder(parent+"/Generados",dest.Substring(dest.LastIndexOf('/')+1));
            return dest;
        }
        static Material ColorMaterial(string carpeta,string nombre,Color c)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if(shader==null) throw new InvalidOperationException("No se encuentra shader Lit o Standard.");
            Material m=new Material(shader) { name=nombre, color=c };
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0.15f);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.28f);
            AssetDatabase.CreateAsset(m,carpeta+"/"+nombre+".mat");return m;
        }
        static GameObject Grupo(string nombre,Transform parent)
        {var o=new GameObject(nombre);o.transform.SetParent(parent,false);return o;}
        static void Caja(string nombre,Transform parent,Vector3 pos,Vector3 size,Material mat)
        {
            GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=nombre;o.transform.SetParent(parent,false);
            o.transform.localPosition=pos;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=mat;
        }
        // Tube segments are combined into one mesh for each panel, rather than hundreds of GameObjects.
        sealed class Tubos
        {
            public readonly List<Vector3> v=new List<Vector3>();
            readonly List<int> t=new List<int>();
            public void Barra(Vector3 a,Vector3 b,float r,int n=6)
            {
                Vector3 d=b-a;if(d.sqrMagnitude<1e-10f)return;d.Normalize();
                Vector3 u=Vector3.Cross(d,Mathf.Abs(d.y)<0.9f?Vector3.up:Vector3.right).normalized;
                Vector3 w=Vector3.Cross(d,u);int k=v.Count;
                for(int j=0;j<2;j++)for(int i=0;i<n;i++)
                {float q=2*Mathf.PI*i/n;v.Add((j==0?a:b)+r*(Mathf.Cos(q)*u+Mathf.Sin(q)*w));}
                for(int i=0;i<n;i++) {int j=(i+1)%n;
                    t.Add(k+i);t.Add(k+j);t.Add(k+n+i);t.Add(k+j);t.Add(k+n+j);t.Add(k+n+i);}
                for(int i=1;i<n-1;i++) {t.Add(k);t.Add(k+i+1);t.Add(k+i);t.Add(k+n);t.Add(k+n+i);t.Add(k+n+i+1);}
            }
            public Mesh Malla(string nombre)
            {
                Mesh m=new Mesh { name=nombre,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16 };
                m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
        static void GuardarMalla(string nombre,Transform parent,Tubos tubos,Material mat,string carpeta)
        {
            Mesh m=tubos.Malla(nombre);AssetDatabase.CreateAsset(m,carpeta+"/"+nombre+".asset");
            GameObject o=Grupo(nombre,parent);o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        static void Panel(string nombre,Transform parent,float x,float width,float bottom,float height,float paso,Material metal,string carpeta)
        {
            GameObject p=Grupo(nombre,parent);p.transform.localPosition=new Vector3(x,bottom,0);
            float f=0.035f;
            Caja("Marco_inferior",p.transform,new Vector3(width/2,f/2,0),new Vector3(width,f,0.045f),metal);
            Caja("Marco_superior",p.transform,new Vector3(width/2,height-f/2,0),new Vector3(width,f,0.045f),metal);
            Caja("Marco_izquierdo",p.transform,new Vector3(f/2,height/2,0),new Vector3(f,height,0.045f),metal);
            Caja("Marco_derecho",p.transform,new Vector3(width-f/2,height/2,0),new Vector3(f,height,0.045f),metal);
            float w=width-2*f,h=height-2*f;Tubos mesh=new Tubos();
            // y = slope*x+c, clipped analytically to the rectangular frame.
            for(int slope=-1;slope<=1;slope+=2)
            {
                float cmin=slope==1?-w:0,cmax=slope==1?h:h+w;
                for(float c=cmin+paso/2;c<cmax;c+=paso)
                {
                    float xmin=slope==1?Mathf.Max(0,-c):Mathf.Max(0,c-h);
                    float xmax=slope==1?Mathf.Min(w,h-c):Mathf.Min(w,c);
                    if(xmax-xmin<0.002f)continue;
                    float depth=slope==1?-0.002f:0.002f;
                    mesh.Barra(new Vector3(f+xmin,f+slope*xmin+c,depth),new Vector3(f+xmax,f+slope*xmax+c,depth),0.0023f);
                }
            }
            GuardarMalla(nombre+"_Malla_Rombos",p.transform,mesh,metal,carpeta);
            var col=p.AddComponent<BoxCollider>();col.center=new Vector3(width/2,height/2,0);col.size=new Vector3(width,height,0.045f);
        }
        void CrearCerco()
        {
            anchoPanel=Mathf.Clamp(anchoPanel,0.8f,5f);altoMalla=Mathf.Clamp(altoMalla,1f,4f);
            anchoPuerta=Mathf.Clamp(anchoPuerta,0.65f,2f);abertura=Mathf.Clamp(abertura,0.08f,0.30f);
            string dir=NuevaCarpeta("Cerco");Material metal=ColorMaterial(dir,"Metal_Antracita",new Color(0.065f,0.075f,0.075f));
            Material concrete=ColorMaterial(dir,"Concreto_Zocalo",new Color(0.53f,0.52f,0.48f));
            GameObject root=new GameObject("Cerco_UPCH_Modular");Undo.RegisterCreatedObjectUndo(root,"Crear cerco UPCH");
            float baseY=zocalo?0.15f:0;float fijo=paneles*anchoPanel,total=fijo+(puerta?anchoPuerta:0);
            if(zocalo)Caja("Zocalo_paneles_fijos",root.transform,new Vector3(fijo/2,0.075f,0),new Vector3(fijo,0.15f,0.20f),concrete);
            for(int i=0;i<=paneles;i++)
                Caja("Poste_"+i,root.transform,new Vector3(i*anchoPanel,baseY+altoMalla/2,0),new Vector3(0.065f,altoMalla,0.065f),metal);
            for(int i=0;i<paneles;i++)Panel("Panel_"+(i+1),root.transform,i*anchoPanel+0.045f,anchoPanel-0.09f,baseY+0.04f,altoMalla-0.08f,abertura,metal,dir);
            if(puerta)
            {
                Caja("Poste_final_puerta",root.transform,new Vector3(total,baseY+altoMalla/2,0),new Vector3(0.065f,altoMalla,0.065f),metal);
                GameObject pivot=Grupo("Puerta_Pivote_Girar_Y",root.transform);pivot.transform.localPosition=new Vector3(fijo+0.045f,0,0);
                Panel("Hoja_puerta",pivot.transform,0,anchoPuerta-0.09f,baseY+0.055f,altoMalla-0.11f,abertura,metal,dir);
                Caja("Manija",pivot.transform,new Vector3(anchoPuerta-0.18f,baseY+1.05f,-0.06f),new Vector3(0.025f,0.15f,0.035f),metal);
                for(int j=0;j<2;j++)Caja("Bisagra_"+j,pivot.transform,new Vector3(0,baseY+0.30f+j*(altoMalla-0.60f),0),new Vector3(0.04f,0.10f,0.07f),metal);
            }
            if(remate)
            {
                Tubos top=new Tubos();float y=baseY+altoMalla;
                for(int i=0;i<=paneles;i++)top.Barra(new Vector3(i*anchoPanel,y,0),new Vector3(i*anchoPanel,y+0.35f,-0.18f),0.016f);
                // Remate stays over fixed panels only, leaving door operation clear.
                for(int i=1;i<=3;i++)top.Barra(new Vector3(0,y+0.35f*i/3,-0.18f*i/3),new Vector3(fijo,y+0.35f*i/3,-0.18f*i/3),0.002f);
                GuardarMalla("Remate_3_Alambres",root.transform,top,metal,dir);
            }
            Finalizar(root,dir,"Cerco_UPCH.prefab");
        }
        void CrearLogo()
        {
            string path=CarpetaScript()+"/Texturas/Letrero_UPCH.png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("Falta Texturas/Letrero_UPCH.png");
            importer.textureType=TextureImporterType.Default;importer.alphaSource=TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency=true;importer.maxTextureSize=4096;importer.mipmapEnabled=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            Texture2D tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);string dir=NuevaCarpeta("Letrero");
            Shader sh=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Standard");
            if(sh==null)throw new InvalidOperationException("Falta shader Unlit/Standard.");
            Material mat=new Material(sh){name="Letrero_Transparente",mainTexture=tex,color=Color.white};
            if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",tex);
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",Color.white);
            if(mat.HasProperty("_Cutoff"))mat.SetFloat("_Cutoff",0.35f);
            if(mat.HasProperty("_AlphaClip"))mat.SetFloat("_AlphaClip",1);
            if(mat.HasProperty("_Surface"))mat.SetFloat("_Surface",0);
            if(mat.HasProperty("_Mode"))mat.SetFloat("_Mode",1);
            if(mat.HasProperty("_Cull"))mat.SetFloat("_Cull",0);
            if(mat.HasProperty("_ZWrite"))mat.SetFloat("_ZWrite",1);
            mat.EnableKeyword("_ALPHATEST_ON");mat.SetOverrideTag("RenderType","TransparentCutout");mat.renderQueue=2450;
            AssetDatabase.CreateAsset(mat,dir+"/Letrero_UPCH.mat");
            float w=Mathf.Clamp(anchoLogo,0.25f,30),h=w*tex.height/tex.width;
            Mesh m=new Mesh{name="Plano_Letrero_UPCH"};
            // Two-sided material; UVs read correctly from the local negative-Z side.
            m.vertices=new[]{new Vector3(-w/2,-h/2,0),new Vector3(-w/2,h/2,0),new Vector3(w/2,h/2,0),new Vector3(w/2,-h/2,0)};
            m.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
            m.triangles=new[]{0,1,2,0,2,3};m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,dir+"/Plano_Letrero.asset");
            GameObject o=new GameObject("Letrero_UPCH");Undo.RegisterCreatedObjectUndo(o,"Crear letrero UPCH");
            o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=mat;
            Finalizar(o,dir,"Letrero_UPCH.prefab");
        }
        static void Finalizar(GameObject root,string dir,string nombre)
        {
            PrefabUtility.SaveAsPrefabAssetAndConnect(root,dir+"/"+nombre,InteractionMode.UserAction);
            AssetDatabase.SaveAssets();Selection.activeGameObject=root;
            if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log("Creado: "+dir+"/"+nombre+". Ajusta Transform para colocarlo en Campus. La escena no se ha guardado automaticamente.",root);
        }
    }
}
#endif
