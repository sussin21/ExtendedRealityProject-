using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using FactorySafety.Campus;
namespace FactorySafety.CampusEditor
{
    public static class CampusSignBuilder
    {
        const string Folder="Assets/FactoryCampus/Art/Fonts/";
        public static Font Typeface => AssetDatabase.LoadAssetAtPath<Font>(Folder+"BarlowCondensed-SemiBold.ttf");
        static Material Material(string name,Color color)
        {
            string path="Assets/FactoryCampus/Generated/Sign_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
            m.shader=Shader.Find("Universal Render Pipeline/Lit");m.color=color;m.SetFloat("_Smoothness",.25f);EditorUtility.SetDirty(m);return m;
        }
        static Transform Node(string name,Transform parent,Vector3 pos)
        {var g=new GameObject(name).transform;g.SetParent(parent,false);g.localPosition=pos;return g;}
        static void Block(Transform parent,string name,Vector3 pos,Vector3 size,Material material)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);
            g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;
            Object.DestroyImmediate(g.GetComponent<Collider>());
        }
        static void Text(Transform p,string value,Vector3 pos,float width,float height,Color color,TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            var g=Node(value,p,pos);var t=g.gameObject.AddComponent<TextMesh>();t.font=Typeface;t.text=value;
            t.fontSize=96;t.characterSize=.02f;t.anchor=anchor;t.color=color;
            var render=g.GetComponent<Renderer>();var size=render.bounds.size;
            t.characterSize*=Mathf.Min(1,Mathf.Min(width/Mathf.Max(.001f,size.x),height/Mathf.Max(.001f,size.y)));
            render.shadowCastingMode=ShadowCastingMode.Off;g.gameObject.AddComponent<CampusLabel>().maxDistance=35;
        }
        static Transform Frame(Transform parent,string title,Vector3 pos,float width,float height,float yaw)
        {
            var g=Node("Signaletique / "+title,parent,Vector3.zero);g.position=pos;g.rotation=Quaternion.Euler(0,yaw,0);
            Block(g,"Cadre aluminium anthracite",new Vector3(0,0,.035f),new Vector3(width+.09f,height+.09f,.09f),Material("Frame",new Color(.055f,.07f,.075f)));
            Block(g,"Fond graphite",Vector3.zero,new Vector3(width,height,.018f),Material("Panel",new Color(.10f,.12f,.12f)));
            return g;
        }
        public static void Plate(Transform parent,string title,Vector3 pos,float width)
        {
            float height=width>=5?.58f:.24f;
            var g=Frame(parent,title,pos,width,height,title.StartsWith("VESTIAIRE")?180:0);
            Text(g,title,new Vector3(0,0,-.014f),width-.18f,height*.7f,Color.white);
        }
        static void Arrow(Transform p,float x,float y,bool right)
        {
            var g=Node("Fleche directionnelle",p,new Vector3(x,y,-.025f));
            var white=Material("White",new Color(.92f,.94f,.92f));
            Block(g,"Tige",Vector3.zero,new Vector3(.28f,.065f,.008f),white);
            foreach(float a in new[]{-45f,45f})
            {
                var v=Node("Pointe",g,new Vector3(right?.1f:-.1f,a<0?.065f:-.065f,0));
                v.localRotation=Quaternion.Euler(0,0,right?a:-a);
                Block(v,"Trait",Vector3.zero,new Vector3(.20f,.065f,.008f),white);
            }
        }
        static void Directory(Transform parent,Vector3 pos,float yaw,string[] titles,string[] subtitles,bool[] right)
        {
            float width=2.8f,height=1.9f,row=.38f;
            var g=Frame(parent,"Repertoire des salles",pos,width,height,yaw);
            for(int i=0;i<4;i++)
            {
                float y=height/2-row*(i+.5f);
                Block(g,"Joint horizontal",new Vector3(0,y-row/2,-.014f),new Vector3(width,.012f,.006f),Material("Frame",new Color(.055f,.07f,.075f)));
                Arrow(g,-1.12f,y,right[i]);
                Text(g,titles[i],new Vector3(-.81f,y+.06f,-.024f),2.05f,.20f,Color.white,TextAnchor.MiddleLeft);
                Text(g,subtitles[i],new Vector3(-.81f,y-.10f,-.024f),2.05f,.115f,new Color(.73f,.78f,.77f),TextAnchor.MiddleLeft);
            }
            float bottom=-height/2+.19f;
            Block(g,"Bande de sortie",new Vector3(0,bottom,-.022f),new Vector3(width,.36f,.012f),Material("White",new Color(.92f,.94f,.92f)));
            Text(g,"ACCUEIL / RETOUR",new Vector3(0,bottom,-.034f),2.35f,.21f,new Color(.10f,.12f,.12f));
        }
        public static void Campus(Transform p)
        {
            Directory(p,new Vector3(-8,1.9f,-11.84f),180,
                new[]{"Atelier A / Convoyeur","Atelier B / Pneumatique","Magasin / Atelier C","Vestiaire"},
                new[]{"C-07 / galerie centrale","P-12 / galerie centrale","Outillage / Presse H-04","Tenue et prevention"},new[]{true,true,true,false});
            Directory(p,new Vector3(-3.85f,1.9f,4),-90,
                new[]{"Atelier A / C-07","Magasin","Atelier B / P-12","Atelier C / H-04"},
                new[]{"Convoyeur / premiere porte","Outils et pieces / au fond","Pneumatique / en face","Presse / au fond a droite"},new[]{true,true,false,false});
            Directory(p,new Vector3(3.85f,1.9f,20),90,
                new[]{"Atelier C / H-04","Magasin","Atelier B / P-12","Accueil et vestiaire"},
                new[]{"Presse / prochaine porte","Pieces / en face au fond","Pneumatique / retour","Ordres et rapports / retour"},new[]{true,false,false,false});
        }
    }
}

