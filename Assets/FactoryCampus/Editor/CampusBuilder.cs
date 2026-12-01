using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using FactorySafety.Campus;
using Object=UnityEngine.Object;

namespace FactorySafety.CampusEditor
{
    [InitializeOnLoad]
    public static class CampusBuilder
    {
        const string Folder="Assets/FactoryCampus/Generated", Scene="Assets/Scenes/FactoryCampus.unity";
        static Material floor,wall,steel,dark,blue,teal,amber,red,white,glass;
        static readonly List<CampusStation> targets=new List<CampusStation>();
        static readonly List<CampusMachineRig> rigs=new List<CampusMachineRig>();
        static Mesh bevel;
        static CampusHuman dressingModel;
        static CampusBuilder()
        {
            EditorApplication.delayCall+=FirstOpen;
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=FirstOpen;};
        }
        static void FirstOpen()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=FirstOpen;return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!File.Exists(Scene))Build();
        }
        [MenuItem("Factory Campus/Construire le campus complet")]
        public static void Build()
        {
            if(EditorApplication.isPlaying){Debug.LogWarning("Quittez Play avant de construire le campus.");return;}
            Directory.CreateDirectory(Folder);Directory.CreateDirectory("Assets/Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            targets.Clear();rigs.Clear();
            floor=Mat("Concrete",new Color(.16f,.21f,.24f));wall=Mat("Wall",new Color(.48f,.56f,.6f));
            steel=Mat("Steel",new Color(.46f,.55f,.6f),.7f);dark=Mat("Graphite",new Color(.035f,.055f,.075f));
            blue=Mat("MachineBlue",new Color(.06f,.27f,.43f),.3f);teal=Mat("SafetyTeal",new Color(.03f,.53f,.45f));
            amber=Mat("SafetyAmber",new Color(1,.62f,.05f));red=Mat("SignalRed",new Color(.8f,.09f,.06f));
            white=Mat("Ivory",new Color(.8f,.85f,.83f));glass=Mat("Window",new Color(.12f,.24f,.32f),.5f);
            bevel=Bevel();
            var world=Group("01_CAMPUS / architecture");
            Box(world,"Dalle",new Vector3(0,-.15f,12),new Vector3(36,.3f,48),floor);
            Box(world,"Mur fond",new Vector3(0,2.1f,36),new Vector3(36,4.2f,.2f),wall);
            Box(world,"Facade",new Vector3(0,2.1f,-12),new Vector3(36,4.2f,.2f),wall);
            foreach(float x in new[]{-18f,18f})Box(world,"Mur lateral",new Vector3(x,2.1f,12),new Vector3(.2f,4.2f,48),wall);
            Box(world,"Plafond atelier",new Vector3(0,4.19f,12),new Vector3(36,.3f,48),dark);
            foreach(float x in new[]{-4f,4f})
            {
                WallZ(world,x,0,8);WallZ(world,x,12,26);WallZ(world,x,30,36);
                Door(world,new Vector3(x,0,10),true);Door(world,new Vector3(x,0,28),true);
            }
            foreach(float x in new[]{-11f,11f})
            {
                Box(world,"Separation ateliers",new Vector3(x,2.1f,22),new Vector3(14,4.2f,.18f),wall);
                Box(world,"Separation accueil",new Vector3(x,2.1f,0),new Vector3(14,4.2f,.18f),wall);
            }
            Box(world,"Separation entree gauche",new Vector3(-3,2.1f,0),new Vector3(2,4.2f,.18f),wall);
            Box(world,"Separation entree droite",new Vector3(3,2.1f,0),new Vector3(2,4.2f,.18f),wall);
            Door(world,new Vector3(0,0,0),false);
            for(int z=-10;z<36;z+=4)for(int x=-16;x<18;x+=4)
                Part(PrimitiveType.Cube,world,"Joint dalle",new Vector3(x,0,z),new Vector3(3.98f,.008f,.018f),dark);
            foreach(float x in new[]{-3f,3f})Box(world,"Ligne circulation",new Vector3(x,.006f,16),new Vector3(.075f,.012f,32),teal,false);
            for(int z=2;z<=30;z+=4)
            {
                var arrow=Box(world,"Sens circulation",new Vector3(0,.015f,z),new Vector3(.5f,.01f,.07f),teal,false);arrow.rotation=Quaternion.Euler(0,35,0);
                arrow=Box(world,"Sens circulation",new Vector3(.38f,.015f,z),new Vector3(.5f,.01f,.07f),teal,false);arrow.rotation=Quaternion.Euler(0,-35,0);
            }
            Lighting(world);
            Sign(world,"A / CONVOYEUR C-07",new Vector3(-10.8f,3.2f,21.83f),6);
            Sign(world,"B / PNEUMATIQUE P-12",new Vector3(10.8f,3.2f,21.83f),6);
            Sign(world,"MAGASIN / OUTILS & PIECES",new Vector3(-11,3.2f,35.82f),7);
            Sign(world,"C / PRESSE H-04",new Vector3(11,3.2f,35.82f),6);
            Sign(world,"FACTORY CAMPUS / ACCUEIL",new Vector3(0,3.2f,-.18f),7);
            CampusSignBuilder.Campus(world);
            Reception(world);Store();
            Machine(0,new Vector3(-11,0,11));Machine(1,new Vector3(11,0,11));Machine(2,new Vector3(11,0,29));
            DressingRoom(world);StorageDecor(world);
            var manager=Group("05_FORMATION").gameObject.AddComponent<CampusSession>();
            manager.dressingHuman=dressingModel;manager.stations=targets.ToArray();manager.machines=rigs.ToArray();
            foreach(var rig in rigs)rig.session=manager;
            var player=Group("06_JOUEUR");player.position=new Vector3(0,.1f,-7);
            var cc=player.gameObject.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.28f;cc.center=new Vector3(0,.9f,0);cc.stepOffset=.25f;
            var control=player.gameObject.AddComponent<CampusPlayer>();control.session=manager;manager.player=control;
            var eye=Group("Camera",player);eye.localPosition=new Vector3(0,1.65f,0);
            var camera=eye.gameObject.AddComponent<Camera>();camera.tag="MainCamera";camera.fieldOfView=68;camera.nearClipPlane=.04f;camera.farClipPlane=90;camera.allowMSAA=true;
            eye.gameObject.AddComponent<AudioListener>();control.view=camera;
            var dressView=CampusArtBuilder.DressingRig(control,dressingModel);manager.dressingView=dressView;
            Object.FindAnyObjectByType<CampusMirror>().viewer=camera;
            control.hand=Group("Main",eye);control.hand.localPosition=new Vector3(.3f,-.28f,.55f);
            BakeNavigation(world);
            EditorSceneManager.SaveScene(scene,Scene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true),new EditorBuildSettingsScene("Assets/Scenes/FactorySafety.unity",true)};
            AssetDatabase.SaveAssets();
            Debug.Log("CAMPUS_READY | 6 espaces | 3 cas | "+targets.Count+" postes | "+rigs.Count+" machines");
            ValidateScene();
        }
        static void WallZ(Transform p,float x,float a,float b)
        {
            Box(p,"Cloison atelier",new Vector3(x,2.1f,(a+b)/2),new Vector3(.18f,4.2f,b-a),wall);
            Box(p,"Plinthe",new Vector3(x,.18f,(a+b)/2),new Vector3(.22f,.36f,b-a),dark);
        }
        static void Door(Transform p,Vector3 pos,bool side)
        {
            var g=Group("Passage ouvert",p);g.position=pos;g.rotation=Quaternion.Euler(0,side?90:0,0);
            LocalBox(g,"Montant",new Vector3(-1.94f,1.55f,0),new Vector3(.25f,3.1f,.34f),steel);
            LocalBox(g,"Montant",new Vector3(1.94f,1.55f,0),new Vector3(.25f,3.1f,.34f),steel);
            LocalBox(g,"Separation au dessus porte",new Vector3(0,3.68f,0),new Vector3(4.2f,1.24f,.2f),wall);
            LocalBox(g,"Linteau",new Vector3(0,3.15f,0),new Vector3(4.13f,.16f,.34f),teal);
            LocalBox(g,"Seuil marquage",new Vector3(0,.008f,0),new Vector3(3.6f,.012f,.4f),amber,false);
            foreach(float x in new[]{-1.817f,1.817f})
                LocalBox(g,"Joint de dormant",new Vector3(x,1.54f,0),new Vector3(.018f,3.05f,.11f),dark,false);
            CampusArtBuilder.Doors(p,pos,side,side ? (pos.z<0 ? "VESTIAIRE" : pos.x<0 ? (pos.z<20?"ATELIER A":"MAGASIN") : (pos.z<20?"ATELIER B":"ATELIER C")) : "GALERIE");
        }
        static void Lighting(Transform p)
        {
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.4f,.46f,.52f);
            var sun=Group("Lumiere globale",p).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=.65f;sun.transform.rotation=Quaternion.Euler(65,-25,0);sun.shadows=LightShadows.Soft;
            for(int z=-7;z<36;z+=9)foreach(float x in new[]{-11f,0,11f})
            {
                Box(p,"Reglette LED",new Vector3(x,3.95f,z),new Vector3(.3f,.08f,3),white,false);
                var node=Group("Eclairage atelier",p);node.position=new Vector3(x,3.5f,z);
                var light=node.gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=12;light.intensity=2.1f;
                Box(p,"Poutre",new Vector3(x,4.05f,z),new Vector3(6,.15f,.18f),steel,false);
            }
        }
        static void Reception(Transform p)
        {
            var desk=Group("02_ACCUEIL",p);
            Box(desk,"Bureau",new Vector3(0,.9f,-4),new Vector3(3.8f,.12f,1.2f),white);
            foreach(float x in new[]{-1.6f,1.6f})Box(desk,"Pied bureau",new Vector3(x,.43f,-4),new Vector3(.12f,.86f,.8f),steel);
            Tablet(desk,new Vector3(0,1.2f,-4.15f),"ORDRES / RAPPORTS");
            Action(desk,-1,TaskAction.Job,new Vector3(-.65f,1.1f,-4.5f),"Lire l'ordre de travail",false);
            Action(desk,-1,TaskAction.Report,new Vector3(.65f,1.1f,-4.5f),"Deposer le compte rendu",false);
            Tablet(desk,new Vector3(-9,1.25f,-8),"FORMATION / QUESTIONNAIRE");
            var quiz=Action(desk,-1,TaskAction.Job,new Vector3(-9,1.3f,-8.3f),"Ouvrir le questionnaire (facultatif)",false);quiz.kind=StationKind.Questionnaire;
            var info=Action(desk,-1,TaskAction.Job,new Vector3(-7,1.3f,-8),"Consulter les consignes du campus",false);info.kind=StationKind.Information;

            Box(desk,"Banquette",new Vector3(-10,.5f,-5),new Vector3(4,.15f,.8f),blue);
            Box(desk,"Dossier banquette",new Vector3(-10,.95f,-4.7f),new Vector3(4,.85f,.12f),blue);
        }
        static void DressingRoom(Transform p)
        {
            var locker=Group("VESTIAIRE",p);
            WallZ(locker,6,-12,-8);WallZ(locker,6,-4,0);Door(locker,new Vector3(6,0,-6),true);
            dressingModel=CampusArtBuilder.Human(locker,new Vector3(0,0,-7),false);
            var mirror=Group("Miroir plein pied / controle de la tenue",locker);mirror.position=new Vector3(15,1.3f,-11.82f);
            var surface=LocalBox(mirror,"Surface miroir",Vector3.zero,new Vector3(2.46f,2.50f,.025f),glass,false);surface.gameObject.layer=29;
            var reflection=mirror.gameObject.AddComponent<CampusMirror>();reflection.surface=surface.GetComponent<Renderer>();
            foreach(float x in new[]{-1.25f,1.25f})LocalBox(mirror,"Cadre vertical",new Vector3(x,0,0),new Vector3(.08f,2.6f,.08f),steel,false);
            foreach(float y in new[]{-1.27f,1.27f})LocalBox(mirror,"Cadre horizontal",new Vector3(0,y,0),new Vector3(2.58f,.08f,.08f),steel,false);
            Box(locker,"Emplacement habillage",new Vector3(15,.012f,-9.1f),new Vector3(1.1f,.015f,1.1f),teal,false);
            Sign(locker,"MON VESTIAIRE / MIROIR",new Vector3(15,3,-11.75f),5);
            var mirrorSign=locker.GetChild(locker.childCount-1);mirrorSign.rotation=Quaternion.Euler(0,180,0);
            var mirrorLight=Group("Eclairage du miroir",locker).gameObject.AddComponent<Light>();mirrorLight.transform.position=new Vector3(15,2.65f,-10.2f);mirrorLight.type=LightType.Point;mirrorLight.range=5;mirrorLight.intensity=2.8f;
            CampusArtBuilder.Helmet(locker,new Vector3(11.8f,.57f,-7));
            var dressing=Action(locker,-1,TaskAction.Job,new Vector3(10,1.2f,-8),"Ouvrir mon casier / choisir la tenue",false);
            dressing.kind=StationKind.Dressing;
            for(int i=0;i<5;i++)
            {
                CampusArtBuilder.Locker(locker,new Vector3(8+i*1.2f,0,-9),i+1,dressingModel);
            }
            Sign(locker,"VESTIAIRE / TENUE & PREVENTION",new Vector3(10,2.65f,-8.8f),6);
            CampusBlenderAssets.Spawn("Locker_Bench",locker,new Vector3(10,0,-7));
            var benchCollision=Group("Collision banc",locker).gameObject.AddComponent<BoxCollider>();benchCollision.transform.position=new Vector3(10,.28f,-7);benchCollision.size=new Vector3(5,.56f,.8f);
        }
        static void Store()
        {
            var p=Group("03_MAGASIN");
            Equipment[] tools={Equipment.Padlock,Equipment.Tester,Equipment.Spanner,Equipment.Sensor,Equipment.Coupling,Equipment.LimitSwitch,Equipment.Motor};
            for(int i=0;i<tools.Length;i++)
            {
                var pos=new Vector3(-15.5f+(i%4)*2.8f,1.1f,25+(i/4)*5.5f);
                Box(p,"Etabli magasin",new Vector3(pos.x,.85f,pos.z),new Vector3(2.3f,.16f,1.1f),steel);
                foreach(float x in new[]{-.85f,.85f})Box(p,"Pied etabli",new Vector3(pos.x+x,.4f,pos.z),new Vector3(.12f,.8f,.8f),dark);
                ToolModel(p,tools[i],pos);
                var node=Group("Prendre "+tools[i],p);node.position=pos+new Vector3(0,0,-.45f);
                var target=node.gameObject.AddComponent<CampusStation>();target.kind=StationKind.Tool;target.tool=tools[i];target.label="Prendre : "+CampusMission.ToolName(tools[i]);targets.Add(target);
                Sign(p,CampusMission.ToolName(tools[i]).ToUpperInvariant(),pos+new Vector3(0,.6f,.35f),2.2f);
            }
            CampusSketchfabPanel.Add(p,new Vector3(-15.5f,.8f,35.3f));
            Sign(p,"CHOISIR LA PIECE D'APRES LE DIAGNOSTIC",new Vector3(-11,2.5f,34.8f),9);
        }
        static void ToolModel(Transform p,Equipment tool,Vector3 pos)
        {
            if(tool==Equipment.Padlock)
            {
                Box(p,"Cadenas rouge",pos,new Vector3(.28f,.28f,.14f),red,false);
                foreach(float x in new[]{-.1f,.1f})Part(PrimitiveType.Cylinder,p,"Anse",pos+new Vector3(x,.24f,0),new Vector3(.035f,.12f,.035f),steel);
                Box(p,"Anse",pos+new Vector3(0,.35f,0),new Vector3(.23f,.035f,.035f),steel,false);
            }
            else if(tool==Equipment.Spanner)
            {
                Box(p,"Manche cle",pos,new Vector3(.11f,.07f,.65f),steel,false);
                foreach(float x in new[]{-.1f,.1f})Box(p,"Machoire cle",pos+new Vector3(x,0,.35f),new Vector3(.08f,.08f,.18f),steel,false);
                Box(p,"Tete cle",pos+new Vector3(0,0,.27f),new Vector3(.28f,.08f,.08f),steel,false);
            }
            else if(tool==Equipment.Tester)
            {
                Box(p,"Controleur",pos,new Vector3(.3f,.4f,.14f),amber,false);
                Box(p,"Ecran controleur",pos+new Vector3(0,.08f,-.08f),new Vector3(.23f,.12f,.02f),glass,false);
                var dial=Part(PrimitiveType.Cylinder,p,"Selecteur",pos+new Vector3(0,-.1f,-.09f),new Vector3(.1f,.02f,.1f),dark);dial.rotation=Quaternion.Euler(90,0,0);
            }
            else if(tool==Equipment.Coupling)
            {
                var coupling=Part(PrimitiveType.Cylinder,p,"Raccord",pos,new Vector3(.2f,.22f,.2f),steel);coupling.rotation=Quaternion.Euler(90,0,0);
                Part(PrimitiveType.Cylinder,p,"Bague bleue",pos+new Vector3(0,0,-.18f),new Vector3(.24f,.035f,.24f),blue).rotation=coupling.rotation;
            }
            else if(tool==Equipment.Motor)
                Part(PrimitiveType.Cylinder,p,"Moteur",pos,new Vector3(.6f,.4f,.6f),blue).rotation=Quaternion.Euler(90,0,0);
            else
            {
                Box(p,"Capteur",pos,new Vector3(.3f,.34f,.22f),teal,false);
                Part(PrimitiveType.Sphere,p,"Lentille",pos+new Vector3(0,0,-.12f),Vector3.one*.13f,glass);
                if(tool==Equipment.LimitSwitch)Box(p,"Levier detecteur",pos+new Vector3(0,.3f,0),new Vector3(.04f,.32f,.04f),steel,false);
            }
        }
        static void Machine(int id,Vector3 origin)
        {
            var definition=CaseDefinition.Get(id);var p=Group("04_ATELIER_"+definition.Code);p.position=origin;
            var rig=p.gameObject.AddComponent<CampusMachineRig>();rig.caseId=id;rigs.Add(rig);
            // Main machine silhouettes differ: conveyor, cylinder-driven pusher, hydraulic press.
            LocalBox(p,"Socle",new Vector3(0,.3f,0),new Vector3(5.2f,.6f,2.2f),dark);
            LocalBox(p,"Chassis",new Vector3(0,.95f,0),new Vector3(5.2f,.3f,2.2f),blue);
            var moving=new List<Transform>();
            if(id==0)
            {
                for(int i=0;i<10;i++)
                {
                    var r=Part(PrimitiveType.Cylinder,p,"Rouleau",origin+new Vector3(-2.2f+i*.49f,1.15f,0),new Vector3(.25f,.95f,.25f),steel);r.rotation=Quaternion.Euler(90,0,0);moving.Add(r);
                    LocalBox(p,"Palier",new Vector3(-2.2f+i*.49f,1.1f,-1.02f),new Vector3(.3f,.25f,.12f),teal);
                }
                var carton=Mat("Cardboard",new Color(.52f,.33f,.15f));LocalBox(p,"Colis",new Vector3(-1.5f,1.6f,.1f),new Vector3(.7f,.65f,.7f),carton);
                LocalBox(p,"Ruban colis",new Vector3(-1.5f,1.93f,.1f),new Vector3(.1f,.02f,.7f),white,false);
            }
            else if(id==1)
            {
                foreach(float x in new[]{-1.8f,1.8f})
                    Part(PrimitiveType.Cylinder,p,"Verin pneumatique",origin+new Vector3(x,1.4f,.1f),new Vector3(.45f,.8f,.45f),steel).rotation=Quaternion.Euler(0,0,90);
                var move=Group("Poussoir anime",p);move.localPosition=Vector3.zero;
                LocalBox(move,"Plateau mobile",new Vector3(0,1.6f,0),new Vector3(1.1f,.5f,1.7f),teal);moving.Add(move);
                LocalBox(p,"Tuyau air",new Vector3(2.1f,1.15f,.7f),new Vector3(1.5f,.08f,.08f),blue,false);
            }
            else
            {
                foreach(float x in new[]{-1.9f,1.9f})LocalBox(p,"Montant presse",new Vector3(x,1.85f,.3f),new Vector3(.5f,3.1f,.7f),blue);
                LocalBox(p,"Traverse presse",new Vector3(0,3.2f,.3f),new Vector3(4.5f,.55f,1),blue);
                Part(PrimitiveType.Cylinder,p,"Verin hydraulique",origin+new Vector3(0,2.6f,.3f),new Vector3(.65f,.6f,.65f),steel);
                var move=Group("Coulisseau anime",p);LocalBox(move,"Plateau presse",new Vector3(0,1.8f,.3f),new Vector3(2.8f,.28f,1.4f),steel);moving.Add(move);
                rig.restraint=LocalBox(p,"Retenue mecanique",new Vector3(.9f,1.4f,-.1f),new Vector3(.25f,.9f,.25f),amber);rig.restraint.gameObject.SetActive(false);
            }
            rig.animatedParts=moving.ToArray();
            var motor=Part(PrimitiveType.Cylinder,p,"Moteur electrique",origin+new Vector3(-2.1f,.7f,1.4f),new Vector3(.6f,.5f,.6f),blue);motor.rotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<6;i++)Part(PrimitiveType.Cylinder,p,"Ailette moteur",origin+new Vector3(-2.1f,.7f,1.1f+i*.12f),new Vector3(.68f,.02f,.68f),steel).rotation=motor.rotation;
            var guard=Group("Protecteur articule",p);guard.localPosition=new Vector3(-1.6f,0,-1.2f);rig.guard=guard;
            LocalBox(guard,"Traverse haute",new Vector3(1.6f,1.95f,0),new Vector3(3.3f,.1f,.08f),amber,false);
            LocalBox(guard,"Traverse basse",new Vector3(1.6f,.8f,0),new Vector3(3.3f,.1f,.08f),amber,false);
            for(int i=0;i<14;i++)LocalBox(guard,"Grille protecteur",new Vector3(i*.245f,1.38f,0),new Vector3(.025f,1.15f,.025f),amber,false);
            rig.part=LocalBox(p,"Piece defectueuse",new Vector3(.65f,1.45f,-.8f),new Vector3(.28f,.3f,.2f),red,false);
            rig.healthyPart=LocalBox(p,"Piece neuve",new Vector3(.65f,1.45f,-.8f),new Vector3(.28f,.3f,.2f),teal,false);rig.healthyPart.gameObject.SetActive(false);
            Object.DestroyImmediate(rig.part.gameObject);Object.DestroyImmediate(rig.healthyPart.gameObject);
            rig.part=CampusArtBuilder.Component(p,id,new Vector3(.65f,1.45f,-.8f),false);
            rig.healthyPart=CampusArtBuilder.Component(p,id,new Vector3(.65f,1.45f,-.8f),true);rig.healthyPart.gameObject.SetActive(false);
            var lamp=Part(PrimitiveType.Sphere,p,"Voyant etat",origin+new Vector3(2.4f,2.2f,.7f),Vector3.one*.22f,red);rig.lamp=lamp.GetComponent<Renderer>();
            LocalBox(p,"Support voyant",new Vector3(2.4f,1.6f,.7f),new Vector3(.04f,1.2f,.04f),steel,false);
            LocalBox(p,"Armoire electrique",new Vector3(-3.7f,1.1f,.5f),new Vector3(1.2f,2.2f,.6f),steel);
            LocalBox(p,"Porte armoire",new Vector3(-3.7f,1.1f,.18f),new Vector3(1.1f,2,.04f),blue,false);
            for(int i=0;i<4;i++)LocalBox(p,"Ventilation armoire",new Vector3(-3.7f,.35f+i*.08f,.14f),new Vector3(.7f,.03f,.03f),dark,false);
            Action(p,id,TaskAction.IsolateElectrical,origin+new Vector3(-3.7f,1.4f,.06f),"Sectionneur electrique");
            Action(p,id,TaskAction.LockElectrical,origin+new Vector3(-3.7f,.85f,.05f),"Poser le cadenas electrique");
            rig.electricLock=LocalBox(p,"Cadenas electrique pose",new Vector3(-3.5f,1.1f,-.05f),new Vector3(.15f,.2f,.1f),red,false).gameObject;
            if(definition.HasFluid)
            {
                Part(PrimitiveType.Cylinder,p,"Reservoir "+definition.Fluid,origin+new Vector3(3.6f,.9f,.7f),new Vector3(.9f,.9f,.9f),teal);
                Action(p,id,TaskAction.IsolateFluid,origin+new Vector3(3.6f,1.7f,.1f),"Vanne "+definition.Fluid);
                Action(p,id,TaskAction.LockFluid,origin+new Vector3(3.6f,1.2f,.1f),"Cadenas "+definition.Fluid);
                rig.fluidLock=LocalBox(p,"Cadenas circuit pose",new Vector3(3.85f,1.4f,.05f),new Vector3(.15f,.2f,.1f),red,false).gameObject;
                Part(PrimitiveType.Cylinder,p,"Manometre",origin+new Vector3(3.6f,2.05f,.05f),new Vector3(.4f,.04f,.4f),white).rotation=Quaternion.Euler(90,0,0);
                rig.needle=Group("Aiguille manometre",p);rig.needle.localPosition=new Vector3(3.6f,2.05f,-.01f);
                LocalBox(rig.needle,"Aiguille",new Vector3(0,.09f,0),new Vector3(.015f,.18f,.015f),dark,false);
            }
            Tablet(p,origin+new Vector3(-2.8f,1.25f,-3.2f),"HISTORIQUE / DIAGNOSTIC");
            Action(p,id,TaskAction.Clue0,origin+new Vector3(-3.1f,1.3f,-3.3f),"Lire l'historique",false);
            Action(p,id,TaskAction.Diagnose,origin+new Vector3(-2.5f,1.3f,-3.3f),"Choisir le diagnostic",false);
            Action(p,id,TaskAction.Clue1,origin+new Vector3(.65f,1.45f,-1.4f),"Observer la piece depuis l'exterieur",false);
            Action(p,id,TaskAction.Clue2,origin+new Vector3(-3.7f,2.4f,.15f),"Lire la plaque des energies");
            Action(p,id,TaskAction.Hazards,origin+new Vector3(3.4f,1.4f,-3),"Analyser les risques");
            Action(p,id,TaskAction.Stop,origin+new Vector3(2.2f,1.3f,-1.6f),"Commander l'arret");
            Action(p,id,TaskAction.Release,origin+new Vector3(3.4f,.8f,-.8f),"Traiter les energies residuelles");
            Action(p,id,TaskAction.Verify,origin+new Vector3(-2.4f,1.1f,-1.7f),"Verification simulee");
            Action(p,id,TaskAction.Cordon,origin+new Vector3(-2.5f,.9f,-2.6f),"Poser le balisage");
            Action(p,id,TaskAction.Permit,origin+new Vector3(3.4f,1.4f,-4.5f),"Valider le permis d'intervention");
            Action(p,id,TaskAction.Open,origin+new Vector3(-1.3f,1.2f,-1.4f),"Ouvrir le protecteur",false);
            Action(p,id,TaskAction.Remove,origin+new Vector3(.4f,1.4f,-1.6f),"Deposer la piece",false);
            Action(p,id,TaskAction.Fit,origin+new Vector3(.7f,1.4f,-1.6f),"Monter la piece neuve",false);
            Action(p,id,TaskAction.Adjust,origin+new Vector3(1.8f,1.4f,-1.8f),"Controler le reglage selon la fiche");
            Action(p,id,TaskAction.Close,origin+new Vector3(-1.3f,1.2f,-1.4f),"Fermer le protecteur",false);
            Action(p,id,TaskAction.Check,origin+new Vector3(2.3f,1.1f,-2.2f),"Controle statique final");
            if(definition.HasGravity)Action(p,id,TaskAction.Restrain,origin+new Vector3(1.4f,.9f,-1.5f),"Poser la retenue du coulisseau");
            var cordon=Group("Zone balisee",p);rig.cordon=cordon.gameObject;
            foreach(float x in new[]{-2.8f,2.8f})
            {
                Part(PrimitiveType.Cylinder,cordon,"Poteau balisage",origin+new Vector3(x,.5f,-2.3f),new Vector3(.08f,.5f,.08f),amber);
                Part(PrimitiveType.Cylinder,cordon,"Pied balisage",origin+new Vector3(x,.05f,-2.3f),new Vector3(.45f,.05f,.45f),dark);
            }
            Box(cordon,"Ruban",origin+new Vector3(0,.7f,-2.3f),new Vector3(5.6f,.08f,.025f),amber,false);
            cordon.gameObject.SetActive(false);
            rig.electricLock.SetActive(false);if(rig.fluidLock!=null)rig.fluidLock.SetActive(false);
            CampusArtBuilder.Console(p,id);
            for(int i=0;i<12;i++)
            {
                var stripe=LocalBox(p,"Perimetre maintenance",new Vector3(-2.7f+i*.49f,.01f,-2.8f),new Vector3(.25f,.015f,.12f),amber,false);stripe.rotation=Quaternion.Euler(0,-35,0);
            }
        }
        static void StorageDecor(Transform p)
        {
            for(int i=0;i<4;i++)
            {
                var pos=new Vector3(-16.5f+i*3,0,19.5f);
                Box(p,"Etagere",pos+Vector3.up*1.25f,new Vector3(2.5f,2.5f,.6f),dark);
                foreach(float y in new[]{.45f,1.25f,2.05f})
                {
                    Box(p,"Tablette",pos+new Vector3(0,y,-.2f),new Vector3(2.4f,.08f,.9f),steel);
                    for(int n=0;n<3;n++)Box(p,"Bac rangement",pos+new Vector3(-.7f+n*.7f,y+.22f,-.2f),new Vector3(.6f,.35f,.6f),n==1?teal:blue);
                }
            }
            for(int z=4;z<34;z+=7)foreach(float x in new[]{-17.7f,17.7f})
            {
                Box(p,"Fenetre atelier",new Vector3(x,2.5f,z),new Vector3(.06f,1.2f,3.8f),glass,false);
                Box(p,"Chassis fenetre",new Vector3(x,2.5f,z),new Vector3(.09f,1.3f,.07f),steel,false);
            }
        }
        static CampusStation Action(Transform parent,int id,TaskAction action,Vector3 position,string label,bool visible=true)
        {
            if(id>=0)
            {
                var origin=parent.position;
                switch(action) {
                    case TaskAction.Stop:position=origin+new Vector3(.95f,1.35f,-3.6f);break;
                    case TaskAction.Hazards:position=origin+new Vector3(-.75f,1.35f,-3.6f);break;
                    case TaskAction.Release:if(id==0)position=origin+new Vector3(.95f,1.1f,-3.6f);break;
                    case TaskAction.Adjust:position=origin+new Vector3(.6f,1.1f,-3.6f);break;
                    case TaskAction.Verify:position=origin+new Vector3(-.5f,1.1f,-3.6f);break;
                    case TaskAction.Check:position=origin+new Vector3(0,1.1f,-3.6f);break;
                }
            }
            var t=Group(label,parent);t.position=position;
            var station=t.gameObject.AddComponent<CampusStation>();station.caseId=id;station.action=action;station.label=label;targets.Add(station);return station;
        }
        static void Tablet(Transform p,Vector3 pos,string label)
        {
            Box(p,"Socle pupitre",pos+new Vector3(0,-.6f,.1f),new Vector3(.12f,1.2f,.15f),steel);
            Box(p,"Pupitre",pos,new Vector3(1.4f,.65f,.14f),dark);
            Box(p,"Ecran",pos+new Vector3(0,0,-.08f),new Vector3(1.25f,.5f,.02f),glass,false);
            Sign(p,label,pos+new Vector3(0,.5f,.05f),1.1f);
        }
        static void BakeNavigation(Transform p)
        {
            var sources=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(null,~0,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
            var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.28f;settings.agentHeight=1.8f;
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(new Vector3(0,1,12),new Vector3(37,8,49)),Vector3.zero,Quaternion.identity);
            if(data==null){Debug.LogWarning("NavMesh non genere : campus jouable sans patrouille.");return;}
            string path=Folder+"/CampusNavigation.asset";
            var previous=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if(previous!=null){EditorUtility.CopySerialized(data,previous);Object.DestroyImmediate(data);data=previous;}
            else AssetDatabase.CreateAsset(data,path);
            var nav=Group("Navigation patrouille",p).gameObject.AddComponent<CampusNavigation>();nav.data=data;

        }
        [MenuItem("Factory Campus/Verifier les references de la scene")]
        public static void ValidateScene()
        {
            var manager=Object.FindAnyObjectByType<CampusSession>();if(manager==null)throw new Exception("CampusSession manquant.");
            if(manager.player==null||manager.player.view==null||manager.machines.Length!=3)throw new Exception("References joueur/machines invalides.");
            for(int id=0;id<3;id++)foreach(var task in new CampusMission(id,true).Tasks())
            {
                bool found=false;foreach(var station in manager.stations)if(station.kind==StationKind.Action&&station.action==task&&(station.caseId<0||station.caseId==id))found=true;
                if(!found)throw new Exception("Poste manquant : "+id+" / "+task);
            }
            CampusBlenderAssets.Validate();
            ValidateShell();
            ValidateRoutes(manager);
            Debug.Log("CAMPUS_SCENE_VALIDATED : toutes les etapes des 3 cas ont un poste accessible.");
        }
        static void ValidateShell()
        {
            int panels=0;
            foreach(var filter in Object.FindObjectsByType<MeshFilter>())
            {
                string name=filter.name;
                bool structural=name=="Surface miroir"||(name=="Cadre vertical"||name=="Cadre horizontal")||name=="Montant"||name=="Linteau"||name=="Dalle"||name.StartsWith("Mur")||name=="Facade"||name.StartsWith("Plafond")||name.StartsWith("Cloison")||name.StartsWith("Separation");
                if(!structural)continue;
                foreach(var point in filter.sharedMesh.vertices)
                    if(Mathf.Abs(Mathf.Abs(point.x)-.5f)>.001f||Mathf.Abs(Mathf.Abs(point.y)-.5f)>.001f||Mathf.Abs(Mathf.Abs(point.z)-.5f)>.001f)
                        throw new Exception("Coin de structure biseaute : "+name);
                panels++;
            }
            var roof=GameObject.Find("Plafond atelier").GetComponent<Renderer>().bounds;
            if(roof.min.y>=4.2f)throw new Exception("Le plafond ne recouvre pas le sommet des murs.");
            var doors=Object.FindObjectsByType<CampusDoubleDoor>();if(doors.Length!=6)throw new Exception("6 doubles portes requises.");
            foreach(var door in doors)if(door.left==null||door.right==null||door.leafColliders.Length!=2||door.clearWidth<2.4f)throw new Exception("Porte mal configuree : "+door.name);
            if(Object.FindObjectsByType<CampusHuman>().Length!=1||Object.FindAnyObjectByType<CampusPatrol>()!=null)throw new Exception("Un seul avatar joueur attendu, aucun PNJ.");
            if(Object.FindAnyObjectByType<CampusMirror>()==null||Object.FindAnyObjectByType<CampusDressingView>()==null)throw new Exception("Miroir et gestes EPI manquants.");
            Debug.Log("CAMPUS_SHELL_PASS : "+panels+" panneaux sans coins coupes, recouvrement plafond, 6 doubles portes et modeles humains articules.");
        }
        static void ValidateRoutes(CampusSession manager)
        {
            var data=AssetDatabase.LoadAssetAtPath<NavMeshData>(Folder+"/CampusNavigation.asset");
            if(data==null)throw new Exception("NavMesh du campus manquant.");
            var instance=NavMesh.AddNavMeshData(data);
            try
            {
                if(!NavMesh.SamplePosition(new Vector3(0,0,-7),out var start,2,NavMesh.AllAreas))throw new Exception("Accueil hors du NavMesh.");
                int reachable=0;
                foreach(var station in manager.stations)
                {
                    bool found=false;var center=station.transform.position;center.y=.08f;
                    foreach(float radius in new[]{0f,.8f,1.5f,1.9f})
                    {
                        for(int i=0;i<12&&!found;i++)
                        {
                            float angle=i*Mathf.PI/6;
                            var probe=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;
                            if(!NavMesh.SamplePosition(probe,out var destination,.35f,NavMesh.AllAreas)||Mathf.Abs(destination.position.y)>.3f)continue;
                            var flat=destination.position-center;flat.y=0;if(flat.magnitude>2.02f)continue;
                            var path=new NavMeshPath();
                            if(NavMesh.CalculatePath(start.position,destination.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)found=true;
                        }
                        if(found)break;
                    }
                    if(!found)throw new Exception("Poste sans acces depuis l'accueil : "+station.label+" / "+station.caseId);
                    reachable++;
                }
                Debug.Log("CAMPUS_ROUTES_VALIDATED : "+reachable+" postes accessibles depuis l'accueil.");
            }
            finally {instance.Remove();}
        }
        static Transform Group(string name,Transform parent=null){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
        static Material Mat(string name,Color color,float metal=0)
        {
            string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.color=color;m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",metal>0?.5f:.3f);CampusSurfaceTextures.Apply(m,name);EditorUtility.SetDirty(m);return m;
        }
        static Transform LocalBox(Transform p,string name,Vector3 local,Vector3 scale,Material m,bool collision=true)
        {var result=Box(p,name,p.TransformPoint(local),scale,m,collision);result.rotation=p.rotation;return result;}
        static Transform Box(Transform p,string name,Vector3 pos,Vector3 scale,Material material,bool collision=true)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(p,true);g.transform.position=pos;g.transform.localScale=scale;
            bool structural=name=="Surface miroir"||(name=="Cadre vertical"||name=="Cadre horizontal")||name=="Montant"||name=="Linteau"||name=="Dalle"||name.StartsWith("Mur")||name=="Facade"||name.StartsWith("Plafond")||name.StartsWith("Cloison")||name.StartsWith("Separation");
            if(!structural)g.GetComponent<MeshFilter>().sharedMesh=bevel;
            var mapping=g.GetComponent<MeshFilter>();mapping.sharedMesh=CampusSurfaceTextures.WorldUV(mapping.sharedMesh,scale);
            g.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision)Object.DestroyImmediate(g.GetComponent<Collider>());return g.transform;
        }
        static Transform Part(PrimitiveType type,Transform p,string name,Vector3 pos,Vector3 scale,Material m)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(p,true);g.transform.position=pos;g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=m;Object.DestroyImmediate(g.GetComponent<Collider>());return g.transform;
        }
        static void Sign(Transform p,string text,Vector3 pos,float width)
        {
            CampusSignBuilder.Plate(p,text,pos,width);
        }
        static Mesh Bevel()
        {
            string path=Folder+"/BeveledBox.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh!=null)return mesh;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            Action<Vector3[]> face=points=>{int first=vertices.Count;var center=Vector3.zero;foreach(var p in points)center+=p;
                if(Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),center)<0)Array.Reverse(points);
                vertices.AddRange(points);for(int i=1;i<points.Length-1;i++){triangles.Add(first);triangles.Add(first+i);triangles.Add(first+i+1);}};
            float a=.5f,b=.44f;
            for(int axis=0;axis<3;axis++)foreach(float sign in new[]{-1f,1f}){
                var points=new Vector3[4];int u=(axis+1)%3,v=(axis+2)%3;for(int i=0;i<4;i++){var p=Vector3.zero;p[axis]=a*sign;p[u]=i==0||i==3?-b:b;p[v]=i<2?-b:b;points[i]=p;}face(points);}
            for(int axis=0;axis<3;axis++)foreach(float uSign in new[]{-1f,1f})foreach(float vSign in new[]{-1f,1f}){
                int u=(axis+1)%3,v=(axis+2)%3;var points=new Vector3[4];for(int i=0;i<4;i++){var p=Vector3.zero;p[axis]=i<2?-b:b;p[u]=(i==0||i==3?a:b)*uSign;p[v]=(i==0||i==3?b:a)*vSign;points[i]=p;}face(points);}
            foreach(float x in new[]{-1f,1f})foreach(float y in new[]{-1f,1f})foreach(float z in new[]{-1f,1f})face(new[]{new Vector3(x*a,y*b,z*b),new Vector3(x*b,y*a,z*b),new Vector3(x*b,y*b,z*a)});
            mesh=new Mesh{name="Beveled industrial housing"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
    }
}







