using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FactorySafety.Campus;
using Object=UnityEngine.Object;

namespace FactorySafety.CampusEditor
{
    public static class CampusSketchfabWorkerImport
    {
        const string Folder="Assets/FactoryCampus/Art/SketchfabWorker/";
        static Texture2D Texture(string name,bool normal=false,bool linear=false)
        {
            string path=Folder+name+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!normal&&!linear;importer.maxTextureSize=2048;importer.mipmapEnabled=true;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Surface()
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Worker.mat");
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,Folder+"Worker.mat");}
            material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseMap",Texture("Worker_BaseColor"));
            material.SetTexture("_BumpMap",Texture("Worker_Normal",true));material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap",Texture("Worker_MetalSmooth",false,true));material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness",1);material.SetFloat("_Cull",0);EditorUtility.SetDirty(material);return material;
        }
        static Transform Bone(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).First(t=>t.name.Replace("mixamorig:","").Replace("mixamorig_","")==name);
        static Mesh Part(Mesh original,int[] triangles,string name)
        {
            string path=Folder+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null){mesh=Object.Instantiate(original);AssetDatabase.CreateAsset(mesh,path);}
            else EditorUtility.CopySerialized(original,mesh);
            mesh.name=name;mesh.subMeshCount=1;mesh.triangles=triangles;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);return mesh;
        }
        public static void FitAndHands()
        {
            var session=Object.FindAnyObjectByType<CampusSession>();var human=session.dressingHuman;
            var adapter=human.GetComponent<CampusSketchfabWorker>();
            if(!adapter.equipmentFitted)
            {
                human.goggles.transform.localPosition+=new Vector3(0,-.105f,-.02f);
                human.helmet.transform.localPosition+=new Vector3(0,-.04f,0);
                adapter.equipmentFitted=true;
            }
            var source=adapter.visual.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.sharedMesh.name!="WorkerHead"&&r.sharedMesh.name!="WorkerTorso"&&r.sharedMesh.name!="WorkerLegs");
            adapter.ApplyPose();var baked=new Mesh();source.BakeMesh(baked);
            foreach(bool left in new[]{true,false})
            {
                var wrist=Bone(adapter.visual,left?"LeftHand":"RightHand");
                var middle=Bone(adapter.visual,left?"LeftHandMiddle1":"RightHandMiddle1");
                var tip=Bone(adapter.visual,left?"LeftHandMiddle3":"RightHandMiddle3");
                var index=Bone(adapter.visual,left?"LeftHandIndex1":"RightHandIndex1");
                var pinky=Bone(adapter.visual,left?"LeftHandPinky1":"RightHandPinky1");
                var up=(tip.position-middle.position).normalized;var front=Vector3.Cross(index.position-pinky.position,up).normalized;
                if(Vector3.Dot(front,adapter.visual.forward)<0)front=-front;
                var frame=Quaternion.LookRotation(front,up);var weights=source.sharedMesh.boneWeights;
                bool InHand(int v)
                {
                    var w=weights[v];float value=0;
                    if(source.bones[w.boneIndex0].IsChildOf(wrist))value+=w.weight0;
                    if(source.bones[w.boneIndex1].IsChildOf(wrist))value+=w.weight1;
                    if(source.bones[w.boneIndex2].IsChildOf(wrist))value+=w.weight2;
                    if(source.bones[w.boneIndex3].IsChildOf(wrist))value+=w.weight3;
                    return value>.55f;
                }
                var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();var remap=new Dictionary<int,int>();
                int Vertex(int old)
                {
                    if(remap.TryGetValue(old,out int existing))return existing;
                    int next=vertices.Count;remap.Add(old,next);
                    vertices.Add(Quaternion.Inverse(frame)*(source.transform.TransformPoint(baked.vertices[old])-wrist.position)-new Vector3(0,.055f,0));
                    normals.Add((Quaternion.Inverse(frame)*source.transform.TransformDirection(baked.normals[old])).normalized);uv.Add(baked.uv[old]);return next;
                }
                var oldTriangles=baked.triangles;
                for(int i=0;i<oldTriangles.Length;i+=3)
                    if(InHand(oldTriangles[i])&&InHand(oldTriangles[i+1])&&InHand(oldTriangles[i+2]))
                    {
                        int a=Vertex(oldTriangles[i]),b=Vertex(oldTriangles[i+1]),c=Vertex(oldTriangles[i+2]);
                        if(Vector3.Dot(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]),normals[a])<0){int swap=b;b=c;c=swap;}
                        triangles.AddRange(new[]{a,b,c});
                    }
                string name=left?"WorkerHandLeft":"WorkerHandRight";string path=Folder+name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}else mesh.Clear();
                mesh.name=name;mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var hand=left?session.dressingView.leftHand:session.dressingView.rightHand;
                var filter=hand.GetComponent<MeshFilter>();if(filter==null)filter=hand.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var renderer=hand.GetComponent<MeshRenderer>();if(renderer==null)renderer=hand.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=source.sharedMaterial;hand.gameObject.layer=31;
                Debug.Log("SKETCHFAB_HAND : "+name+" / "+triangles.Count/3+" triangles");
            }
            Object.DestroyImmediate(baked);EditorSceneManager.MarkSceneDirty(human.gameObject.scene);EditorSceneManager.SaveScene(human.gameObject.scene);AssetDatabase.SaveAssets();
        }
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new Exception("Quitter Play avant installation");
            var session=Object.FindAnyObjectByType<CampusSession>();var human=session.dressingHuman;
            if(human.GetComponent<CampusSketchfabWorker>()!=null)throw new Exception("Le personnage Sketchfab est deja installe");
            var modelImporter=(ModelImporter)AssetImporter.GetAtPath(Folder+"Worker.fbx");
            modelImporter.isReadable=true;modelImporter.importAnimation=false;modelImporter.animationType=ModelImporterAnimationType.Generic;modelImporter.SaveAndReimport();
            var material=Surface();
            // Keep the training accessories; hide the previous mannequin renderers only.
            foreach(var renderer in human.GetComponentsInChildren<Renderer>(true))
            {
                bool accessory=new[]{human.helmet,human.goggles,human.scarf,human.jewelry}.Any(p=>p!=null&&renderer.transform.IsChildOf(p.transform));
                if(!accessory)renderer.enabled=false;
            }
            var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Worker.fbx"),human.transform);
            model.name="Sketchfab / Mapontes Worker";model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.Euler(0,180,0);
            var animator=model.GetComponent<Animator>();if(animator!=null)Object.DestroyImmediate(animator);
            var rendererSource=model.GetComponentInChildren<SkinnedMeshRenderer>();rendererSource.sharedMaterial=material;
            rendererSource.updateWhenOffscreen=true;
            var mesh=rendererSource.sharedMesh;var weights=mesh.boneWeights;var bones=rendererSource.bones;
            var lists=new[]{new List<int>(),new List<int>(),new List<int>()};
            int Group(int vertex)
            {
                var weight=weights[vertex];int bone=weight.boneIndex0;float best=weight.weight0;
                if(weight.weight1>best){bone=weight.boneIndex1;best=weight.weight1;}if(weight.weight2>best){bone=weight.boneIndex2;best=weight.weight2;}if(weight.weight3>best)bone=weight.boneIndex3;
                string name=bones[bone].name;
                return name.Contains("Leg")||name.Contains("Foot")||name.Contains("Toe")?2:name.Contains("Head")||name.Contains("Neck")?0:1;
            }
            var triangles=mesh.triangles;
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=Group(triangles[i]),b=Group(triangles[i+1]),c=Group(triangles[i+2]);int group=a==b||a==c?a:b==c?b:a;
                lists[group].AddRange(new[]{triangles[i],triangles[i+1],triangles[i+2]});
            }
            for(int i=0;i<3;i++)
            {
                var go=new GameObject(new[]{"WorkerHead","WorkerTorso","WorkerLegs"}[i]);go.transform.SetParent(rendererSource.transform,false);go.layer=i==2?28:30;
                var skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=Part(mesh,lists[i].ToArray(),go.name);skin.sharedMaterial=material;
                skin.bones=bones;skin.rootBone=rendererSource.rootBone;skin.localBounds=rendererSource.localBounds;skin.updateWhenOffscreen=true;
            }
            rendererSource.enabled=false;
            var adapter=human.gameObject.AddComponent<CampusSketchfabWorker>();adapter.human=human;adapter.visual=model.transform;
            var links=new List<CampusSketchfabWorker.Joint>();
            void Link(Transform source,string name,string child,bool down)
            {
                var target=Bone(model.transform,name);var neutral=Quaternion.Inverse(human.transform.rotation)*target.rotation;
                if(down)
                {
                    var direction=Quaternion.Inverse(human.transform.rotation)*(Bone(model.transform,child).position-target.position);
                    neutral=Quaternion.FromToRotation(direction,Vector3.down)*neutral;
                }
                links.Add(new CampusSketchfabWorker.Joint{source=source,target=target,neutral=neutral});
            }
            Link(human.upperBody,"Spine","Spine1",false);
            Link(human.rightArm,"LeftArm","LeftForeArm",true);Link(human.rightForearm,"LeftForeArm","LeftHand",true);
            Link(human.leftArm,"RightArm","RightForeArm",true);Link(human.leftForearm,"RightForeArm","RightHand",true);
            Link(human.rightLeg,"LeftUpLeg","LeftLeg",false);Link(human.leftLeg,"RightUpLeg","RightLeg",false);
            adapter.joints=links.ToArray();adapter.ApplyPose();
            PrefabUtility.SaveAsPrefabAsset(model,Folder+"Worker_Visual.prefab");
            EditorSceneManager.MarkSceneDirty(human.gameObject.scene);EditorSceneManager.SaveScene(human.gameObject.scene);AssetDatabase.SaveAssets();
            Debug.Log("SKETCHFAB_WORKER_INSTALLED : "+mesh.triangles.Length/3+" triangles, "+bones.Length+" bones, jambes couche 28, reste couche 30");
        }
    }
}
