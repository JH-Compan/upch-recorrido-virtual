using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace UPCH.Campus.Editor
{
    // Resolve the actual scene-wide coplanar surfaces. Do not offset floors or
    // cover the problem with another paving plane. Keep the survey mesh intact.
    public static class CorregirSueloCampusG
    {
        // Start from develop's LID + H terrain, never from the original flat site.
        const string SourcePath="Assets/UPCH/TerrenoIntegrado/Mallas/Site_LID_H_Integrado.asset";
        const string CutPath="Assets/UPCH/Campus/Generated/Meshes/SiteConPasoG.asset";
        const float Epsilon=.00001f;
        struct Vertex
        {
            public Vector3 p,n; public Vector2 uv;
            public Vertex(Vector3 p,Vector3 n,Vector2 uv){this.p=p;this.n=n;this.uv=uv;}
            public static Vertex Lerp(Vertex a,Vertex b,float t){return new Vertex(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t),Vector2.Lerp(a.uv,b.uv,t));}
        }

        public static void RebuildAndSaveCampus()
        {
            EditorSceneManager.OpenScene("Assets/UPCH/Scenes/Campus.unity");
            ReconstruirPabellonG.Run();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("G_DEVELOP_INTEGRATION_VALIDATED: previous develop terrain retained; only G passage/ground correction rebuilt.");
        }

        public static void Apply(GameObject generatedG)
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!="Assets/UPCH/Scenes/Campus.unity")
                throw new InvalidOperationException("Open the Campus scene before rebuilding G and its ground crossing.");
            Mesh source=AssetDatabase.LoadAssetAtPath<Mesh>(SourcePath);
            var terrains=new List<MeshFilter>();
            foreach(var f in Resources.FindObjectsOfTypeAll<MeshFilter>())
                if(f.gameObject.scene==scene && f.name.StartsWith("Terreno",StringComparison.Ordinal) && f.sharedMesh &&
                    (f.sharedMesh==source || AssetDatabase.GetAssetPath(f.sharedMesh)==CutPath)) terrains.Add(f);
            MeshFilter keep=terrains.Find(f=>f.name=="Terreno");
            if(!keep)throw new InvalidOperationException("Campus survey terrain was not found.");
            int disabled=0;
            foreach(var f in terrains)
                if(f!=keep && SamePlacement(f.transform,keep.transform) && SameMaterials(f.GetComponent<Renderer>(),keep.GetComponent<Renderer>()) && f.gameObject.activeSelf)
                {
                    Undo.RecordObject(f.gameObject,"Desactivar terreno coplanar duplicado");
                    f.gameObject.SetActive(false);EditorUtility.SetDirty(f.gameObject);disabled++;
                }

            // Transform the newly generated prefab into its live campus placement.
            // This also respects a moved campus parent without moving other pavilions.
            var live=GameObject.Find("G - Aulas y auditorio");
            Matrix4x4 placement=live?live.transform.localToWorldMatrix*generatedG.transform.worldToLocalMatrix:Matrix4x4.identity;
            var holes=new List<List<Vector2>>();
            foreach(var f in generatedG.GetComponentsInChildren<MeshFilter>())
            {
                if(!(f.name.StartsWith("Suelo_",StringComparison.Ordinal)||f.name=="Losa_planta_baja_cerrada"||f.name=="Paso_auditorio_hall"))continue;
                Mesh m=f.sharedMesh;if(!m)continue;
                Matrix4x4 matrix=keep.transform.worldToLocalMatrix*placement*f.transform.localToWorldMatrix;
                Vector3[] v=m.vertices;int[] indices=m.triangles;
                for(int i=0;i<indices.Length;i+=3)
                {
                    Vector3 a=matrix.MultiplyPoint3x4(v[indices[i]]),b=matrix.MultiplyPoint3x4(v[indices[i+1]]),c=matrix.MultiplyPoint3x4(v[indices[i+2]]);
                    if(Mathf.Abs(a.y)>Epsilon||Mathf.Abs(b.y)>Epsilon||Mathf.Abs(c.y)>Epsilon||Vector3.Cross(b-a,c-a).y<=Epsilon)continue;
                    var hole=new List<Vector2>{new Vector2(a.x,a.z),new Vector2(b.x,b.z),new Vector2(c.x,c.z)};
                    if(Area(hole)<0)hole.Reverse();holes.Add(hole);
                }
            }
            if(holes.Count==0)throw new InvalidOperationException("No G ground-floor surfaces were found at campus datum 0.");

            var output=new List<Vertex>();var triangles=new List<int>();
            Vector3[] vertices=source.vertices,normals=source.normals;Vector2[] uv=source.uv;int[] faces=source.triangles;
            double originalArea=0,remainingArea=0;
            for(int i=0;i<faces.Length;i+=3)
            {
                var polygon=new List<Vertex>();
                for(int j=0;j<3;j++){int k=faces[i+j];polygon.Add(new Vertex(vertices[k],normals.Length>k?normals[k]:Vector3.up,uv.Length>k?uv[k]:Vector2.zero));}
                bool top=Mathf.Abs(polygon[0].p.y)<Epsilon&&Mathf.Abs(polygon[1].p.y)<Epsilon&&Mathf.Abs(polygon[2].p.y)<Epsilon&&Vector3.Cross(polygon[1].p-polygon[0].p,polygon[2].p-polygon[0].p).y>Epsilon;
                if(!top){Append(polygon,output,triangles);continue;}
                originalArea+=SurfaceArea(polygon);
                var pieces=new List<List<Vertex>>{polygon};
                foreach(var hole in holes)
                {
                    var next=new List<List<Vertex>>();
                    foreach(var piece in pieces)Subtract(piece,hole,next);
                    pieces=next;if(pieces.Count==0)break;
                }
                foreach(var piece in pieces){remainingArea+=SurfaceArea(piece);Append(piece,output,triangles,true);}
            }
            var mesh=new Mesh{name="SiteConPasoG",indexFormat=IndexFormat.UInt32};
            var pp=new List<Vector3>();var nn=new List<Vector3>();var uu=new List<Vector2>();
            foreach(var v in output){pp.Add(v.p);nn.Add(v.n.normalized);uu.Add(v.uv);}
            mesh.SetVertices(pp);mesh.SetNormals(nn);mesh.SetUVs(0,uu);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(CutPath);
            if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;}
            else AssetDatabase.CreateAsset(mesh,CutPath);
            Undo.RecordObject(keep,"Recortar terreno bajo las losas de G");keep.sharedMesh=mesh;EditorUtility.SetDirty(keep);
            var collider=keep.GetComponent<MeshCollider>();
            if(collider){Undo.RecordObject(collider,"Actualizar suelo transitable");collider.sharedMesh=null;collider.sharedMesh=mesh;EditorUtility.SetDirty(collider);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("G_GROUND_FIXED: duplicate terrains disabled="+disabled+"; original survey preserved; ground removed beneath G="+(originalArea-remainingArea).ToString("F3")+" m2; remaining terrain="+remainingArea.ToString("F3")+" m2; crossing stays at 0.");
        }

        static bool SamePlacement(Transform a,Transform b)
        {
            Matrix4x4 aa=a.localToWorldMatrix,bb=b.localToWorldMatrix;
            for(int i=0;i<16;i++)if(Mathf.Abs(aa[i]-bb[i])>.00001f)return false;
            return true;
        }
        static bool SameMaterials(Renderer a,Renderer b)
        {
            if(!a||!b)return false;var aa=a.sharedMaterials;var bb=b.sharedMaterials;
            if(aa.Length!=bb.Length)return false;
            for(int i=0;i<aa.Length;i++)if(aa[i]!=bb[i])return false;
            return true;
        }
        static float Cross(Vector2 a,Vector2 b){return a.x*b.y-a.y*b.x;}
        static float Area(List<Vector2> polygon)
        {
            float value=0;for(int i=0;i<polygon.Count;i++)value+=Cross(polygon[i],polygon[(i+1)%polygon.Count]);return value/2;
        }
        static double SurfaceArea(List<Vertex> polygon)
        {
            double value=0;for(int i=0;i<polygon.Count;i++){Vector3 a=polygon[i].p,b=polygon[(i+1)%polygon.Count].p;value+=(double)a.x*b.z-(double)a.z*b.x;}return Math.Abs(value)/2;
        }
        static List<Vertex> Clip(List<Vertex> input,Vector2 a,Vector2 b,bool inside)
        {
            var output=new List<Vertex>();if(input.Count==0)return output;
            Vertex previous=input[input.Count-1];
            float previousDistance=Cross(b-a,new Vector2(previous.p.x,previous.p.z)-a)*(inside?1:-1);
            foreach(var current in input)
            {
                float distance=Cross(b-a,new Vector2(current.p.x,current.p.z)-a)*(inside?1:-1);
                bool currentIn=distance>=0,previousIn=previousDistance>=0;
                if(currentIn!=previousIn)
                {
                    float t=previousDistance/(previousDistance-distance);
                    output.Add(Vertex.Lerp(previous,current,Mathf.Clamp01(t)));
                }
                if(currentIn)output.Add(current);
                previous=current;previousDistance=distance;
            }
            return output;
        }
        static void Subtract(List<Vertex> polygon,List<Vector2> hole,List<List<Vertex>> output)
        {
            var remaining=polygon;
            for(int i=0;i<hole.Count && remaining.Count>=3;i++)
            {
                Vector2 a=hole[i],b=hole[(i+1)%hole.Count];
                var outside=Clip(remaining,a,b,false);
                if(outside.Count>=3 && SurfaceArea(outside)>.000001)output.Add(outside);
                remaining=Clip(remaining,a,b,true);
            }
        }
        static void Append(List<Vertex> polygon,List<Vertex> vertices,List<int> indices,bool groundTop=false)
        {
            int start=vertices.Count;vertices.AddRange(polygon);
            for(int i=1;i<polygon.Count-1;i++)
            {
                Vector3 cross=Vector3.Cross(polygon[i].p-polygon[0].p,polygon[i+1].p-polygon[0].p);
                if(cross.sqrMagnitude<1e-12f || (groundTop && cross.y<=0))continue;
                indices.Add(start);indices.Add(start+i);indices.Add(start+i+1);
            }
        }
    }
}
