using System;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace FactorySafety.CampusEditor
{
    public static class CampusSketchfabPanel
    {
        const string Folder="Assets/FactoryCampus/Art/SketchfabVintagePanel/";
        static Texture2D Texture(string name,bool normal=false,bool linear=false)
        {
            string path=Folder+"Textures/"+name;
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new Exception("Texture Sketchfab manquante : "+path);
            var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            if(importer.textureType!=type||importer.sRGBTexture==linear||importer.maxTextureSize!=1024)
            {importer.textureType=type;importer.sRGBTexture=!linear&&!normal;importer.maxTextureSize=1024;importer.SaveAndReimport();}
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void Add(Transform parent,Vector3 position)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"VintagePanel_A.fbx");
            if(source==null)throw new Exception("Panneau Sketchfab non importe.");
            string path=Folder+"VintagePanel_URP.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}
            material.color=Color.white;material.SetTexture("_BaseMap",Texture("Image_0.png"));
            material.SetTexture("_BumpMap",Texture("Image_2.png",true,true));material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap",Texture("MetallicSmoothness.png",false,true));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",1);EditorUtility.SetDirty(material);
            var root=Object.Instantiate(source,parent).transform;root.name="Sketchfab / panneau industriel / CC BY 4.0";
            root.localPosition=position;root.localRotation=Quaternion.Euler(0,180,0);root.localScale=Vector3.one;
            int triangles=0;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {var materials=renderer.sharedMaterials;for(int i=0;i<materials.Length;i++)materials[i]=material;renderer.sharedMaterials=materials;}
            foreach(var mesh in root.GetComponentsInChildren<MeshFilter>())triangles+=mesh.sharedMesh.triangles.Length/3;
            if(triangles<=0||triangles>15000)throw new Exception("Budget panneau Sketchfab invalide : "+triangles);
            Debug.Log("SKETCHFAB_IMPORT_VALIDATED : panneau A / "+triangles+" triangles / textures 1K / CC BY 4.0, Mad_Lobster_Workshop");
        }
    }
}

