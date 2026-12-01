using System;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FactorySafety.CampusEditor
{
    public static class CampusBlenderAssets
    {
        const string Folder="Assets/FactoryCampus/Art/BlenderImproved/";
        public static Transform Spawn(string name,Transform parent,Vector3 position)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+name+".fbx");
            if(asset==null)throw new Exception("Modele Blender manquant : "+name);
            var root=Object.Instantiate(asset,parent).transform;root.name="Blender / "+name;
            root.localPosition=position;root.localRotation=Quaternion.identity;root.localScale=new Vector3(-1,1,1); // FBX handedness correction, preserving authored front and hinge origins.
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)materials[i]=Surface(materials[i]!=null?materials[i].name:"Rubber");
                renderer.sharedMaterials=materials;
            }
            return root;
        }
        static Material Surface(string key)
        {
            key=key.Replace(" (Instance)","");
            string path=Folder+"URP_"+key+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            Color color=new Color(.02f,.025f,.03f);float metallic=0,rough=.5f;
            switch(key)
            {
                case "Coat_Navy":color=new Color(.055f,.12f,.18f);metallic=.45f;rough=.34f;break;
                case "Coat_Teal":color=new Color(.035f,.36f,.38f);metallic=.35f;rough=.34f;break;
                case "Steel":color=new Color(.52f,.59f,.64f);metallic=.85f;rough=.25f;break;
                case "Helmet_Yellow":color=new Color(1,.66f,.025f);rough=.27f;break;
                case "Signal_Red":color=new Color(.75f,.025f,.018f);rough=.28f;break;
                case "Signal_Green":color=new Color(.03f,.55f,.25f);rough=.25f;break;
                case "Screen":color=new Color(.016f,.065f,.085f);metallic=.25f;rough=.24f;break;
                case "Screen_Cyan":color=new Color(.1f,.8f,.8f);material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.8f);break;
                case "Oak":color=new Color(.38f,.21f,.09f);rough=.52f;break;
            }
            material.color=color;material.SetFloat("_Metallic",metallic);material.SetFloat("_Smoothness",1-rough);CampusSurfaceTextures.Apply(material,key);EditorUtility.SetDirty(material);return material;
        }
        public static void Validate()
        {
            foreach(string name in new[]{"Helmet_Detailed","Locker_Carcass","Locker_Door","Operator_Console","Locker_Bench"})
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+name+".fbx");
                if(asset==null)throw new Exception("FBX non importe : "+name);
                int triangles=0;foreach(var filter in asset.GetComponentsInChildren<MeshFilter>())triangles+=filter.sharedMesh.triangles.Length/3;
                if(triangles<=0||triangles>30000)throw new Exception("Budget geometrie invalide : "+name+" / "+triangles);
                Debug.Log("BLENDER_ASSET_VALIDATED : "+name+" / "+triangles+" triangles");
            }
        }
    }
}

