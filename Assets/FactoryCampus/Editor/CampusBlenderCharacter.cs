using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FactorySafety.Campus;
using Object=UnityEngine.Object;
namespace FactorySafety.CampusEditor
{
    public static class CampusBlenderCharacter
    {
        const string Folder="Assets/FactoryCampus/Art/BlenderCharacter/";
        [Serializable] class MeshData { public string name; public Vector3[] vertices,normals; public Vector2[] uv; public int[] triangles; }
        [Serializable] class Library { public MeshData[] meshes; }
        public static void Import()
        {
            var data=JsonUtility.FromJson<Library>(File.ReadAllText(Folder+"CharacterMeshes.json"));
            foreach(var item in data.meshes)
            {
                string path=Folder+item.name+".asset";var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(m==null){m=new Mesh();AssetDatabase.CreateAsset(m,path);}
                m.Clear();m.name=item.name;m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                m.vertices=item.vertices;m.normals=item.normals;m.uv=item.uv;m.triangles=item.triangles;m.RecalculateBounds();
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
        }
        static Mesh Mesh(string name)
        {
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+name+".asset");
            if(m==null)throw new Exception("Importer les maillages Blender avant de construire le personnage : "+name);
            return m;
        }
        public static Transform Hand(Transform parent,float side,Material material)
        {
            var g=new GameObject(side<0?"Main gauche Blender":"Main droite Blender");
            g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=Mesh(side<0?"HandLeft":"HandRight");
            g.AddComponent<MeshRenderer>().sharedMaterial=Skin();return g.transform;
        }
        static Material Skin()
        {
            string path=Folder+"WorkerSkin.mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.color=new Color(.67f,.45f,.32f);m.SetFloat("_Smoothness",.28f);EditorUtility.SetDirty(m);return m;
        }
        public static void Upgrade(CampusHuman human)
        {
            var replacements=new Dictionary<string,string>{
                {"Bassin pantalon","Pelvis"},{"Veste ajustee","Jacket"},{"Visage sculpte","Head"},
                {"Manche epaulee","UpperSleeve"},{"Manche avant-bras","LowerSleeve"},
                {"Pantalon cargo","Thigh"},{"Pantalon bas","Shin"},{"Chaussure de securite","Boot"}
            };
            foreach(var t in human.GetComponentsInChildren<Transform>(true))
            {
                if(replacements.TryGetValue(t.name,out string key))
                {
                    t.GetComponent<MeshFilter>().sharedMesh=Mesh(key);
                    if(key=="Boot"){t.localPosition=Vector3.zero;t.localScale=Vector3.one;}
                }
                if(t.name=="Menton"||t.name=="Arete du nez"||t.name=="Pointe du nez")
                    Object.DestroyImmediate(t.gameObject);
            }
            var skin=Skin();
            foreach(var r in human.GetComponentsInChildren<Renderer>(true))
                if(r.sharedMaterial!=null&&r.sharedMaterial.name=="WorkerSkin")r.sharedMaterial=skin;
            foreach(var t in human.GetComponentsInChildren<Transform>(true))
                if(t.name=="Oeil"||t.name=="Iris"||t.name=="Pupille"||t.name=="Reflet oeil"||t.name=="Paupiere")t.localScale*=.80f;
            human.name="Operateur Blender / articulations EPI";
            ConfigureLayers(human);
        }
        public static void ConfigureLayers(CampusHuman human)
        {
            foreach(var t in human.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            foreach(var leg in new[]{human.leftLeg,human.rightLeg})
                foreach(var t in leg.GetComponentsInChildren<Transform>(true))t.gameObject.layer=28;
            foreach(var t in human.upperBody.GetComponentsInChildren<Transform>(true))
                if(t.name=="Bassin pantalon")t.gameObject.layer=30;
        }
        [MenuItem("Factory Campus/Installer personnage Blender uniquement")]
        public static void InstallInScene()
        {
            if(EditorApplication.isPlaying)throw new Exception("Sortir du Play mode avant installation");
            var session=Object.FindAnyObjectByType<CampusSession>();
            if(session==null)throw new Exception("Ouvrir la scene FactoryCampus existante");
            var old=session.dressingHuman;var view=session.dressingView;
            var body=CampusArtBuilder.Human(old.transform.parent,old.transform.localPosition,old.uniformByDefault);
            body.transform.localRotation=old.transform.localRotation;
            session.dressingHuman=body;view.body=body;
            foreach(var hand in new[]{view.leftHand,view.rightHand})
            {
                bool left=hand==view.leftHand;
                var mat=hand.GetComponentInChildren<Renderer>(true).sharedMaterial;
                var replacement=Hand(hand.parent,left?-1:1,mat);
                replacement.localPosition=hand.localPosition;replacement.localRotation=hand.localRotation;
                replacement.gameObject.layer=31;replacement.gameObject.SetActive(hand.gameObject.activeSelf);
                if(left)view.leftHand=replacement;else view.rightHand=replacement;
                Object.DestroyImmediate(hand.gameObject);
            }
            Object.DestroyImmediate(old.gameObject);
            ConfigureLayers(body);
            session.player.view.cullingMask|=1<<28;session.player.view.cullingMask&=~(1<<30);
            EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
            EditorSceneManager.SaveScene(session.gameObject.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("BLENDER_CHARACTER_INSTALLED: scene existante conservee");
        }
    }
}


