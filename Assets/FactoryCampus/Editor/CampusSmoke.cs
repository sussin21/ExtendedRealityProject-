using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FactorySafety.Campus;

namespace FactorySafety.CampusEditor
{
    [InitializeOnLoad]
    public static class CampusSmoke
    {
        const string Key="FactoryCampus.Smoke";
        const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
        static int frames;
        static int dressingShot;
        static bool lockerRequested;
        static int completionFrames;
        static CampusSmoke(){EditorApplication.update+=Tick;}
        public static void RunVisual(){CampusCapture.Run();Run();}
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/FactoryCampus.unity");
            CampusBuilder.ValidateScene();
            SessionState.SetBool(Key,true);SessionState.SetFloat(Key+"Start",(float)EditorApplication.timeSinceStartup);
            EditorApplication.isPlaying=true;
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false))return;
            if(EditorApplication.timeSinceStartup-SessionState.GetFloat(Key+"Start",0)>100){Fail(new Exception("Play-mode timeout"));return;}
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||++frames<30)return;
            try
            {
                var session=UnityEngine.Object.FindAnyObjectByType<CampusSession>();
                if(session==null)throw new Exception("Session runtime manquante");
                if(UnityEngine.Object.FindAnyObjectByType<CampusPatrol>()!=null)throw new Exception("PNJ encore present");
                session.DiagnosticsMode=true;
                var worker=(FactorySafety.WorkerSafetyPanel)typeof(CampusSession).GetField("worker",Flags).GetValue(session);
                if(worker==null)return;
                var outfit=(FactorySafety.WorkerOutfitCheck)typeof(FactorySafety.WorkerSafetyPanel).GetField("outfit",Flags).GetValue(worker);
                for(int i=0;i<5;i++)if(!outfit.Selected[i])outfit.Toggle(i);
                if(!outfit.Validate())throw new Exception("Tenue refusee");
                typeof(FactorySafety.WorkerSafetyPanel).GetField("outfitFinished",Flags).SetValue(worker,true);
                if(!session.Dressed)
                {
                    if(!lockerRequested)
                    {
                        typeof(CampusSession).GetMethod("StartCase",Flags).Invoke(session,new object[]{0});
                        CampusStation job=null,locker=null;
                        foreach(var station in session.stations){if(station.kind==StationKind.Action&&station.action==TaskAction.Job)job=station;if(station.kind==StationKind.Dressing)locker=station;}
                        if(job==null||locker==null)throw new Exception("Ordre/casier manquant");
                        session.Use(job);typeof(CampusSession).GetMethod("CloseModal",Flags).Invoke(session,null);session.Use(locker);lockerRequested=true;
                    }
                    float[] milestones={.15f,.35f,.55f,.80f,.97f};
                    if(dressingShot<milestones.Length&&session.dressingHuman.DressingProgress>milestones[dressingShot])
                    {
                        string folder="CampusPreviews/BlenderCharacter/Dressing";System.IO.Directory.CreateDirectory(folder);
                        var camera=session.player.view;CampusCapture.Capture(camera,camera.transform.position,camera.transform.position+camera.transform.forward,System.IO.Path.Combine(folder,"Habillage_"+dressingShot+".png"));dressingShot++;
                    }
                    return;
                }
                if(session.Blocked){if(++completionFrames>30)throw new Exception("Controles non rendus apres habillage au casier");return;}
                if(!session.dressingView.GlassesGestureSeen||!session.dressingView.HelmetGestureSeen)throw new Exception("Gestes EPI incomplets");
                var mirror=UnityEngine.Object.FindAnyObjectByType<CampusMirror>();
                if(!mirror.Ready||mirror.RenderCount<2)throw new Exception("Le miroir ne produit pas de reflet anime");
                if(!session.dressingHuman.helmet.activeSelf||!session.dressingHuman.goggles.activeSelf)throw new Exception("Casque/lunettes non equipes");
                if(!worker.Ready||worker.Lesson.Complete)throw new Exception("La tenue ne doit pas imposer le questionnaire.");
                bool openDoor=false;foreach(var portal in UnityEngine.Object.FindObjectsByType<CampusDoubleDoor>())if(portal.IsOpen)openDoor=true;
                if(!openDoor)
                {
                    var portal=UnityEngine.Object.FindAnyObjectByType<CampusDoubleDoor>();var cc=session.player.GetComponent<CharacterController>();cc.enabled=false;
                    session.player.transform.position=portal.transform.TransformPoint(new Vector3(0,.1f,-1.05f));cc.enabled=true;return;
                }
                var start=typeof(CampusSession).GetMethod("StartCase",Flags);
                var close=typeof(CampusSession).GetMethod("CloseModal",Flags);
                var apply=typeof(CampusSession).GetMethod("Apply",Flags);
                int actions=0;
                for(int id=0;id<3;id++)foreach(bool guided in new[]{true,false})
                {
                    typeof(CampusSession).GetField("guided",Flags).SetValue(session,guided);
                    start.Invoke(session,new object[]{id});
                    if(session.Blocked)throw new Exception("Mission bloquee apres preparation");
                    foreach(var task in session.Mission.Tasks())
                    {
                        var needed=session.Mission.Required(task);
                        if(needed!=Equipment.None)
                        {
                            CampusStation rack=null;foreach(var station in session.stations)if(station.kind==StationKind.Tool&&station.tool==needed)rack=station;
                            if(rack==null)throw new Exception("Outil introuvable");session.Use(rack);
                        }
                        CampusStation target=null;
                        foreach(var station in session.stations)if(station.kind==StationKind.Action&&station.action==task&&(station.caseId<0||station.caseId==id)){target=station;break;}
                        if(target==null)throw new Exception("Poste runtime absent : "+task);
                        bool selectable=false;var position=target.transform.position;position.y=.1f;
                        for(int cycle=0;cycle<session.stations.Length;cycle++)if(session.TargetNear(position,cycle)==target){selectable=true;break;}
                        if(!selectable)throw new Exception("Poste non selectionnable : "+task);
                        session.Use(target);
                        if(task==TaskAction.Diagnose||task==TaskAction.Hazards||task==TaskAction.Adjust||task==TaskAction.Report)
                        {
                            int choice=task==TaskAction.Diagnose?session.Mission.Case.Diagnosis:task==TaskAction.Adjust?session.Mission.Case.Adjustment:task==TaskAction.Report?0:-1;
                            apply.Invoke(session,new object[]{task,choice,session.Mission.Case.Risks});
                        }
                        close.Invoke(session,null);
                        if(!session.Mission.Done(task))throw new Exception("Interaction refusee : "+id+" "+task+" "+session.Mission.Feedback);
                        actions++;
                    }
                    if(session.Blocked)throw new Exception("Le bilan ne doit pas bloquer le deplacement");
                    if(!session.Mission.Complete||session.Mission.Score!=100)throw new Exception("Mission runtime incomplete");
                }
                start.Invoke(session,new object[]{0});
                CampusStation quiz=null;foreach(var station in session.stations)if(station.kind==StationKind.Questionnaire)quiz=station;
                if(quiz==null)throw new Exception("Borne facultative manquante");session.Use(quiz);
                if((string)typeof(CampusSession).GetField("modal",Flags).GetValue(session)!="quiz")throw new Exception("La borne n'ouvre pas le questionnaire");
                int[] answers={0,1,2,0,1,2};while(!worker.Lesson.Complete){worker.Lesson.Choose(answers[worker.Lesson.Stage]);worker.Lesson.Next();}
                Debug.Log("CAMPUS_NEW_FLOW_PASS : habillage anime termine, porte ouverte par proximite, missions possibles sans quiz, borne facultative verifiee.");
                Debug.Log("CAMPUS_RUNTIME_PASS : "+actions+" interactions, tenue et 6 situations, 3 missions dans les 2 modes. Aucun profil utilisateur modifie.");
                SessionState.SetBool(Key,false);if(Application.isBatchMode)EditorApplication.Exit(0);else EditorApplication.isPlaying=false;
            }
            catch(Exception e){Fail(e);}
        }
        static void Fail(Exception e){SessionState.SetBool(Key,false);Debug.LogException(e);if(Application.isBatchMode)EditorApplication.Exit(2);else EditorApplication.isPlaying=false;}
    }
}






