using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FactorySafety.Campus;

namespace FactorySafety.CampusEditor
{
    public static class CampusCapture
    {
        public static void Run()
        {
            CampusBuilder.Build();
            EditorSceneManager.OpenScene("Assets/Scenes/FactoryCampus.unity");
            var session=Object.FindAnyObjectByType<CampusSession>();var camera=session.player.view;
            var args=System.Environment.GetCommandLineArgs();string folder="CampusPreviews";
            for(int i=0;i<args.Length-1;i++)if(args[i]=="-campusPreviewPath")folder=args[i+1];
            Directory.CreateDirectory(folder);
            Capture(camera,new Vector3(-6,2.4f,6),new Vector3(-11,1.4f,11),Path.Combine(folder,"Campus_Atelier_A.png"));
            Capture(camera,new Vector3(6,2.5f,24),new Vector3(11,1.7f,29),Path.Combine(folder,"Campus_Atelier_C.png"));
            Capture(camera,new Vector3(1,1.8f,-6),new Vector3(0,1.7f,15),Path.Combine(folder,"Campus_Galerie.png"));
            Capture(camera,new Vector3(15.5f,1.8f,-3),new Vector3(10,1.2f,-9),Path.Combine(folder,"Campus_Vestiaire.png"));
            var human=session.dressingHuman;var bodyPosition=human.transform.position;int mask=camera.cullingMask;
            human.transform.position=new Vector3(12.5f,0,-4.5f);human.SetDressingPose(1);camera.cullingMask|=1<<30;
            Capture(camera,new Vector3(13.2f,1.5f,-6.5f),new Vector3(12.5f,1.1f,-4.5f),Path.Combine(folder,"Campus_Worker.png"));
            Capture(camera,new Vector3(12.5f,1.65f,-5.5f),new Vector3(12.5f,1.5f,-4.5f),Path.Combine(folder,"Campus_Character_Close.png"));
            camera.cullingMask=mask;human.transform.position=bodyPosition;
            Capture(camera,new Vector3(0,1.7f,-2.6f),new Vector3(0,1.65f,0),Path.Combine(folder,"Campus_Door_Frame.png"));
            Capture(camera,new Vector3(-15.5f,1.8f,-9),new Vector3(-18,3.9f,-12),Path.Combine(folder,"Campus_Corner_Lobby.png"));
            Capture(camera,new Vector3(-15.5f,1.8f,3),new Vector3(-18,3.9f,0),Path.Combine(folder,"Campus_Corner_Atelier.png"));
            Capture(camera,new Vector3(0,1.8f,12),new Vector3(0,4.1f,12),Path.Combine(folder,"Campus_Ceiling.png"));
            Capture(camera,new Vector3(-8,1.8f,-8.5f),new Vector3(-8,1.9f,-11.84f),Path.Combine(folder,"Campus_Signaletique.png"));
            Capture(camera,new Vector3(-11,1.65f,6),new Vector3(-11,1.3f,7.8f),Path.Combine(folder,"Campus_Console_Close.png"));
            Capture(camera,new Vector3(10,1.75f,-5.7f),new Vector3(10,1.25f,-9),Path.Combine(folder,"Campus_Lockers_Close.png"));
            Capture(camera,new Vector3(-15.5f,1.65f,32.7f),new Vector3(-15.5f,1.4f,35.3f),Path.Combine(folder,"Campus_Sketchfab_Panel.png"));
            Debug.Log("CAMPUS_PREVIEWS_SAVED : "+folder);
        }
        public static void Capture(Camera camera,Vector3 position,Vector3 lookAt,string path)
        {
            camera.transform.position=position;camera.transform.LookAt(lookAt);camera.fieldOfView=68;
            var rt=new RenderTexture(1440,900,24);rt.Create();camera.targetTexture=rt;
            foreach(var label in Object.FindObjectsByType<CampusLabel>())label.Evaluate(camera);
            camera.Render();camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();
            File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;
            Object.DestroyImmediate(image);rt.Release();Object.DestroyImmediate(rt);
        }
    }
}


