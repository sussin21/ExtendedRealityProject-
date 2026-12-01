using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace FactorySafety.CampusEditor
{
    // Authored locally, in metres. Joint origins stay compatible with dressing gestures.
    public static partial class CampusArtBuilder
    {
        static Transform DetailedHand(Transform parent,float side,Material material)
        {
            return CampusBlenderCharacter.Hand(parent,side,material);
        }
        static Transform Seam(Transform parent,Vector3 from,Vector3 to,Material material,float radius=.002f)
        {
            var delta=to-from;
            var node=Cylinder("Couture / passepoil",parent,(from+to)*.5f,new Vector3(radius*2,delta.magnitude*.5f,radius*2),material);
            node.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);return node;
        }
        public static FactorySafety.Campus.CampusHuman Human(Transform parent,Vector3 local,bool uniform)
        {
            Setup();var root=Node("Operateur / modele articule V2",parent,local);
            var human=root.gameObject.AddComponent<FactorySafety.Campus.CampusHuman>();human.uniformByDefault=uniform;
            if(uniform)root.localRotation=Quaternion.Euler(0,180,0);
            var fabric=Material("TrouserFabric",new Color(.075f,.12f,.17f));
            var leather=Material("BootLeather",new Color(.19f,.12f,.075f));
            var flesh=Material("WorkerSkin",new Color(.67f,.45f,.32f));
            var lips=Material("NaturalLips",new Color(.40f,.22f,.17f));
            var iris=Material("IrisBrown",new Color(.14f,.085f,.04f));
            var eye=Material("EyeWhite",new Color(.84f,.85f,.79f));
            var seam=Material("Stitching",new Color(.13f,.29f,.32f));
            var jacket=new List<Renderer>();var boots=new List<Renderer>();
            var torso=Node("Bassin / buste",root,new Vector3(0,.87f,0));human.upperBody=torso;
            Model(torso,"Bassin pantalon",Lathe("V2_Pelvis",new[]{-.08f,-.02f,.08f,.13f},new[]{.15f,.18f,.18f,.16f},new[]{.095f,.115f,.11f,.1f}),fabric);
            jacket.Add(Model(torso,"Veste ajustee",Lathe("V2_Jacket",new[]{.025f,.05f,.14f,.27f,.4f,.49f,.53f,.56f},new[]{.18f,.19f,.17f,.19f,.225f,.235f,.20f,.075f},new[]{.115f,.125f,.115f,.13f,.14f,.12f,.105f,.073f}),teal));
            // A connected neck and a narrower jaw replace the floating, egg-shaped head.
            Cylinder("Cou",torso,new Vector3(0,.605f,0),new Vector3(.112f,.065f,.112f),flesh);
            Model(torso,"Visage sculpte",Lathe("V2_Head",new[]{.65f,.67f,.70f,.735f,.78f,.825f,.87f,.91f,.935f,.945f},new[]{.035f,.061f,.076f,.088f,.101f,.105f,.101f,.086f,.055f,.009f},new[]{.048f,.061f,.07f,.079f,.087f,.09f,.087f,.077f,.055f,.009f}),flesh);
            Sphere("Menton",torso,new Vector3(0,.685f,-.028f),new Vector3(.087f,.040f,.065f),flesh);
            Sphere("Arete du nez",torso,new Vector3(0,.79f,-.083f),new Vector3(.023f,.064f,.029f),flesh);
            Sphere("Pointe du nez",torso,new Vector3(0,.768f,-.106f),new Vector3(.037f,.025f,.031f),flesh);
            Sphere("Levre superieure",torso,new Vector3(0,.722f,-.086f),new Vector3(.053f,.008f,.012f),lips);
            Sphere("Levre inferieure",torso,new Vector3(0,.714f,-.085f),new Vector3(.045f,.008f,.013f),lips);
            var hairMesh=Model(torso,"Coupe courte",Lathe("V2_HairCap",new[]{.846f,.865f,.90f,.935f,.957f,.963f},new[]{.098f,.108f,.098f,.07f,.03f,.003f},new[]{.082f,.096f,.09f,.07f,.034f,.003f}),hair);
            // Lift the frontal hairline while keeping a close-cut back and sides.
            var h=hairMesh.GetComponent<MeshFilter>();string hairPath=Folder+"/V2_Hairline.asset";
            var sculpt=AssetDatabase.LoadAssetAtPath<Mesh>(hairPath);
            if(sculpt==null)
            {
                sculpt=Object.Instantiate(h.sharedMesh);sculpt.name="V2_Hairline";var v=sculpt.vertices;
                for(int i=0;i<v.Length;i++)if(v[i].y<.9f&&v[i].z<0)v[i].y+=.036f*Mathf.Clamp01(-v[i].z/.075f);
                sculpt.vertices=v;sculpt.RecalculateNormals();AssetDatabase.CreateAsset(sculpt,hairPath);
            }
            h.sharedMesh=sculpt;
            human.longHair=Shape(PrimitiveType.Capsule,"Cheveux libres",torso,new Vector3(.10f,.78f,.075f),new Vector3(.065f,.13f,.07f),hair).gameObject;
            human.hairBun=Sphere("Cheveux attaches",torso,new Vector3(0,.86f,.09f),Vector3.one*.065f,hair).gameObject;
            var goggles=Node("Lunettes transparentes",torso,Vector3.zero);human.goggles=goggles.gameObject;
            var lens=Material("CharacterSafetyLens",new Color(.60f,.82f,.88f,.18f));
            lens.SetFloat("_Surface",1);lens.SetFloat("_SrcBlend",5);lens.SetFloat("_DstBlend",10);lens.SetFloat("_ZWrite",0);
            lens.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");lens.renderQueue=3000;EditorUtility.SetDirty(lens);
            foreach(float side in new[]{-1f,1f})
            {
                Sphere("Oreille",torso,new Vector3(side*.103f,.786f,.008f),new Vector3(.031f,.058f,.036f),flesh);
                Sphere("Creux oreille",torso,new Vector3(side*.116f,.785f,-.006f),new Vector3(.009f,.029f,.015f),lips);
                Sphere("Paupiere",torso,new Vector3(side*.043f,.813f,-.076f),new Vector3(.047f,.025f,.024f),flesh);
                Sphere("Oeil",torso,new Vector3(side*.043f,.812f,-.085f),new Vector3(.032f,.014f,.013f),eye);
                Sphere("Iris",torso,new Vector3(side*.043f,.812f,-.093f),new Vector3(.013f,.013f,.004f),iris);
                Sphere("Pupille",torso,new Vector3(side*.043f,.812f,-.095f),new Vector3(.006f,.008f,.003f),black);
                Sphere("Reflet oeil",torso,new Vector3(side*.043f-.002f,.815f,-.097f),Vector3.one*.003f,eye);
                var brow=Sphere("Sourcil",torso,new Vector3(side*.043f,.839f,-.080f),new Vector3(.041f,.008f,.012f),hair);brow.localRotation=Quaternion.Euler(0,0,-side*6);
                // Thin rims leave the face visible through the safety glasses.
                foreach(float edge in new[]{-1f,1f})
                    Box("Bord lunettes",goggles,new Vector3(side*.054f,.813f+edge*.022f,-.108f),new Vector3(.098f,.006f,.009f),black);
                Box("Verre de securite",goggles,new Vector3(side*.054f,.813f,-.109f),new Vector3(.095f,.040f,.006f),lens);
                Box("Branche lunettes",goggles,new Vector3(side*.104f,.815f,-.02f),new Vector3(.008f,.012f,.17f),black);
                var collar=Box("Col de veste",torso,new Vector3(side*.049f,.545f,-.073f),new Vector3(.065f,.075f,.018f),navy);collar.localRotation=Quaternion.Euler(0,0,side*22);
                var arm=Node(side<0?"Epaule gauche":"Epaule droite",torso,new Vector3(side*.218f,.465f,0));
                jacket.Add(Model(arm,"Manche epaulee",Lathe("V2_UpperSleeve",new[]{-.285f,-.25f,-.15f,-.045f,.015f,.045f},new[]{.052f,.058f,.068f,.078f,.065f,.025f},new[]{.055f,.062f,.073f,.08f,.067f,.025f}),teal));
                var elbow=Node("Coude",arm,new Vector3(0,-.265f,0));
                jacket.Add(Model(elbow,"Manche avant-bras",Lathe("V2_LowerSleeve",new[]{-.245f,-.22f,-.1f,-.025f,.025f},new[]{.039f,.043f,.055f,.056f,.04f},new[]{.043f,.047f,.06f,.06f,.04f}),teal));
                Cylinder("Poignet cotelle",elbow,new Vector3(0,-.23f,0),new Vector3(.083f,.024f,.09f),navy);
                var hand=DetailedHand(elbow,side,flesh);hand.localPosition=new Vector3(0,-.285f,0);hand.localRotation=Quaternion.Euler(0,0,180);
                if(side<0){human.leftArm=arm;human.leftForearm=elbow;}else{human.rightArm=arm;human.rightForearm=elbow;}
                var leg=Node(side<0?"Hanche gauche":"Hanche droite",root,new Vector3(side*.098f,.87f,0));
                Model(leg,"Pantalon cargo",Lathe("V2_UpperTrouser",new[]{-.405f,-.35f,-.20f,-.06f,.025f},new[]{.059f,.066f,.080f,.092f,.080f},new[]{.065f,.074f,.092f,.10f,.09f}),fabric);
                var shin=Node("Genou",leg,new Vector3(0,-.385f,0));
                Model(shin,"Pantalon bas",Lathe("V2_LowerTrouser",new[]{-.34f,-.31f,-.16f,-.025f,.02f},new[]{.049f,.053f,.059f,.066f,.055f},new[]{.055f,.06f,.069f,.074f,.06f}),fabric);
                Sphere("Genouillere",shin,new Vector3(0,-.025f,-.065f),new Vector3(.106f,.13f,.025f),navy);
                var shoe=Sphere("Chaussure de securite",shin,new Vector3(0,-.372f,-.04f),new Vector3(.14f,.14f,.27f),leather);boots.Add(shoe.GetComponent<Renderer>());
                Sphere("Semelle antiderapante",shin,new Vector3(0,-.423f,-.04f),new Vector3(.15f,.045f,.28f),black);
                Sphere("Embout renforce",shin,new Vector3(0,-.378f,-.132f),new Vector3(.137f,.085f,.095f),black);
                for(int i=0;i<4;i++)Seam(shin,new Vector3(-.035f,-.315f,-.085f+i*.022f),new Vector3(.035f,-.315f,-.085f+i*.022f),seam,.003f);
                Box("Poche cargo",leg,new Vector3(side*.077f,-.19f,.005f),new Vector3(.026f,.14f,.125f),navy);
                if(side<0)human.leftLeg=leg;else human.rightLeg=leg;
                Box("Poche poitrine",torso,new Vector3(side*.102f,.345f,-.140f),new Vector3(.115f,.10f,.016f),navy);
                Box("Rabat poche",torso,new Vector3(side*.102f,.397f,-.154f),new Vector3(.119f,.025f,.012f),teal);
                Box("Bande reflechissante",torso,new Vector3(side*.12f,.455f,-.14f),new Vector3(.115f,.019f,.008f),white);
                Seam(torso,new Vector3(side*.165f,.10f,-.10f),new Vector3(side*.165f,.35f,-.105f),seam);
            }
            Box("Pont lunettes",goggles,new Vector3(0,.821f,-.108f),new Vector3(.025f,.009f,.01f),black);
            var zipY=new[]{.05f,.14f,.27f,.4f,.49f,.53f};var zipZ=new[]{-.131f,-.121f,-.136f,-.146f,-.126f,-.111f};for(int i=1;i<zipY.Length;i++)Seam(torso,new Vector3(0,zipY[i-1],zipZ[i-1]),new Vector3(0,zipY[i],zipZ[i]),steel,.002f);
            Box("Curseur zip",torso,new Vector3(.005f,.48f,-.12f),new Vector3(.014f,.026f,.008f),steel);
            human.scarf=Shape(PrimitiveType.Capsule,"Echarpe pendante",torso,new Vector3(.075f,.35f,-.16f),new Vector3(.075f,.23f,.035f),red).gameObject;
            human.jewelry=Sphere("Bracelet",human.rightForearm,new Vector3(0,-.24f,0),new Vector3(.095f,.02f,.08f),steel).gameObject;
            human.helmet=Helmet(torso,new Vector3(0,.89f,0)).gameObject;
            human.helmet.transform.localScale*=.80f;
            human.jacket=jacket.ToArray();human.boots=boots.ToArray();
            CampusBlenderCharacter.Upgrade(human);human.ApplyOutfit(uniform?new[]{true,true,true,true,true,false,false}:new bool[7]);return human;
        }
    }
}

