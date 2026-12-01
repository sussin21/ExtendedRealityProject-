using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using FactorySafety.Campus;

namespace FactorySafety.CampusEditor
{
    // Real-time regression: all six portals, both approach directions, visible hand,
    // spring overshoot, actual CharacterController passage and complete reclosure.
    [InitializeOnLoad]
    public static class CampusDoorReview
    {
        const string Key="Campus.DoorReview";
        static CampusDoubleDoor[] doors;
        static int trial,shot,lastFrame=-1;
        static float started=-1,peak,travel;
        static bool gesture;
        static CampusDoorReview(){EditorApplication.update+=Tick;}
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/FactoryCampus.unity");
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            if(Time.frameCount<5||Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
            try
            {
                var session=UnityEngine.Object.FindAnyObjectByType<CampusSession>();if(session==null||session.player==null)return;
                session.DiagnosticsMode=true;
                if(doors==null)
                {
                    typeof(CampusSession).GetMethod("StartCase",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(session,new object[]{0});
                    doors=UnityEngine.Object.FindObjectsByType<CampusDoubleDoor>();Array.Sort(doors,(a,b)=>a.name.CompareTo(b.name));
                }
                var player=session.player;var motor=player.GetComponent<CharacterController>();var portal=doors[trial/2];float side=trial%2==0?1:-1;
                if(started<0)
                {
                    motor.enabled=false;player.transform.SetPositionAndRotation(portal.transform.TransformPoint(new Vector3(-.45f,.1f,-1.05f*side)),portal.transform.rotation*Quaternion.Euler(0,side>0?0:180,0));motor.enabled=true;
                    player.SetLook(12);started=Time.time;peak=0;travel=-1.05f;gesture=false;shot=0;
                }
                float t=Time.time-started;peak=Mathf.Max(peak,Mathf.Abs(portal.OpeningAngle));gesture|=session.dressingView.PushingDoor&&session.dressingView.HandsVisible;
                string folder="CampusPreviews/BlenderCharacter/Doors";System.IO.Directory.CreateDirectory(folder);
                if(trial==0&&shot<3&&t>new[]{.13f,.32f,.66f}[shot])
                {
                    var camera=player.view;CampusCapture.Capture(camera,camera.transform.position,camera.transform.position+camera.transform.forward,folder+"/DoorPush_"+shot+".png");shot++;
                }
                if(t>.65f&&t<1.8f)
                {
                    motor.Move(portal.transform.TransformDirection(new Vector3(0,-1,side*2.8f))*Time.deltaTime);
                    travel=Mathf.Max(travel,portal.transform.InverseTransformPoint(player.transform.position).z*side);
                }
                if(t>2&&t<2.15f){motor.enabled=false;player.transform.position=portal.transform.TransformPoint(new Vector3(-.45f,.1f,3.8f*side));motor.enabled=true;}
                if(t<5.8f)return;
                if(!gesture)throw new Exception("Main invisible : "+portal.name+" sens "+side);
                if(peak<96||peak>112)throw new Exception("Amorti incorrect : "+peak);
                if(travel<1)throw new Exception("Passage bloque : "+portal.name+" / "+travel);
                if(Mathf.Abs(portal.OpeningAngle)>2)throw new Exception("Porte non refermee : "+portal.name);
                Debug.Log("DOOR_PASS : "+portal.name+" / sens "+side+" / amplitude "+peak+" / passage "+travel);
                trial++;started=-1;
                if(trial==doors.Length*2)
                {
                    Debug.Log("CAMPUS_DOORS_PASS : 12 passages physiques, mains visibles, rebond amorti et fermeture des six doubles portes.");
                    SessionState.SetBool(Key,false);EditorApplication.isPlaying=false;
                }
            }
            catch(Exception error)
            {
                SessionState.SetBool(Key,false);Debug.LogException(error);EditorApplication.isPlaying=false;
            }
        }
    }
}

