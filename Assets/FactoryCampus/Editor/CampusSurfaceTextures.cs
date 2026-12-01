using System;
using UnityEngine;
using UnityEditor;

namespace FactorySafety.CampusEditor
{
    // Deterministic material sources; no downloaded maps and no runtime texture generation.
    public static class CampusSurfaceTextures
    {
        const string Folder="Assets/FactoryCampus/Art/SurfaceTextures";
        const int Size=512;
        static uint Hash(int x,int y){unchecked{uint h=(uint)(x*374761393+y*668265263);h=(h^(h>>13))*1274126177;return h^(h>>16);}}
        static float Noise(float u,float v,int cells)
        {
            float x=u*cells,y=v*cells;int a=Mathf.FloorToInt(x),b=Mathf.FloorToInt(y);float tx=Mathf.SmoothStep(0,1,x-a),ty=Mathf.SmoothStep(0,1,y-b);
            Func<int,int,float> h=(i,j)=>(Hash((i%cells+cells)%cells,(j%cells+cells)%cells)&65535)/65535f;
            return Mathf.Lerp(Mathf.Lerp(h(a,b),h(a+1,b),tx),Mathf.Lerp(h(a,b+1),h(a+1,b+1),tx),ty);
        }
        static void Create(string kind)
        {
            var previous=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+kind+"_Base.asset");if(previous!=null&&previous.name.EndsWith("_v3"))return;
            var heights=new float[Size*Size];var basePixels=new Color[heights.Length];var packed=new Color[heights.Length];var normals=new Color[heights.Length];
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
            {
                int at=y*Size+x;float u=x/(float)Size,v=y/(float)Size;
                float fine=(Hash(x,y)&65535)/65535f;float broad=Noise(u,v,8),grain=Noise(u,v,64);
                float h=grain*.4f+fine*.15f,shade=.94f+(broad-.5f)*.05f,rough=.65f;
                switch(kind)
                {
                    case "Fabric":
                        float warp=Mathf.Sin(u*Mathf.PI*2*64),weft=Mathf.Sin(v*Mathf.PI*2*64);
                        h=(warp+weft)*.22f+fine*.12f;shade=.96f+.14f*warp*weft+(broad-.5f)*.05f;rough=.83f;break;
                    case "Skin":h=grain*.10f+fine*.04f;shade=.98f+(broad-.5f)*.055f+(grain-.5f)*.02f;rough=.65f+grain*.08f;break;
                    case "Steel":h=Mathf.Sin(v*Mathf.PI*2*190)*.06f+grain*.1f;shade=.93f+(Noise(u,v,4)-.5f)*.035f+(fine-.5f)*.025f;rough=.38f+grain*.10f;break;
                    case "Paint":h=grain*.13f+fine*.06f;shade=.97f+(broad-.5f)*.035f;rough=.43f+grain*.08f;break;
                    case "Concrete":h=broad*.25f+grain*.35f+fine*.12f;shade=.90f+(broad-.5f)*.16f+(grain-.5f)*.08f;rough=.88f+grain*.1f;break;
                    case "Plaster":h=grain*.12f+fine*.12f;shade=.98f+(broad-.5f)*.045f;rough=.9f;break;
                    case "Wood":
                        float lines=Mathf.Sin((u*22+Noise(u,v,4)*1.5f)*Mathf.PI*2);
                        h=lines*.07f+grain*.05f;shade=.82f+lines*.13f+(broad-.5f)*.13f;rough=.58f+grain*.12f;break;
                    case "Leather":h=grain*.28f+fine*.05f;shade=.93f+(broad-.5f)*.1f+(grain-.5f)*.04f;rough=.61f+grain*.14f;break;
                    case "Rubber":h=grain*.17f+fine*.08f;shade=.95f+(broad-.5f)*.05f;rough=.88f;break;
                    case "Cardboard":h=fine*.12f+grain*.08f;shade=.94f+(broad-.5f)*.09f+(fine-.5f)*.05f;rough=.94f;break;
                }
                heights[at]=h;basePixels[at]=new Color(shade,shade,shade,1);packed[at]=new Color(kind=="Steel"?.8f:0,1,0,Mathf.Clamp01(1-rough));
            }
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
            {
                float dx=heights[y*Size+(x+1)%Size]-heights[y*Size+(x+Size-1)%Size];
                float dy=heights[((y+1)%Size)*Size+x]-heights[((y+Size-1)%Size)*Size+x];
                var n=new Vector3(-dx*1.8f,-dy*1.8f,1).normalized;normals[y*Size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
            }
            Save(kind+"_Base",basePixels,false);Save(kind+"_Normal",normals,true);Save(kind+"_Surface",packed,true);
        }
        static void Save(string name,Color[] pixels,bool linear)
        {
            var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,true,linear){name=name+"_v3",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            texture.SetPixels(pixels);texture.Apply(true,true);string path=Folder+"/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(old==null)AssetDatabase.CreateAsset(texture,path);else{EditorUtility.CopySerialized(texture,old);UnityEngine.Object.DestroyImmediate(texture);EditorUtility.SetDirty(old);}
        }
        public static void Apply(Material material,string key)
        {
            string kind=null;float scale=4,bump=.3f;
            switch(key)
            {
                case "Uniform":case "TrouserFabric":kind="Fabric";scale=2.8f;bump=.28f;material.SetFloat("_Metallic",0);break;
                case "WorkerSkin":kind="Skin";scale=2;bump=.22f;material.SetFloat("_Metallic",0);break;
                case "BootLeather":kind="Leather";scale=7;bump=.35f;material.SetFloat("_Metallic",0);break;
                case "Hair":kind="Fabric";scale=10;bump=.15f;material.SetFloat("_Metallic",0);break;
                case "Steel":case "BrushedSteel":kind="Steel";scale=5;bump=.15f;break;
                case "Concrete":kind="Concrete";scale=.9f;bump=.5f;break;
                case "Wall":kind="Plaster";scale=1.5f;bump=.22f;break;
                case "Oak":kind="Wood";scale=1.6f;bump=.22f;break;
                case "Rubber":case "Graphite":kind="Rubber";scale=5;bump=.25f;break;
                case "Cardboard":kind="Cardboard";scale=3;bump=.25f;break;
                case "PowderCoat":case "Coat_Navy":case "Coat_Teal":case "MachineBlue":case "SafetyTeal":case "SafetyAmber":case "SafetyYellow":case "Helmet_Yellow":case "SignalRed":case "SafetyRed":case "Signal_Red":case "Signal_Green":kind="Paint";scale=5;bump=.16f;break;
            }
            if(kind==null)return;
            System.IO.Directory.CreateDirectory(Folder);Create(kind);
            Color color=material.color;material.shader=Shader.Find("Universal Render Pipeline/Lit");material.SetColor("_BaseColor",color);
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+kind+"_Base.asset"));
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+kind+"_Normal.asset"));material.EnableKeyword("_NORMALMAP");material.SetFloat("_BumpScale",bump);
            material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+kind+"_Surface.asset"));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",1);
            material.mainTextureScale=new Vector2(scale,scale);
            if(kind=="Steel")material.SetFloat("_Metallic",.8f);
            if(kind=="Concrete"||kind=="Plaster"||kind=="Fabric"||kind=="Skin"||kind=="Wood"||kind=="Leather"||kind=="Rubber"||kind=="Cardboard")material.SetFloat("_Metallic",0);
            EditorUtility.SetDirty(material);
        }
        public static Mesh WorldUV(Mesh source,Vector3 scale)
        {
            const string path="Assets/FactoryCampus/Art/SurfaceTextures/UV";
            System.IO.Directory.CreateDirectory(path);
            string key=source.name+"_"+scale.x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"_"+scale.y.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"_"+scale.z.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
            key=key.Replace(".","_").Replace(" ","_");string asset=path+"/"+key+".asset";
            var result=AssetDatabase.LoadAssetAtPath<Mesh>(asset);if(result!=null)return result;
            result=UnityEngine.Object.Instantiate(source);result.name=key;var vertices=result.vertices;var normals=result.normals;var uv=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                var v=Vector3.Scale(vertices[i],scale);var n=normals[i];
                if(Mathf.Abs(n.y)>Mathf.Abs(n.x)&&Mathf.Abs(n.y)>Mathf.Abs(n.z))uv[i]=new Vector2(v.x,v.z);
                else if(Mathf.Abs(n.x)>Mathf.Abs(n.z))uv[i]=new Vector2(v.z,v.y);
                else uv[i]=new Vector2(v.x,v.y);
            }
            result.uv=uv;result.RecalculateTangents();AssetDatabase.CreateAsset(result,asset);return result;
        }
    }
}
