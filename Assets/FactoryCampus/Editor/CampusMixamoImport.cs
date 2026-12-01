using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FactorySafety.Campus
{
    public static class CampusMixamoImport
    {
        const string Folder = "Assets/FactoryCampus/Art/Mixamo/";
        const string Scene = "Assets/Scenes/FactoryCampus.unity";

        static AnimationClip ImportClip(string file, bool loop, bool trimDoor = false)
        {
            var path = Folder + file + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Missing Mixamo FBX: " + path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.SaveAndReimport();
            var takes = importer.defaultClipAnimations;
            if (takes.Length != 1) throw new InvalidOperationException("Expected one Mixamo take: " + path);
            takes[0].name = file;
            takes[0].loopTime = loop;
            takes[0].loopPose = loop;
            takes[0].lockRootRotation = true;
            takes[0].lockRootHeightY = true;
            takes[0].lockRootPositionXZ = !trimDoor;
            if (trimDoor)
            {
                // The source walks up to the door, reaches, then walks through it.
                // Keep just the reach and let the player controller move the worker.
                float start = takes[0].firstFrame;
                float length = takes[0].lastFrame - start;
                takes[0].firstFrame = Mathf.Round(start + length * .18f);
                takes[0].lastFrame = Mathf.Round(start + length * .47f);
            }
            importer.clipAnimations = takes;
            importer.SaveAndReimport();
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (!assets.OfType<Avatar>().Any(avatar => avatar.isHuman && avatar.isValid))
                throw new InvalidOperationException("Mixamo humanoid mapping failed: " + path);
            return assets.OfType<AnimationClip>().Single(clip => clip.name == file && clip.humanMotion);
        }

        [MenuItem("Factory Campus/Install Mixamo Locomotion")]
        public static void Install()
        {
            var idle = ImportClip("Standing Idle", true);
            var walk = ImportClip("Walking", true);
            var door = ImportClip("Opening Door Inwards", false, trimDoor: true);
            var boots = ImportClip("Standing Idle To Crouch", false);
            var equipment = ImportClip("Reaching Out", false);
            var path = Folder + "Worker Avatar Source.fbx";
            if (AssetImporter.GetAtPath(path) == null &&
                !AssetDatabase.CopyAsset("Assets/FactoryCampus/Art/SketchfabWorker/Worker.fbx", path))
                throw new InvalidOperationException("Could not create the worker's avatar source.");
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.importAnimation = false;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>()
                .SingleOrDefault(candidate => candidate.isHuman && candidate.isValid);
            if (avatar == null) throw new InvalidOperationException("The worker FBX needs a manual humanoid bone mapping.");

            const string controllerPath = Folder + "Worker Locomotion.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddParameter("Moving", AnimatorControllerParameterType.Bool);
                var states = controller.layers[0].stateMachine;
                var standing = states.AddState("Standing Idle");
                standing.motion = idle;
                states.defaultState = standing;
                var walking = states.AddState("Walking");
                walking.motion = walk;
                var move = standing.AddTransition(walking);
                move.hasExitTime = false;
                move.duration = .14f;
                move.AddCondition(AnimatorConditionMode.If, 0, "Moving");
                var stop = walking.AddTransition(standing);
                stop.hasExitTime = false;
                stop.duration = .14f;
                stop.AddCondition(AnimatorConditionMode.IfNot, 0, "Moving");
            }

            var layers=controller.layers;
            layers[0].iKPass=true;
            controller.layers=layers;
            if(!controller.parameters.Any(p=>p.name=="GestureTime"))
                controller.AddParameter("GestureTime",AnimatorControllerParameterType.Float);
            if(!controller.parameters.Any(p=>p.name=="WalkRate"))
                controller.AddParameter(new AnimatorControllerParameter
                {name="WalkRate",type=AnimatorControllerParameterType.Float,defaultFloat=1});
            var walkState=controller.layers[0].stateMachine.states.Single(child=>child.state.name=="Walking").state;
            walkState.speedParameter="WalkRate";
            walkState.speedParameterActive=true;
            EditorUtility.SetDirty(walkState);
            EditorUtility.SetDirty(controller);
            ConfigureGesture(controller,"Door Push",door);
            ConfigureGesture(controller,"Fit Boots",boots);
            ConfigureGesture(controller,"Fit Equipment",equipment);

            var scene = EditorSceneManager.OpenScene(Scene);
            var session = UnityEngine.Object.FindAnyObjectByType<CampusSession>();
            var worker = session.dressingHuman.GetComponent<CampusSketchfabWorker>();
            var animator = worker.visual.GetComponent<Animator>();
            if (animator == null) animator = worker.visual.gameObject.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            worker.locomotion = animator;
            worker.dressingView = session.dressingView;
            InstallArms(worker);
            var view=session.dressingView;
            foreach(var old in new[]{view.leftHand,view.rightHand,view.leftSleeve,view.rightSleeve})
                if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            view.leftHand=view.rightHand=view.leftSleeve=view.rightSleeve=null;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Mixamo locomotion to FactoryCampus.");
            AssetDatabase.SaveAssets();
            Debug.Log("CAMPUS MIXAMO: idle, walk, door and two PPE clips assigned; legacy first-person meshes removed.");
        }
        static void ConfigureGesture(AnimatorController controller,string name,AnimationClip clip)
        {
            var states=controller.layers[0].stateMachine;
            var state=states.states.Select(child=>child.state).FirstOrDefault(item=>item.name==name);
            if(state==null)state=states.AddState(name);
            state.motion=clip;
            state.timeParameter="GestureTime";
            state.timeParameterActive=true;
            EditorUtility.SetDirty(state);
        }

        static void InstallArms(CampusSketchfabWorker worker)
        {
            var renderers=worker.visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var source=renderers.First(renderer=>renderer.sharedMesh.name=="WorkerTorso");
            var mesh=source.sharedMesh;
            var weights=mesh.boneWeights;
            var bones=source.bones;
            SkinnedMeshRenderer BuildArm(string side,SkinnedMeshRenderer renderer)
            {
                bool[] armBone=bones.Select(bone=>bone!=null&&bone.name.Contains(side,StringComparison.OrdinalIgnoreCase)&&
                    (bone.name.Contains("Arm",StringComparison.OrdinalIgnoreCase)||bone.name.Contains("Hand",StringComparison.OrdinalIgnoreCase))).ToArray();
                bool IsArm(int vertex)
                {
                    var weight=weights[vertex];
                    float amount=(armBone[weight.boneIndex0]?weight.weight0:0)+(armBone[weight.boneIndex1]?weight.weight1:0)+
                        (armBone[weight.boneIndex2]?weight.weight2:0)+(armBone[weight.boneIndex3]?weight.weight3:0);
                    return amount>.5f;
                }
                var triangles=mesh.triangles;
                var armTriangles=new System.Collections.Generic.List<int>();
                for(int i=0;i<triangles.Length;i+=3)
                {
                    int count=(IsArm(triangles[i])?1:0)+(IsArm(triangles[i+1])?1:0)+(IsArm(triangles[i+2])?1:0);
                    if(count<2)continue;
                    armTriangles.Add(triangles[i]);armTriangles.Add(triangles[i+1]);armTriangles.Add(triangles[i+2]);
                }
                if(armTriangles.Count==0)throw new InvalidOperationException("Missing imported arm triangles: "+side);
                var assetPath=Folder+(side=="Left"?"First Person Worker Arms.asset":"First Person Worker Right Arm.asset");
                var armMesh=AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                if(armMesh==null)
                {
                    armMesh=UnityEngine.Object.Instantiate(mesh);
                    AssetDatabase.CreateAsset(armMesh,assetPath);
                }
                armMesh.name="First Person Worker "+side+" Arm";
                armMesh.triangles=armTriangles.ToArray();
                EditorUtility.SetDirty(armMesh);
                if(renderer==null)
                {
                    var arms=new GameObject("First Person / "+side+" Worker Arm");
                    arms.transform.SetParent(source.transform,false);
                    arms.layer=31;
                    renderer=arms.AddComponent<SkinnedMeshRenderer>();
                }
                renderer.name="First Person / "+side+" Worker Arm";
                renderer.sharedMesh=armMesh;
                renderer.sharedMaterial=source.sharedMaterial;
                renderer.bones=bones;
                renderer.rootBone=source.rootBone;
                renderer.localBounds=source.localBounds;
                renderer.updateWhenOffscreen=true;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.enabled=false;
                Debug.Log("CAMPUS MIXAMO: "+side+" first-person arm has "+armTriangles.Count/3+" imported skin triangles.");
                return renderer;
            }
            worker.firstPersonArms=BuildArm("Left",worker.firstPersonArms);
            worker.firstPersonRightArm=BuildArm("Right",worker.firstPersonRightArm);

            var head=bones.FirstOrDefault(bone=>bone!=null&&
                bone.name.Replace("mixamorig:","").Replace("mixamorig_","")=="Head");
            if(head==null)throw new InvalidOperationException("Imported worker head bone was not found.");
            foreach(var ppe in new[]{worker.human.goggles,worker.human.helmet})
                if(ppe!=null&&ppe.transform.parent!=head)ppe.transform.SetParent(head,true);
        }
    }
}
