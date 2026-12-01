using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using FactorySafety.Campus;
using Object=UnityEngine.Object;

namespace FactorySafety.CampusEditor
{
    public static partial class CampusArtBuilder
    {
        const string Folder="Assets/FactoryCampus/Art/Authored";
        static Material navy,steel,black,teal,orange,white,red,skin,glass,hair;
        static Mesh bevel,flatCube;
        static void Setup()
        {
            Directory.CreateDirectory(Folder);
            if(flatCube==null){var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);flatCube=cube.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(cube);}
            navy=Material("PowderCoat",new Color(.045f,.11f,.18f),.25f);
            steel=Material("BrushedSteel",new Color(.5f,.57f,.62f),.75f);
            black=Material("Rubber",new Color(.018f,.026f,.035f));teal=Material("Uniform",new Color(.045f,.38f,.46f));
            orange=Material("SafetyYellow",new Color(.95f,.64f,.05f));white=Material("Reflective",new Color(.82f,.88f,.89f),.35f);
            red=Material("SafetyRed",new Color(.75f,.075f,.045f));skin=Material("WorkerSkin",new Color(.58f,.35f,.22f));
            glass=Material("DisplayGlass",new Color(.08f,.29f,.38f),.4f);hair=Material("Hair",new Color(.035f,.018f,.012f));
            bevel=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/FactoryCampus/Generated/BeveledBox.asset");
        }
        static Material Material(string name,Color color,float metallic=0)
        {
            string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.color=color;m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",metallic>0?.48f:.25f);CampusSurfaceTextures.Apply(m,name);EditorUtility.SetDirty(m);return m;
        }
        static Transform Node(string name,Transform parent,Vector3 local)
        {var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=local;return g.transform;}
        static Transform Shape(PrimitiveType type,string name,Transform parent,Vector3 local,Vector3 scale,Material material,bool collider=false)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=local;g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=material;
            if(type==PrimitiveType.Cube&&bevel!=null)g.GetComponent<MeshFilter>().sharedMesh=bevel;
            if(!collider)Object.DestroyImmediate(g.GetComponent<Collider>());return g.transform;
        }
        static Transform Box(string name,Transform p,Vector3 pos,Vector3 size,Material mat,bool collider=false)=>Shape(PrimitiveType.Cube,name,p,pos,size,mat,collider);
        static Transform Cylinder(string name,Transform p,Vector3 pos,Vector3 scale,Material mat)=>Shape(PrimitiveType.Cylinder,name,p,pos,scale,mat);
        static Transform Sphere(string name,Transform p,Vector3 pos,Vector3 scale,Material mat)=>Shape(PrimitiveType.Sphere,name,p,pos,scale,mat);
        static void Bolt(Transform p,Vector3 pos)=>Sphere("Vis inox",p,pos,Vector3.one*.026f,steel);
        static void Label(Transform p,string text,Vector3 local,float width)
        {
            var t=Node(text,p,local);var label=t.gameObject.AddComponent<TextMesh>();label.font=CampusSignBuilder.Typeface;
            label.text=text;label.fontSize=96;label.characterSize=.008f;label.anchor=TextAnchor.MiddleCenter;label.color=Color.white;
            if(t.GetComponent<Renderer>().bounds.size.x>width)label.characterSize*=width/t.GetComponent<Renderer>().bounds.size.x;
            var depth=t.gameObject.AddComponent<CampusLabel>();depth.maxDistance=4;
        }
        public static CampusDoubleDoor Doors(Transform parent,Vector3 position,bool side,string destination)
        {
            Setup();var root=Node("Double porte / "+destination,parent,Vector3.zero);root.position=position;root.rotation=Quaternion.Euler(0,side?90:0,0);
            var door=root.gameObject.AddComponent<CampusDoubleDoor>();var colliders=new List<Collider>();
            var doorGlass=Material("DoorSafetyGlass",new Color(.36f,.64f,.72f,.18f));
            doorGlass.SetFloat("_Surface",1);doorGlass.SetFloat("_SrcBlend",5);doorGlass.SetFloat("_DstBlend",10);doorGlass.SetFloat("_ZWrite",0);doorGlass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");doorGlass.renderQueue=3000;EditorUtility.SetDirty(doorGlass);
            for(int leaf=0;leaf<2;leaf++)
            {
                bool left=leaf==0;float sign=left?1:-1;
                var pivot=Node(left?"Paumelle gauche":"Paumelle droite",root,new Vector3(left?-1.81f:1.81f,0,0));
                if(left)door.left=pivot;else door.right=pivot;
                var panel=Box("Vantail stratifie",pivot,new Vector3(sign*.90f,1.54f,0),new Vector3(1.78f,3.03f,.085f),navy,true);
                panel.GetComponent<MeshFilter>().sharedMesh=flatCube;panel.GetComponent<BoxCollider>().enabled=false;colliders.Add(panel.GetComponent<Collider>());
                panel.GetComponent<Renderer>().enabled=false;
                // Four solid sections leave a real glazed opening in the door leaf.
                Box("Vantail sous vitrage",pivot,new Vector3(sign*.9f,.9075f,0),new Vector3(1.78f,1.765f,.085f),navy).GetComponent<MeshFilter>().sharedMesh=flatCube;
                Box("Vantail au dessus vitrage",pivot,new Vector3(sign*.9f,2.7325f,0),new Vector3(1.78f,.645f,.085f),navy).GetComponent<MeshFilter>().sharedMesh=flatCube;
                foreach(float x in new[]{.2925f,1.5125f})Box("Vantail montant vitrage",pivot,new Vector3(sign*x,2.1f,0),new Vector3(.565f,.62f,.085f),navy).GetComponent<MeshFilter>().sharedMesh=flatCube;
                Box("Vitrage securite transparent",pivot,new Vector3(sign*.905f,2.1f,0),new Vector3(.66f,.62f,.014f),doorGlass);
                Box("Plaque basse inox",pivot,new Vector3(sign*.905f,.3f,-.048f),new Vector3(1.65f,.5f,.018f),steel);
                Box("Plaque basse inox arriere",pivot,new Vector3(sign*.905f,.3f,.048f),new Vector3(1.65f,.5f,.018f),steel);
                foreach(float z in new[]{-.055f,.055f})
                {
                    foreach(float edge in new[]{-1f,1f})
                    {
                        Box("Cadre vitrage horizontal",pivot,new Vector3(sign*.905f,2.1f+edge*.335f,z),new Vector3(.76f,.045f,.025f),steel);
                        Box("Cadre vitrage vertical",pivot,new Vector3(sign*.905f+edge*.355f,2.1f,z),new Vector3(.045f,.67f,.025f),steel);
                    }
                    Box("Barre de poussee",pivot,new Vector3(sign*.905f,1.12f,z*2.1f),new Vector3(1.37f,.085f,.07f),steel);
                    foreach(float x in new[]{.35f,1.45f})Box("Support barre",pivot,new Vector3(sign*x,1.12f,z*1.65f),new Vector3(.06f,.13f,.08f),steel);
                }
                for(int n=0;n<3;n++)Cylinder("Paumelle",pivot,new Vector3(0,.38f+n*1.13f,0),new Vector3(.075f,.085f,.075f),steel);
                Label(pivot,"POUSSEZ",new Vector3(sign*.90f,1.54f,-.055f),.7f);
            }
            foreach(var pivot in new[]{door.left,door.right})
            {
                Box("Ferme-porte hydraulique",pivot,new Vector3(pivot==door.left?.28f:-.28f,2.92f,-.09f),new Vector3(.38f,.09f,.08f),steel);
                if(pivot==door.left)Box("Joint de recouvrement central",pivot,new Vector3(1.81f,1.54f,0),new Vector3(.045f,3.03f,.10f),black);
            }
            door.leafColliders=colliders.ToArray();return door;
        }
        public static void Locker(Transform parent,Vector3 position,int number,CampusHuman actor)
        {
            Setup();var root=Node("Casier equipe "+number,parent,position);root.localRotation=Quaternion.Euler(0,180,0);
            var collider=root.gameObject.AddComponent<BoxCollider>();collider.center=new Vector3(0,1.1f,0);collider.size=new Vector3(1.08f,2.2f,.8f);
            CampusBlenderAssets.Spawn("Locker_Carcass",root,Vector3.zero);
            var pivot=Node("Charniere porte casier",root,new Vector3(-.5f,0,-.42f));
            CampusBlenderAssets.Spawn("Locker_Door",pivot,Vector3.zero);
            Label(pivot,number.ToString("00"),new Vector3(.5f,1.58f,-.045f),.2f);
            Box("Vetement plie",root,new Vector3(0,1.56f,0),new Vector3(.65f,.15f,.45f),teal);
            Cylinder("Tringle",root,new Vector3(0,1.35f,0),new Vector3(.025f,.45f,.025f),steel).localRotation=Quaternion.Euler(0,0,90);
            var animation=root.gameObject.AddComponent<CampusLockerDoor>();animation.hinge=pivot;animation.actor=actor;animation.interactive=number==3;
        }

        public static void Console(Transform room,int id)
        {
            Setup();var g=Node("Pupitre industriel assemble",room,new Vector3(0,0,-3.2f));
            CampusBlenderAssets.Spawn("Operator_Console",g,Vector3.zero);
            Label(g,"ETAT / DIAGNOSTIC",new Vector3(-.80f,1.58f,-.40f),.72f);
            Label(g,"ARRET D'URGENCE",new Vector3(.97f,1.59f,-.40f),.55f);
            Label(g,"CONTROLE   REGLAGE   VERIFICATION",new Vector3(0,.92f,-.39f),2.2f);
            // Electrical rotary handle and lockable hasp, rather than a generic green button.
            var cabinet=Node("Sectionneur cadenassable",room,new Vector3(-3.7f,1.4f,.04f));
            var plate=Cylinder("Platine jaune",cabinet,Vector3.zero,new Vector3(.34f,.025f,.34f),orange);plate.localRotation=Quaternion.Euler(90,0,0);
            Box("Poignee rotative rouge",cabinet,new Vector3(0,0,-.05f),new Vector3(.065f,.26f,.08f),red);
            Box("Moraillon acier",room,new Vector3(-3.7f,.85f,.04f),new Vector3(.15f,.18f,.04f),steel);
            Label(room,"ISOLATION ELECTRIQUE",new Vector3(-3.7f,1.72f,.08f),.85f);
            // A real document stand holds the permit; the risk board is attached to the console.
            var stand=Node("Porte document",room,new Vector3(3.4f,0,-4.5f));
            Cylinder("Pied",stand,new Vector3(0,.6f,0),new Vector3(.05f,.6f,.05f),steel);Box("Base",stand,new Vector3(0,.04f,0),new Vector3(.5f,.08f,.5f),black);
            Box("Planche permis",stand,new Vector3(0,1.35f,0),new Vector3(.48f,.62f,.06f),navy);
            Box("Feuille permis",stand,new Vector3(0,1.35f,-.04f),new Vector3(.4f,.53f,.01f),white);
            Box("Pince document",stand,new Vector3(0,1.62f,-.06f),new Vector3(.15f,.04f,.015f),steel);
            var tape=Node("Enrouleur balisage",room,new Vector3(-2.5f,0,-2.6f));
            Cylinder("Poteau",tape,new Vector3(0,.45f,0),new Vector3(.065f,.45f,.065f),steel);Cylinder("Base poteau",tape,new Vector3(0,.04f,0),new Vector3(.45f,.04f,.45f),black);
            Box("Boitier ruban",tape,new Vector3(0,.92f,0),new Vector3(.25f,.2f,.18f),orange);
            var label=Node("Plaque energie",room,new Vector3(-3.7f,2.4f,.15f));Box("Plaque",label,Vector3.zero,new Vector3(.85f,.25f,.025f),white);
            Label(room,id==0?"ELECTRICITE":id==1?"ELECTRICITE / AIR":"ELECTRICITE / HYDRAULIQUE / GRAVITE",new Vector3(-3.7f,2.4f,.12f),.8f);
            if(id>0)
            {
                var wheel=Node("Vanne du circuit",room,new Vector3(3.6f,1.7f,.08f));
                Cylinder("Moyeu",wheel,Vector3.zero,new Vector3(.12f,.1f,.12f),steel).localRotation=Quaternion.Euler(90,0,0);
                for(int i=0;i<6;i++)Box("Branche volant",wheel,Vector3.zero,new Vector3(.38f,.035f,.04f),red).localRotation=Quaternion.Euler(0,0,i*30);
                Pipe(room,new[]{new Vector3(3.6f,.7f,.7f),new Vector3(2.8f,.7f,.7f),new Vector3(2.8f,1.3f,.7f),new Vector3(1.7f,1.3f,.7f)},id==1?teal:black,.045f);
                Cylinder("Purge",room,new Vector3(3.4f,.8f,-.8f),new Vector3(.15f,.14f,.15f),steel).localRotation=Quaternion.Euler(90,0,0);
            }
            for(int i=0;i<8;i++)foreach(float z in new[]{-1.05f,1.05f})Bolt(room,new Vector3(-2.1f+i*.6f,1.02f,z));
        }
        public static Transform Component(Transform room,int id,Vector3 position,bool healthy)
        {
            Setup();var root=Node(healthy?"Piece neuve detaillee":"Composant defectueux detaille",room,position);
            if(id==1)
            {
                var body=Cylinder("Raccord nickel",root,Vector3.zero,new Vector3(.16f,.16f,.16f),steel);body.localRotation=Quaternion.Euler(0,0,90);
                foreach(float x in new[]{-.13f,.13f})Cylinder("Bague raccord",root,new Vector3(x,0,0),new Vector3(.19f,.025f,.19f),healthy?teal:red).localRotation=body.localRotation;
                if(!healthy)Box("Fissure raccord",root,new Vector3(0,0,-.082f),new Vector3(.045f,.07f,.008f),black).localRotation=Quaternion.Euler(0,0,25);
            }
            else
            {
                Box("Corps detecteur",root,Vector3.zero,new Vector3(.22f,.28f,.16f),id==0?navy:steel);
                if(id==0)
                {
                    Sphere("Optique",root,new Vector3(0,0,-.085f),new Vector3(.13f,.13f,.035f),healthy?glass:red);
                    if(!healthy)Box("Lentille fissuree",root,new Vector3(0,0,-.11f),new Vector3(.014f,.12f,.005f),black).localRotation=Quaternion.Euler(0,0,30);
                }
                else
                {
                    var lever=Box("Levier fin de course",root,new Vector3(healthy?0:.07f,.24f,0),new Vector3(.035f,.27f,.035f),steel);lever.localRotation=Quaternion.Euler(0,0,healthy?0:-35);
                    Cylinder("Galet detecteur",root,new Vector3(healthy?0:.14f,.36f,0),new Vector3(.075f,.04f,.075f),black).localRotation=Quaternion.Euler(90,0,0);
                }
                Cylinder("Presse etoupe",root,new Vector3(0,-.18f,0),new Vector3(.055f,.07f,.055f),black);
                foreach(float x in new[]{-.075f,.075f})Bolt(root,new Vector3(x,-.095f,-.09f));
            }
            return root;
        }

        static void Pipe(Transform p,Vector3[] points,Material material,float radius)
        {
            for(int i=1;i<points.Length;i++)
            {
                var delta=points[i]-points[i-1];var segment=Cylinder("Conduite",p,(points[i]+points[i-1])*.5f,new Vector3(radius*2,delta.magnitude*.5f,radius*2),material);
                segment.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);Sphere("Coude",p,points[i],Vector3.one*radius*2.2f,material);
            }
        }
        static Mesh Lathe(string name,float[] y,float[] radiusX,float[] radiusZ)
        {
            string path=Folder+"/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null)return existing;
            const int n=24;var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int ring=0;ring<y.Length;ring++)for(int i=0;i<=n;i++)
            {
                float a=i*Mathf.PI*2/n;vertices.Add(new Vector3(Mathf.Sin(a)*radiusX[ring],y[ring],Mathf.Cos(a)*radiusZ[ring]));uv.Add(new Vector2((float)i/n,ring/(float)(y.Length-1)));
                if(ring>0&&i>0){int a0=ring*(n+1)+i,b=a0-n-1;triangles.AddRange(new[]{a0,a0-1,b,a0-1,b-1,b});}
            }
            for(int end=0;end<2;end++)
            {
                int ring=end==0?0:y.Length-1;int center=vertices.Count;vertices.Add(new Vector3(0,y[ring],0));uv.Add(Vector2.one*.5f);
                for(int i=0;i<n;i++){int a=ring*(n+1)+i;triangles.AddRange(end==0?new[]{center,a+1,a}:new[]{center,a,a+1});}
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static Renderer Model(Transform parent,string name,Mesh mesh,Material material)
        {
            var node=Node(name,parent,Vector3.zero);node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=node.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;return renderer;
        }
        public static Transform Helmet(Transform parent,Vector3 local)
        {
            Setup();return CampusBlenderAssets.Spawn("Helmet_Detailed",parent,local);
        }
        public static CampusDressingView DressingRig(CampusPlayer player,CampusHuman human)
        {
            Setup();var view=player.gameObject.AddComponent<CampusDressingView>();view.player=player;view.body=human;
            CampusBlenderCharacter.ConfigureLayers(human);
            var root=Node("Gestes EPI premiere personne",player.view.transform,Vector3.zero);
            var glasses=Node("Lunettes tenues",root,Vector3.zero);view.glasses=glasses;
            var lens=Material("ClearSafetyLens",new Color(.55f,.85f,.96f,.10f));
            lens.SetFloat("_Surface",1);lens.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);lens.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            lens.SetFloat("_ZWrite",0);lens.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");lens.renderQueue=3000;lens.SetShaderPassEnabled("DepthOnly",false);EditorUtility.SetDirty(lens);
            foreach(float side in new[]{-1f,1f})
            {
                foreach(float rim in new[]{-1f,1f})
                {
                    Box("Monture horizontale",glasses,new Vector3(side*.068f,rim*.039f,0),new Vector3(.14f,.008f,.022f),black);
                    Box("Monture verticale",glasses,new Vector3(side*.068f+rim*.066f,0,0),new Vector3(.008f,.078f,.022f),black);
                }
                Box("Verre transparent bleu",glasses,new Vector3(side*.068f,0,.015f),new Vector3(.108f,.055f,.008f),lens);
                Box("Branche",glasses,new Vector3(side*.135f,0,-.065f),new Vector3(.014f,.02f,.14f),black);
                var hand=DetailedHand(root,side,skin);
                var sleeve=Cylinder("Manche de veste",root,Vector3.zero,new Vector3(.1f,.2f,.1f),teal);
                if(side<0){view.leftHand=hand;view.leftSleeve=sleeve;}else{view.rightHand=hand;view.rightSleeve=sleeve;}
            }
            Box("Pont",glasses,Vector3.zero,new Vector3(.03f,.025f,.025f),black);
            view.helmet=Helmet(root,Vector3.zero);
            foreach(var node in root.GetComponentsInChildren<Transform>(true))node.gameObject.layer=31;
            view.PoseHands(-1);player.view.cullingMask&=~(1<<30);return view;
        }
    }
}



