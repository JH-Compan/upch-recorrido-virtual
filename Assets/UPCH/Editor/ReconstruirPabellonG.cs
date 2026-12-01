using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UPCH.Campus.Editor
{
    // Dimensions and room programme: 06. AULAS AUDITORIO 2025, A-01..A-04.
    // Model coordinates follow the drawing: classroom wing east, auditorium west.
    public static class ReconstruirPabellonG
    {
        const string PathG = "Assets/UPCH/Campus/Generated/Buildings/G.prefab";
        const string Art = "Assets/UPCH/Arte/Edificios/G/";
        const float ClassroomWidth = 19.56f, Depth = 20.76f, H = 3.55f;
        static Material concrete, brick, glass, dark, metal, wood, floor, leaf;
        const float AuditoriumRoof = 9.95f;
        const float BathRear = -13.95f;
        static readonly Rect Atrium = Rect.MinMaxRect(-4.50f,-1.25f,-1.30f,1.40f);

        [MenuItem("Tools/UPCH/Construir G - aulas y auditorio")]
        public static void Run()
        {
            concrete = Material("G_Concreto", new Color(.78f,.79f,.77f), "Concreto_G.png");
            brick = Material("G_Ladrillo", Color.white, "Ladrillo_G.png");
            glass = Material("G_Vidrio",new Color(.40f,.48f,.48f,.42f));
            dark = Material("G_Vidrio_oscuro",new Color(.16f,.21f,.22f,.68f));
            metal = Material("G_Acero",new Color(.48f,.50f,.49f));
            wood = Material("G_Carpinteria",new Color(.37f,.17f,.075f));
            floor = Material("G_Pavimento",new Color(.53f,.53f,.49f));
            leaf = Material("G_Setos",new Color(.14f,.25f,.09f));
            GameObject asset = PrefabUtility.LoadPrefabContents(PathG);
            try
            {
                for(int i=asset.transform.childCount-1;i>=0;i--) UnityEngine.Object.DestroyImmediate(asset.transform.GetChild(i).gameObject);
                foreach(var c in asset.GetComponents<Component>()) if(!(c is Transform)) UnityEngine.Object.DestroyImmediate(c);
                Transform root = Group(asset.transform,"G_Aulas_Auditorio_A01_A04");
                // Original mass: rectangular classrooms at positive campus Z,
                // polygonal auditorium at negative Z. Reflect the paper's downward
                // page axis in the primitive helpers, then rotate into survey axes.
                // The south approach still faces +X, toward Parque central.
                root.localRotation = Quaternion.Euler(0,-90,0);
                // Register the 1:100 detailed plan against the U-01 campus footprint.
                // Bath west edge returns to the surveyed envelope beside Wu;
                // classroom north/south datum is the original survey break at 2.293 m.
                // Ground slab top is the campus paving datum (0), with no basement.
                root.localPosition = new Vector3(1.60f,0,2.2931f);
                BuildClassrooms(root);
                BuildCirculation(root);
                BuildAuditorium(root);
                BuildExterior(root);
                PrefabUtility.SaveAsPrefabAsset(asset,PathG);
                AssetDatabase.SaveAssets();
                Debug.Log("G_CORRECTED_1130: ground at 0; measured 22.72m auditorium width, open protected atrium, Wu passage restored, classrooms 19.56x20.76m; entry +X.");
                var inst=GameObject.Find("G - Aulas y auditorio");
                if(inst && SceneView.lastActiveSceneView)
                {
                    SceneView.lastActiveSceneView.in2DMode=false;
                    SceneView.lastActiveSceneView.orthographic=false;
                    SceneView.lastActiveSceneView.LookAt(inst.transform.position+new Vector3(4,4,0),Quaternion.Euler(24,-90,0),25);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(asset); }
        }

        static Material Material(string name,Color color,string texture=null)
        {
            string path=Art+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = !m;
            if(created) m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
            m.SetColor("_BaseColor",color);
            bool isGlass = name.Contains("Vidrio");
            m.SetFloat("_Smoothness",isGlass?.88f:.20f);
            m.SetFloat("_Surface",isGlass?1:0);
            m.SetFloat("_SrcBlend",isGlass?5:1);
            m.SetFloat("_DstBlend",isGlass?10:0);
            m.SetFloat("_SrcBlendAlpha",1);
            m.SetFloat("_DstBlendAlpha",isGlass?10:0);
            m.SetFloat("_ZWrite",isGlass?0:1);
            if(isGlass) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType",isGlass?"Transparent":"Opaque");
            m.renderQueue=isGlass?3000:2000;
            m.SetShaderPassEnabled("ShadowCaster",!isGlass);
            m.SetFloat("_Metallic",name.Contains("Vidrio")?.22f:0);
            if(texture!=null)
            {
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+texture));
                m.SetTextureScale("_BaseMap",Vector2.one);
            }
            if(created)AssetDatabase.CreateAsset(m,path); else EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildClassrooms(Transform root)
        {
            float[] levels={0,H,2*H};
            for(int n=0;n<levels.Length;n++)
            {
                float y=levels[n], height=H;
                Transform p=Group(root,"Piso_"+(n+1)+"_NPT_"+y.ToString("F2"));
                // Three non-overlapping strips form the slab and leave the stair/lift core open.
                if(n==0) Box(p,"Losa_planta_baja_cerrada",new Vector3(ClassroomWidth/2,y-.10f,0),new Vector3(ClassroomWidth,.20f,Depth),floor,true);
                else FloorWithCore(p,y);
                Facade(p,y,height,-Depth/2,n);
                Facade(p,y,height,Depth/2,n);
                EndElevation(p,y,height,n);
                ClassroomRooms(p,y,n+1);
                Wall(p,"Cierre_lateral_aulas_norte",new Vector2(0,-Depth/2),new Vector2(0,-2),y,H,concrete);
                Wall(p,"Cierre_lateral_aulas_sur",new Vector2(0,2),new Vector2(0,Depth/2),y,H,concrete);
            }
            Box(root,"Cubierta_aulas_cerrada",new Vector3(ClassroomWidth/2,3*H-.10f,0),new Vector3(ClassroomWidth,.20f,Depth),concrete,true);
            RoofRails(root,new Vector2(0,-Depth/2),new Vector2(ClassroomWidth,-Depth/2),3*H);
            RoofRails(root,new Vector2(0,Depth/2),new Vector2(ClassroomWidth,Depth/2),3*H);
            RoofRails(root,new Vector2(ClassroomWidth,-Depth/2),new Vector2(ClassroomWidth,Depth/2),3*H);
        }

        static void FloorWithCore(Transform p,float y)
        {
            const float x0=15.15f,z0=-1.78f,z1=1.78f;
            Box(p,"Losa_norte",new Vector3(ClassroomWidth/2,y-.10f,(-Depth/2-3.35f)/2),new Vector3(ClassroomWidth,.20f,Depth/2-3.35f),floor,true);
            Box(p,"Losa_norte_borde_ascensor",new Vector3(9.0f,y-.10f,(-3.35f+z0)/2),new Vector3(18.0f,.20f,z0+3.35f),floor,true);
            Box(p,"Losa_norte_borde_testero",new Vector3(19.505f,y-.10f,(-3.35f+z0)/2),new Vector3(.11f,.20f,z0+3.35f),floor,true);
            Box(p,"Losa_sur",new Vector3(ClassroomWidth/2,y-.10f,(Depth/2+z1)/2),new Vector3(ClassroomWidth,.20f,Depth/2-z1),floor,true);
            Box(p,"Losa_corredor",new Vector3(x0/2,y-.10f,0),new Vector3(x0,.20f,z1-z0),floor,true);
        }

        static void Facade(Transform p,float y,float height,float z,int level)
        {
            float bay=ClassroomWidth/4;
            for(int i=0;i<4;i++)
            {
                float x=bay*(i+.5f), width=bay-.25f;
                Band(p,"Antepecho_ladrillo",x,z,y,.76f,width,brick);
                Band(p,"Ventana_principal",x,z,y+.76f,.88f,width,glass);
                Band(p,"Franja_ladrillo",x,z,y+1.64f,height-2.45f,width,brick);
                Band(p,"Ventana_alta",x,z,y+height-.81f,.56f,width,glass);
                Band(p,"Dintel_concreto",x,z,y+height-.25f,.25f,width,concrete);
                foreach(float v in new[]{.76f,1.64f,height-.81f,height-.25f})
                    Box(p,"Marco_horizontal",new Vector3(x,y+v,z),new Vector3(width,.035f,.23f),metal,false);
                for(int j=1;j<5;j++)
                {
                    Box(p,"Montante_ventanas",new Vector3(bay*i+.125f+width*j/5,y+1.20f,z),new Vector3(.035f,.88f,.24f),metal,false);
                    Box(p,"Montante_ventanas_altas",new Vector3(bay*i+.125f+width*j/5,y+height-.53f,z),new Vector3(.035f,.56f,.24f),metal,false);
                }
            }
            for(int i=0;i<=4;i++)
                Box(p,"Pilar_concreto_visto",new Vector3(i*bay,y+height/2,z),new Vector3(.25f,height,.44f),concrete,true);
        }

        static void Band(Transform p,string name,float x,float z,float y,float h,float width,Material m)
        { Box(p,name,new Vector3(x,y+h/2,z),new Vector3(width,h,.20f),m==brick?BrickAtScale(width,h):m,m!=glass); }

        static void EndElevation(Transform p,float y,float height,int level)
        {
            float bay=Depth/6;
            for(int i=0;i<6;i++)
            {
                float z=-Depth/2+bay*(i+.5f);
                Box(p,"Testero_ladrillo_inferior",new Vector3(ClassroomWidth,y+.45f,z),new Vector3(.20f,.90f,bay-.20f),BrickAtScale(bay-.20f,.90f),true);
                Box(p,"Testero_ventana",new Vector3(ClassroomWidth,y+1.35f,z),new Vector3(.20f,.90f,bay-.20f),glass,false);
                Box(p,"Testero_ladrillo_superior",new Vector3(ClassroomWidth,y+(1.80f+height)/2,z),new Vector3(.20f,height-1.80f,bay-.20f),BrickAtScale(bay-.20f,height-1.80f),true);
            }
            for(int i=0;i<=6;i++)
                Box(p,"Aleta_vertical_testero",new Vector3(ClassroomWidth,y+height/2,-Depth/2+bay*i),new Vector3(.55f,height,.20f),concrete,true);
        }

        static void ClassroomRooms(Transform p,float y,int level)
        {
            // A-02: 104/106 north, 103/105 south. A-03: three rooms on each side.
            // A-04: 302/304/306 north, 303/305/307 south, plus 301 in the hall return.
            float[] north=level==1?new[]{0f,8.86f,19.56f}:level==3?new[]{0f,11.68f,19.56f}:new[]{0f,6.0f,12.0f,19.56f};
            float[] south=level==1?new[]{0f,9.9f,19.56f}:new[]{0f,4.89f,9.78f,19.56f};
            Rooms(p,y,level,north,-10.25f,-2.0f,true);
            Rooms(p,y,level,south,2.0f,10.25f,false);
            if(level<3) Stair(p,"Escalera_1_aulas",17.2f,0,y,H,1.08f,2.90f);
            else RoofRails(p,new Vector2(15.15f,-1.78f),new Vector2(19.40f,-1.78f),y);
            Lift(p,"Ascensor_aulas",18.72f,-2.65f,y,H);
            CeilingLights(p,y,0,19.56f,0);
        }

        static void Rooms(Transform p,float y,int level,float[] xs,float za,float zb,bool north)
        {
            float corridor=north?zb:za;
            for(int r=0;r<xs.Length-1;r++)
            {
                float a=xs[r],b=xs[r+1];
                Wall(p,"Tabique_corredor_puerta_aula",new Vector2(a,corridor),new Vector2(b,corridor),y,H,concrete,Mathf.Min(1.35f/(b-a),.5f),1.35f);
                if(r>0) Wall(p,"Division_aulas",new Vector2(a,za),new Vector2(a,zb),y,H,concrete);
                Transform room=Group(p,"Aula_G"+level+"_"+(north?"norte_":"sur_")+r);
                for(int row=0;row<5;row++)
                    for(int col=0;col<Mathf.FloorToInt((b-a-1.4f)/.80f);col++)
                        Seat(room,new Vector3(a+.75f+col*.80f,y,za+1.0f+row*1.23f),true);
                Box(room,"Mesa_docente",new Vector3(north&&r==xs.Length-2?b-2.7f:b-.80f,y+.76f,zb-.75f),new Vector3(1.2f,.07f,.65f),wood,true);
                Box(room,"Pizarra",new Vector3((a+b)/2,y+1.65f,north?za+.13f:zb-.13f),new Vector3(Mathf.Min(3,b-a-.5f),1.1f,.045f),concrete,false);
            }
        }

        // Plan stairwell and deliberate atrium stay open; all remaining slabs
        // are tessellated once so no coplanar duplicate pieces can vibrate.
        static void GridSlab(Transform p,string name,float y,Rect bounds,params Rect[] openings)
        {
            var xs=new SortedSet<float>{bounds.xMin,bounds.xMax};
            var zs=new SortedSet<float>{bounds.yMin,bounds.yMax};
            foreach(var r in openings){xs.Add(r.xMin);xs.Add(r.xMax);zs.Add(r.yMin);zs.Add(r.yMax);}
            var xx=new List<float>(xs);var zz=new List<float>(zs);
            for(int i=0;i<xx.Count-1;i++)for(int j=0;j<zz.Count-1;j++)
            {
                var c=new Vector2((xx[i]+xx[i+1])/2,(zz[j]+zz[j+1])/2);
                bool skip=false;foreach(var r in openings)if(r.Contains(c))skip=true;
                if(skip||!bounds.Contains(c))continue;
                Box(p,name,new Vector3(c.x,y-.10f,c.y),new Vector3(xx[i+1]-xx[i],.20f,zz[j+1]-zz[j]),floor,true);
            }
        }

        static void BuildCirculation(Transform root)
        {
            Rect hall=Rect.MinMaxRect(-5.65f,-8.975f,0,7.4f);
            Rect stair=Rect.MinMaxRect(-5.43f,-6.43f,-.77f,-2.07f);
            for(int l=0;l<3;l++)
            {
                float y=l*H;
                Transform p=Group(root,"Nucleo_hall_nivel_"+(l+1));
                if(l==0) GridSlab(p,"Suelo_hall_cota_cero",0,hall);
                else
                {
                    GridSlab(p,"Suelo_hall_alrededor_vacios",y,hall,Atrium,stair);
                    AtriumGuard(p,y);
                }
                Wall(p,"Cierre_hall_oeste_norte",new Vector2(-5.65f,-8.975f),new Vector2(-5.65f,-2),y,H,concrete);
                Wall(p,"Cierre_hall_oeste_sur",new Vector2(-5.65f,2),new Vector2(-5.65f,7.4f),y,H,concrete);
                if(l<2)
                {
                    GridSlab(p,"Suelo_servicios",y,Rect.MinMaxRect(-5.65f,BathRear,0,-8.975f));
                    Wall(p,"Fondo_servicios",new Vector2(-5.65f,BathRear),new Vector2(0,BathRear),y,H,concrete);
                    Wall(p,"Lateral_servicios",new Vector2(0,BathRear),new Vector2(0,-8.975f),y,H,concrete);
                    Wall(p,"Cierre_nucleo",new Vector2(-5.65f,BathRear),new Vector2(-5.65f,-8.975f),y,H,concrete);
                    Stair(p,"Escalera_2_hall",-3.1f,-4.25f,y,H,2.20f,3.8f);
                    Toilets(p,y,H);
                    // Actual narrow horizontal service windows on the Wu passage.
                    foreach(float x in new[]{-4.15f,-1.65f})
                    {
                        Box(p,"Ventana_alta_servicios",new Vector3(x,y+2.5f,BathRear-.115f),new Vector3(1.25f,.44f,.035f),dark,false);
                        Box(p,"Marco_ventana_servicios",new Vector3(x,y+2.75f,BathRear-.13f),new Vector3(1.30f,.035f,.045f),metal,false);
                    }
                }
                else Wall(p,"Cierre_superior_nucleo",new Vector2(-5.65f,-8.975f),new Vector2(0,-8.975f),y,H,concrete);
                if(l==0)
                {
                    Wall(p,"Puerta_principal_retranqueada",new Vector2(-5.65f,5.15f),new Vector2(0,5.15f),0,3.15f,concrete,.5f,3.6f);
                    UnityEngine.Object.DestroyImmediate(p.Find("Puerta_principal_retranqueada_hoja").gameObject);
                    foreach(float x in new[]{-4.60f,-1.05f})
                        Box(p,"Hoja_vidrio_acceso_abierta",new Vector3(x,1.15f,4.70f),new Vector3(.045f,2.3f,.85f),dark,false);
                    Box(p,"Viga_frontal_portico",new Vector3(-2.825f,3.35f,7.4f),new Vector3(5.65f,.40f,.42f),concrete,true);
                    Box(p,"Techo_portico",new Vector3(-2.825f,3.10f,6.275f),new Vector3(5.35f,.10f,2.25f),concrete,true);
                }
                else HallGlazing(p,y);
                foreach(float x in new[]{-5.65f,0})
                    Box(p,"Pilar_hall",new Vector3(x,y+H/2,7.4f),new Vector3(.30f,H,.45f),concrete,true);
            }
            GridSlab(root,"Cubierta_hall_patio_abierto",3*H,hall,Atrium);
            AtriumGuard(root,3*H);
            GridSlab(root,"Cubierta_SSHH_NTT_7.10",2*H,Rect.MinMaxRect(-5.65f,BathRear,0,-8.975f));
            foreach(float z in new[]{BathRear,-8.975f})RoofRails(root,new Vector2(-5.65f,z),new Vector2(0,z),2*H);
            RoofRails(root,new Vector2(-5.65f,BathRear),new Vector2(-5.65f,-8.975f),2*H);
            RoofRails(root,new Vector2(-5.65f,7.4f),new Vector2(0,7.4f),3*H);
            Transform patio=Group(root,"Patio_central_abierto_sin_sotano_3.20x2.65m");
            foreach(float z in new[]{Atrium.yMin,Atrium.yMax})
                Box(patio,"Borde_jardin",new Vector3(Atrium.center.x,.12f,z),new Vector3(Atrium.width,.24f,.10f),concrete,true);
            foreach(float x in new[]{Atrium.xMin,Atrium.xMax})
                Box(patio,"Borde_jardin",new Vector3(x,.12f,Atrium.center.y),new Vector3(.10f,.24f,Atrium.height),concrete,true);
            Box(patio,"Tierra_patio",new Vector3(Atrium.center.x,.015f,Atrium.center.y),new Vector3(Atrium.width-.12f,.025f,Atrium.height-.12f),leaf,false);
            for(int i=0;i<6;i++)Shrub(patio,new Vector3(-4.05f+(i%3)*1.0f,.25f,-.65f+(i/3)*1.3f),.68f);
        }

        static void AtriumGuard(Transform p,float y)
        {
            Rail(p,new Vector3(Atrium.xMin,y,Atrium.yMin),new Vector3(Atrium.xMax,y,Atrium.yMin));
            Rail(p,new Vector3(Atrium.xMin,y,Atrium.yMax),new Vector3(Atrium.xMax,y,Atrium.yMax));
            Rail(p,new Vector3(Atrium.xMin,y,Atrium.yMin),new Vector3(Atrium.xMin,y,Atrium.yMax));
            Rail(p,new Vector3(Atrium.xMax,y,Atrium.yMin),new Vector3(Atrium.xMax,y,Atrium.yMax));
        }

        static void HallGlazing(Transform p,float y)
        {
            const float width=5.35f, bottom=.45f, top=H-.25f;
            Box(p,"Antepecho_concreto_hall",new Vector3(-2.825f,y+bottom/2,7.4f),new Vector3(width,bottom,.24f),concrete,true);
            Box(p,"Dintel_concreto_hall",new Vector3(-2.825f,y+(top+H)/2,7.4f),new Vector3(width,H-top,.24f),concrete,true);
            Box(p,"Vidrio_hall_enmarcado",new Vector3(-2.825f,y+(bottom+top)/2,7.4f),new Vector3(width,top-bottom,.10f),dark,false);
            foreach(float x in new[]{-5.48f,-2.825f,-.17f})
                Box(p,"Marco_vertical_hall",new Vector3(x,y+(bottom+top)/2,7.465f),new Vector3(.045f,top-bottom,.045f),metal,false);
            foreach(float h in new[]{bottom,top})
                Box(p,"Marco_horizontal_hall",new Vector3(-2.825f,y+h,7.465f),new Vector3(width,.045f,.045f),metal,false);
        }

        static void Toilets(Transform p,float y,float h)
        {
            Wall(p,"Division_SSHH",new Vector2(-5.5f,-11.45f),new Vector2(-.15f,-11.45f),y,h,concrete);
            Wall(p,"Acceso_SSHH",new Vector2(-5.5f,-8.98f),new Vector2(-.15f,-8.98f),y,h,concrete,.8f,.95f);
            for(int i=0;i<4;i++)
            {
                float z=-13.55f+i*.90f;
                Box(p,"Cabina_SSHH",new Vector3(-4.0f,y+1.05f,z),new Vector3(1.25f,2.10f,.065f),concrete,true);
                Box(p,"Inodoro",new Vector3(-4.8f,y+.24f,z+.35f),new Vector3(.42f,.48f,.63f),concrete,true);
                Box(p,"Lavatorio",new Vector3(-.6f,y+.85f,z+.35f),new Vector3(.42f,.16f,.45f),concrete,true);
            }
        }

        // A-04 vector wall centre-lines converted at 72/2.54 points per metre.
        // The former 25.40 m auditorium width was excessive; actual main corners
        // are 22.72 m apart. Keep the stage neck, chamfers and 2.45 m hall link.
        static readonly Vector2[] Theatre={
            new Vector2(-26.97f,-4.10f),new Vector2(-23.28f,-5.49f),
            new Vector2(-22.89f,-5.49f),new Vector2(-22.89f,-7.34f),
            new Vector2(-10.81f,-11.36f),new Vector2(-8.09f,-5.49f),
            new Vector2(-8.09f,5.49f),new Vector2(-10.81f,11.36f),
            new Vector2(-22.89f,7.34f),new Vector2(-22.89f,5.49f),
            new Vector2(-23.28f,5.49f),new Vector2(-26.97f,4.10f)};
        static void BuildAuditorium(Transform root)
        {
            Transform p=Group(root,"Auditorio_y_anfiteatros_poligonales");
            Polygon(p,"Suelo_anfiteatros",Theatre,-.20f,0,floor);
            Polygon(p,"Entrepiso_auditorio",Theatre,3.35f,3.55f,floor);
            Polygon(p,"Cubierta_auditorio",Theatre,AuditoriumRoof-.20f,AuditoriumRoof,concrete);
            for(int i=0;i<Theatre.Length;i++)
            {
                Vector2 a=Theatre[i],b=Theatre[(i+1)%Theatre.Length];
                bool entry=i==5;
                Wall(p,"Cerramiento_concreto_auditorio",a,b,0,entry?H:AuditoriumRoof,concrete,entry?.5f:-1,2.0f);
                if(entry) Wall(p,"Acceso_auditorio_segundo",a,b,H,AuditoriumRoof-H,concrete,.5f,2.0f);
                // Slim cast-concrete fins follow the plan's splayed structural grid.
                // Texture carries the formwork; no thin coplanar joint strips.
                if(i==3||i==7)
                {
                    Vector2 d=(b-a).normalized,n=new Vector2(d.y,-d.x);
                    for(float t=1.6f;t<(b-a).magnitude;t+=1.6f)
                    {
                        Vector2 q=a+d*t+n*.12f;
                        Piece(p,"Pilar_auditorio_concreto",q,0,AuditoriumRoof,.20f,.35f,concrete,Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg);
                    }
                }
                RoofRails(p,a,b,AuditoriumRoof);
            }
            Wall(p,"Separacion_anfiteatros_1_2",new Vector2(-22.89f,0),new Vector2(-8.09f,0),0,H,concrete);
            for(int half=-1;half<=1;half+=2)
            {
                for(int row=0;row<7;row++)
                {
                    float x=-19.8f+row*1.55f,top=row*.12f;
                    if(row>0)Box(p,"Grada_anfiteatro",new Vector3(x,top-.10f,half*3.4f),new Vector3(1.55f,.20f,5.5f),floor,true);
                    for(int col=0;col<6;col++) Seat(p,new Vector3(x,top,half*3.4f-2.15f+col*.85f),false,90);
                }
            }
            Box(p,"Estrado_anfiteatros",new Vector3(-22.6f,.18f,0),new Vector3(2.0f,.36f,7.2f),wood,true);
            Box(p,"Estrado_auditorio_NPT_4.27",new Vector3(-24.3f,3.91f,0),new Vector3(4.5f,.72f,7.9f),wood,true);
            for(int row=0;row<9;row++)
                for(int col=0;col<12;col++) Seat(p,new Vector3(-20.9f+row*1.25f,3.55f,-4.9f+col*.88f),false,90);
            Box(p,"Pantalla_auditorio",new Vector3(-26.72f,6.55f,0),new Vector3(.06f,3.2f,5.6f),concrete,false);
            // Short enclosed passages attach auditorium entrances to the public hall.
            foreach(float y in new[]{0f,H})
            {
                Box(p,"Paso_auditorio_hall",new Vector3(-6.87f,y-.10f,0),new Vector3(2.44f,.20f,4.0f),floor,true);
                foreach(int side in new[]{-1,1}) Wall(p,"Muro_paso",new Vector2(-8.09f,side*2),new Vector2(-5.65f,side*2),y,H,concrete);
            }
        }

        static void BuildExterior(Transform root)
        {
            Transform p=Group(root,"Accesos_a_cota_cero_hacia_parque_central");
            // Deliberate user-requested simplification: public ground at campus 0.
            // No basement, exterior trench, six-step plinth or redundant ramp.
            // The existing campus paving is the only ground surface outside G.
            StraightStair(p,"Escalera_exterior_auditorio",new Vector3(-9.7f,0,11.7f),new Vector3(-6.9f,H,5.9f),1.25f,21);
            Box(p,"Descanso_escalera_exterior",new Vector3(-6.87f,H-.10f,5.30f),new Vector3(2.44f,.20f,1.20f),concrete,true);
            Box(p,"Galeria_al_auditorio",new Vector3(-6.87f,H-.10f,3.35f),new Vector3(2.44f,.20f,2.70f),floor,true);
            Rail(p,new Vector3(-8.09f,H,2),new Vector3(-8.09f,H,5.9f));
            Rail(p,new Vector3(-5.65f,H,2),new Vector3(-5.65f,H,5.9f));
            Lift(p,"Ascensor_exterior_accesible",-10.15f,10.60f,0,AuditoriumRoof);
            foreach(float x in new[]{3,8,13,18})
                for(int j=0;j<4;j++)Shrub(p,new Vector3(x-1.2f+j*.8f,0,11.8f),.72f);
            Box(p,"Placa_pabellon_G",new Vector3(-.12f,1.9f,7.66f),new Vector3(.24f,.33f,.035f),leaf,false);
            Sign(p,"G",new Vector3(-.12f,1.9f,7.69f),.12f);
            Box(p,"Monolito_nombre_auditorio",new Vector3(.90f,.40f,10.9f),new Vector3(1.9f,.75f,.24f),concrete,true);
            Sign(p,"AUDITORIO\nHERNAN SILVA DIAZ",new Vector3(.9f,.40f,11.035f),.048f);
        }

        static Material BrickAtScale(float width,float height)
        {
            string name="G_Ladrillo_"+Mathf.RoundToInt(width*100)+"x"+Mathf.RoundToInt(height*100);
            var m=Material(name,Color.white,"Ladrillo_G.png");
            // Texture is four 24cm bricks by sixteen 7cm courses.
            m.SetTextureScale("_BaseMap",new Vector2(width/.96f,height/1.12f));
            return m;
        }

        static void Shrub(Transform p,Vector3 at,float size)
        {
            for(int i=0;i<3;i++)
            {
                var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Follaje_seto";g.transform.SetParent(p,false);
                g.transform.localPosition=new Vector3(at.x+(i-1)*size*.23f,at.y+size*.4f,-at.z);
                g.transform.localScale=new Vector3(size*.75f,size*(.75f+i*.08f),size*.8f);
                g.GetComponent<Renderer>().sharedMaterial=leaf;
                UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            }
        }

        static void Wall(Transform p,string name,Vector2 a,Vector2 b,float y,float height,Material mat,float doorT=-1,float doorWidth=1.0f)
        {
            Vector2 v=b-a;float length=v.magnitude;Vector2 dir=v/length;float yaw=Mathf.Atan2(dir.x,dir.y)*Mathf.Rad2Deg;
            if(doorT<0){Piece(p,name,(a+b)/2,y,height,length,.20f,mat,yaw);return;}
            float center=length*doorT,left=Mathf.Max(0,center-doorWidth/2),right=Mathf.Min(length,center+doorWidth/2);
            if(left>.01f)Piece(p,name+"_izq",a+dir*left/2,y,height,left,.20f,mat,yaw);
            if(right<length-.01f)Piece(p,name+"_der",a+dir*(right+(length-right)/2),y,height,length-right,.20f,mat,yaw);
            float dh=Mathf.Min(2.30f,height-.15f);Vector2 c=a+dir*center;
            Piece(p,name+"_dintel",c,y+dh,height-dh,doorWidth,.20f,mat,yaw);
            Piece(p,name+"_hoja",c,y,dh,doorWidth-.04f,.045f,wood,yaw,false);
            foreach(int s in new[]{-1,1})
            {
                Vector2 post=c+dir*s*doorWidth/2;
                Box(p,name+"_marco",new Vector3(post.x,y+dh/2,post.y),new Vector3(.05f,dh,.05f),metal,false);
            }
        }

        static void Piece(Transform p,string name,Vector2 c,float y,float h,float length,float thick,Material mat,float yaw,bool collision=true)
        { Box(p,name,new Vector3(c.x,y+h/2,c.y),new Vector3(thick,h,length),mat,collision,yaw); }

        static void Stair(Transform p,string name,float cx,float cz,float y,float rise,float lane,float run)
        {
            int count=Mathf.CeilToInt(rise/.18f);if(count%2!=0)count++;int half=count/2;
            for(int i=0;i<half;i++)
            {
                float h=(i+1)*rise/count,t=run/half;
                Box(p,name+"_ida",new Vector3(cx-lane*.55f,y+h/2,cz-run/2+t*(i+.5f)),new Vector3(lane,h,t),concrete,true);
                Box(p,name+"_vuelta",new Vector3(cx+lane*.55f,y+rise/2+h/2,cz+run/2-t*(i+.5f)),new Vector3(lane,h,t),concrete,true);
            }
            Box(p,name+"_descanso",new Vector3(cx,y+rise/2-.08f,cz+run/2+.14f),new Vector3(lane*2.1f,.16f,.28f),concrete,true);
            Box(p,name+"_llegada",new Vector3(cx,y+rise-.08f,cz-run/2-.14f),new Vector3(lane*2.1f,.16f,.28f),concrete,true);
            Rail(p,new Vector3(cx-lane*1.05f,y,cz-run/2),new Vector3(cx-lane*1.05f,y+rise/2,cz+run/2));
            Rail(p,new Vector3(cx+lane*1.05f,y+rise/2,cz+run/2),new Vector3(cx+lane*1.05f,y+rise,cz-run/2));
        }

        static void StraightStair(Transform p,string name,Vector3 start,Vector3 end,float width,int count)
        {
            Vector3 delta=end-start,flat=new Vector3(delta.x,0,delta.z);float run=flat.magnitude/count;
            RotatedBox(p,name+"_losa_inclinada",(start+end)/2-Vector3.up*.16f,new Vector3(width,.20f,delta.magnitude),concrete,true,Quaternion.LookRotation(delta));
            for(int i=0;i<count;i++)
            {
                Vector3 c=start+flat*((i+.5f)/count);float h=delta.y*(i+1)/count;
                Box(p,name+"_peldaño",new Vector3(c.x,start.y+h-.10f,c.z),new Vector3(width,.20f,run),concrete,true,Mathf.Atan2(flat.x,flat.z)*Mathf.Rad2Deg);
            }
            Rail(p,start+Vector3.right*(width/2),end+Vector3.right*(width/2));
            Rail(p,start-Vector3.right*(width/2),end-Vector3.right*(width/2));
        }

        static void Lift(Transform p,string name,float x,float z,float y,float height)
        {
            foreach(int sx in new[]{-1,1}) foreach(int sz in new[]{-1,1})
                Box(p,name+"_pilar",new Vector3(x+sx*.64f,y+height/2,z+sz*.66f),new Vector3(.075f,height,.075f),metal,true);
            foreach(int sx in new[]{-1,1})
                Box(p,name+"_cerramiento_vidrio",new Vector3(x+sx*.64f,y+height/2,z),new Vector3(.045f,height,1.25f),glass,false);
            Box(p,name+"_fondo",new Vector3(x,y+height/2,z-.66f),new Vector3(1.25f,height,.045f),glass,false);
            Box(p,name+"_cabina_suelo",new Vector3(x,y+.04f,z),new Vector3(1.20f,.08f,1.20f),metal,true);
            Box(p,name+"_cubierta",new Vector3(x,y+height,z),new Vector3(1.35f,.10f,1.40f),metal,true);
            Box(p,name+"_puerta",new Vector3(x,y+1.1f,z+.66f),new Vector3(1.2f,2.2f,.045f),metal,true);
        }

        static void Ramp(Transform p,Vector3 a,Vector3 b,float width)
        {
            Vector3 delta=b-a;
            RotatedBox(p,"Rampa_accesible",(a+b)/2-Vector3.up*.08f,new Vector3(width,.16f,delta.magnitude),concrete,true,Quaternion.LookRotation(delta));
            Rail(p,a+Vector3.right*width/2,b+Vector3.right*width/2);
            Rail(p,a-Vector3.right*width/2,b-Vector3.right*width/2);
        }

        static void RoofRails(Transform p,Vector2 a,Vector2 b,float y)
        { Rail(p,new Vector3(a.x,y,a.y),new Vector3(b.x,y,b.y)); }
        static void Rail(Transform p,Vector3 a,Vector3 b)
        {
            Vector3 delta=b-a;int posts=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/1.25f));
            for(int i=0;i<=posts;i++) Box(p,"Baranda_poste",Vector3.Lerp(a,b,i/(float)posts)+Vector3.up*.48f,new Vector3(.045f,.96f,.045f),metal,false);
            foreach(float h in new[]{.48f,.96f}) RotatedBox(p,"Baranda_horizontal",(a+b)/2+Vector3.up*h,new Vector3(.04f,.04f,delta.magnitude),metal,false,Quaternion.LookRotation(delta));
        }

        static void Seat(Transform p,Vector3 at,bool desk,float yaw=0)
        {
            Transform seat=Group(p,desk?"Pupitre_aula":"Butaca_auditorio");seat.localPosition=new Vector3(at.x,at.y,-at.z);seat.localRotation=Quaternion.Euler(0,-yaw,0);
            Box(seat,"Asiento",new Vector3(0,.45f,0),new Vector3(.46f,.09f,.45f),wood,true);
            Box(seat,"Respaldo",new Vector3(0,.74f,.20f),new Vector3(.46f,.56f,.07f),wood,false);
            foreach(float x in new[]{-.18f,.18f}) Box(seat,"Soporte",new Vector3(x,.24f,0),new Vector3(.035f,.45f,.30f),metal,false);
            if(desk)Box(seat,"Tablero",new Vector3(.16f,.76f,-.20f),new Vector3(.42f,.045f,.34f),wood,true);
        }
        static void CeilingLights(Transform p,float y,float x0,float x1,float z)
        { for(float x=x0+2;x<x1;x+=3.5f) Box(p,"Luminaria_corredor",new Vector3(x,y+H-.23f,z),new Vector3(.24f,.05f,1.1f),concrete,false); }
        static void Sign(Transform p,string text,Vector3 at,float size)
        {
            var go=new GameObject(text);go.transform.SetParent(p,false);go.transform.localPosition=new Vector3(at.x,at.y,-at.z);go.transform.localRotation=Quaternion.identity;
            var t=go.AddComponent<TextMesh>();t.text=text;t.characterSize=size;t.fontSize=48;t.anchor=TextAnchor.MiddleCenter;t.color=text=="G"?Color.white:new Color(.1f,.12f,.10f);
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");go.GetComponent<Renderer>().sharedMaterial=t.font.material;
        }

        static void Polygon(Transform p,string name,Vector2[] poly,float bottom,float top,Material mat)
        {
            // Ear clipping supports the concave auditorium footprint without a fan across the recesses.
            int n=poly.Length;var v=new List<Vector3>();foreach(var q in poly)v.Add(new Vector3(q.x,bottom,-q.y));foreach(var q in poly)v.Add(new Vector3(q.x,top,-q.y));
            var tri=new List<int>();var ids=new List<int>();float area=0;for(int i=0;i<n;i++){ids.Add(i);Vector2 a=poly[i],b=poly[(i+1)%n];area+=a.x*b.y-a.y*b.x;}
            if(area<0)ids.Reverse();int guard=0;
            while(ids.Count>2 && guard++<1000)
            {
                bool found=false;
                for(int j=0;j<ids.Count;j++)
                {
                    int a=ids[(j+ids.Count-1)%ids.Count],b=ids[j],c=ids[(j+1)%ids.Count];
                    if(Cross(poly[b]-poly[a],poly[c]-poly[b])<=.0001f)continue;
                    bool inside=false;foreach(int k in ids) if(k!=a&&k!=b&&k!=c&&Inside(poly[k],poly[a],poly[b],poly[c])){inside=true;break;}
                    if(inside)continue;tri.AddRange(new[]{a,b,c,a+n,c+n,b+n});ids.RemoveAt(j);found=true;break;
                }
                if(!found)throw new InvalidOperationException("Cannot triangulate G auditorium");
            }
            for(int i=0;i<n;i++){int j=(i+1)%n;tri.AddRange(new[]{i,i+n,j,j,i+n,j+n});}
            for(int i=0;i<tri.Count;i+=3){int t=tri[i+1];tri[i+1]=tri[i+2];tri[i+2]=t;}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path=Art+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;}else AssetDatabase.CreateAsset(mesh,path);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));go.transform.SetParent(p,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;go.GetComponent<MeshCollider>().sharedMesh=mesh;
        }
        static float Cross(Vector2 a,Vector2 b){return a.x*b.y-a.y*b.x;}
        static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 c){return Cross(b-a,p-a)>=0&&Cross(c-b,p-b)>=0&&Cross(a-c,p-c)>=0;}
        static Transform Group(Transform p,string name){var go=new GameObject(name);go.transform.SetParent(p,false);return go.transform;}
        static void Box(Transform p,string name,Vector3 at,Vector3 size,Material mat,bool collision,float yaw=0)
        { RotatedBox(p,name,at,size,mat,collision,Quaternion.Euler(0,yaw,0)); }
        static void RotatedBox(Transform p,string name,Vector3 at,Vector3 size,Material mat,bool collision,Quaternion q)
        {
            if(size.x<=0||size.y<=0||size.z<=0)return;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(p,false);go.transform.localPosition=new Vector3(at.x,at.y,-at.z);go.transform.localRotation=new Quaternion(-q.x,-q.y,q.z,q.w);go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collision)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }
    }
}
