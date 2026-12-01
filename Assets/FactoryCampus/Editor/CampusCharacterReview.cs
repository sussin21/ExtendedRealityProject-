using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FactorySafety.Campus;
using Object=UnityEngine.Object;
namespace FactorySafety.CampusEditor
{
    [InitializeOnLoad]
    public static class CampusCharacterReview
    {
        const string Key="Campus.CharacterReview";
        const string Folder="CampusPreviews/BlenderCharacter/";
        static int step,startFrame;
        static float started;
        static Vector3 origin;
        static float maxStride;
        static CampusCharacterReview(){EditorApplication.update+=Tick;}
        static void Shot(Camera c,string name)
        {
            Vector3 pos=c.transform.position;Quaternion rot=c.transform.rotation;float fov=c.fieldOfView;
            try{CampusCapture.Capture(c,pos,pos+c.transform.forward,Folder+name+".png");}
            finally{c.transform.SetPositionAndRotation(pos,rot);c.fieldOfView=fov;}
        }
        public static void Preview()
        {
            Directory.CreateDirectory(Folder);
            var s=Object.FindAnyObjectByType<CampusSession>();var h=s.dressingHuman;var c=s.player.view;
            h.transform.position=new Vector3(12.5f,0,-4.5f);h.SetDressingPose(1);c.cullingMask|=1<<30;
            CampusCapture.Capture(c,new Vector3(13.2f,1.5f,-6.5f),new Vector3(12.5f,1.1f,-4.5f),Folder+"Worker.png");
            CampusCapture.Capture(c,new Vector3(12.5f,1.65f,-5.25f),new Vector3(12.5f,1.55f,-4.5f),Folder+"Portrait.png");
            EditorSceneManager.OpenScene("Assets/Scenes/FactoryCampus.unity");
        }
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            SessionState.SetBool(Key,true);step=0;
            SessionState.SetFloat(Key+"timeout",(float)EditorApplication.timeSinceStartup);
            EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false))return;
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+"timeout",0)>40){Finish("TIMEOUT");return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            var s=Object.FindAnyObjectByType<CampusSession>();if(s==null)return;
            var p=s.player;var c=p.view;var h=s.dressingHuman;
            try
            {
                if(step==0)
                {
                    s.DiagnosticsMode=true;
                    typeof(CampusSession).GetMethod("StartCase",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(s,new object[]{0});
                    h.ApplyOutfit(new[]{true,true,true,true,true,false,false});
                    var cc=p.GetComponent<CharacterController>();cc.enabled=false;
                    p.transform.SetPositionAndRotation(new Vector3(0,.1f,-7),Quaternion.identity);cc.enabled=true;
                    p.SetLook(82);origin=p.transform.position;startFrame=Time.frameCount;started=Time.time;step=1;return;
                }
                if(step==1&&Time.time-started>.4f)
                {
                    if(Time.frameCount<=startFrame+3)throw new Exception("Frames not advancing");
                    foreach(var leg in new[]{h.leftLeg,h.rightLeg})
                    {
                        foreach(var r in leg.GetComponentsInChildren<Renderer>())
                            if((c.cullingMask&(1<<r.gameObject.layer))==0)throw new Exception("Lower body hidden");
                    }
                    if((c.cullingMask&(1<<30))!=0)throw new Exception("Head visible in first person");
                    Shot(c,"LookDown_Idle");started=Time.time;step=2;return;
                }
                if(step==2)
                {
                    p.GetComponent<CharacterController>().Move(p.transform.forward*(1.8f*Time.deltaTime));
                    maxStride=Mathf.Max(maxStride,Quaternion.Angle(Quaternion.identity,h.leftLeg.localRotation));
                    if(Time.time-started<.75f)return;
                    Shot(c,"LookDown_Walk");
                    if(maxStride<3||Vector3.Distance(origin,p.transform.position)<.3f)throw new Exception("No locomotion");
                    p.SetLook(0);s.dressingView.PoseHands(.55f);Shot(c,"Hands_Glasses");
                    s.dressingView.PoseHands(.80f);Shot(c,"Hands_Helmet");
                    Finish("PASS frames="+(Time.frameCount-startFrame)+" stride="+maxStride+" movement="+Vector3.Distance(origin,p.transform.position));
                }
            }
            catch(Exception e){Finish("FAIL "+e);}
        }
        static void Finish(string result)
        {
            File.WriteAllText(Folder+"CharacterReview.txt",result);
            if(result.StartsWith("PASS"))Debug.Log("BLENDER_CHARACTER_REVIEW_"+result);else Debug.LogError(result);
            SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
        }
    }
}
