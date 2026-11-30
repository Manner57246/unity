using UnityEngine;

namespace SuperDodgeball
{
    internal sealed partial class DodgeLessonCoach
    {
        Transform hips, head, mouth, leftArm, rightArm, ball, paper;
        readonly Transform[] thighs = new Transform[2], shins = new Transform[2];
        Material cloth;
        internal static readonly Color Jacket = new Color32(149,65,39,255), Rib = new Color32(86,49,44,255);
        static readonly Color Cream = DodgeColleges.Cream, Navy = DodgeColleges.Navy, Gold = DodgeColleges.Gold;
        static readonly Color Skin = new Color32(211,149,104,255), Grey = new Color32(91,86,79,255);

        static Transform Joint(Transform parent, string name, Vector3 local)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent,false);
            joint.localPosition=local;
            return joint;
        }

        Transform Part(Transform parent,string name,PrimitiveType shape,Vector3 point,Vector3 scale,Color tint)
        {
            var p=DodgePartyVisuals.Part(parent,shape,point,scale,tint);
            p.name=name;
            p.GetComponent<Renderer>().sharedMaterial=cloth;
            return p;
        }

        Transform Oval(Transform parent,string name,Vector3 point,Vector3 size,Color color)
            => Part(parent,name,PrimitiveType.Sphere,point,size,color);

        Transform Block(Transform parent,string name,Vector3 point,Vector3 size,Color color)
            => Part(parent,name,PrimitiveType.Cube,point,size,color);

        Transform Trim(Transform parent,string name,Vector3 from,Vector3 to,float width,Color color)
        {
            var p=Oval(parent,name,(from+to)*.5f,new Vector3(width,(to-from).magnitude+width*.35f,width),color);
            p.localRotation=Quaternion.FromToRotation(Vector3.up,(to-from).normalized);
            return p;
        }

        internal Transform CopyPortrait(Transform mount)
        {
            var portrait = Instantiate(head, mount, false);
            portrait.localPosition = Vector3.zero;
            // The official's head mesh looks down -Z, the player's looks down +Z.
            portrait.localRotation = Quaternion.Euler(0,180,0);
            var size = mount.localScale;
            portrait.localScale = new Vector3(.94f/size.x,.94f/size.y,.94f/size.z);
            CopyColours(head, portrait);
            return portrait;
        }

        static void CopyColours(Transform source, Transform copy)
        {
            var sourceRenderers=source.GetComponentsInChildren<Renderer>(true);
            var copyRenderers=copy.GetComponentsInChildren<Renderer>(true);
            var block=new MaterialPropertyBlock();
            for(int i=0;i<copyRenderers.Length;i++)
            {
                sourceRenderers[i].GetPropertyBlock(block);
                copyRenderers[i].SetPropertyBlock(block);
                copyRenderers[i].enabled=true;
            }
        }

        void BuildModel(DodgeActor player)
        {
            cloth=player.bodyRenderers[0].sharedMaterial;
            hips=Joint(transform,"Pelvis",Vector3.up*.70f);
            var tube=Joint(hips,"Zipped college warmup",Vector3.zero).gameObject.AddComponent<DodgeTube>();
            tube.Initialize(cloth);
            DodgeWardrobe.Tint(tube.Surface,Jacket);
            var shape=new[]{-.05f,.02f,.15f,.38f,.58f,.72f,.81f,.85f};
            var path=new Vector3[shape.Length];
            for(int i=0;i<shape.Length;i++)path[i]=hips.TransformPoint(Vector3.up*shape[i]);
            tube.Draw(path,new[]{.23f,.39f,.41f,.45f,.45f,.40f,.28f,.18f},transform.forward);
            Oval(hips,"Knit waist rib",new Vector3(0,.07f,0),new Vector3(.80f,.12f,.70f),Rib);
            Trim(hips,"Brass jacket zip",new Vector3(0,.11f,.35f),new Vector3(0,.69f,.355f),.018f,Gold);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Trim(hips,"Ecru piping",new Vector3(sign*.07f,.50f,.38f),new Vector3(sign*.39f,.69f,.21f),.038f,Cream);
                Trim(hips,"Stand collar",new Vector3(sign*.035f,.72f,.30f),new Vector3(sign*.22f,.81f,.17f),.092f,Rib);
                Trim(hips,"Whistle cord",new Vector3(sign*.155f,.78f,.23f),new Vector3(.025f,.40f,.416f),.020f,Navy);
            }
            var whistle=Joint(hips,"Coach's brass whistle",new Vector3(.03f,.39f,.425f));
            whistle.localRotation=Quaternion.Euler(-13,11,-18);
            Oval(whistle,"Whistle barrel",Vector3.zero,new Vector3(.129f,.11f,.11f),Gold);
            Block(whistle,"Mouthpiece",new Vector3(.001f,.026f,.055f),new Vector3(.082f,.047f,.115f),Gold);
            Block(whistle,"Air slot",new Vector3(0,.053f,.022f),new Vector3(.052f,.009f,.030f),Navy);

            head=Joint(hips,"Head turn",new Vector3(0,1.065f,.025f));
            var headSkin=Oval(head,"Player head",Vector3.zero,player.head.localScale,Skin);
            headSkin.GetComponent<MeshFilter>().sharedMesh=player.head.GetComponent<MeshFilter>().sharedMesh;
            // Borrow only the face, hair and cap cosmetic geometry from the real player.
            // The coach never owns a controller, hitbox, physics puppet or inventory slot.
            var fitting=player.Puppet.HeadSocket.parent.Find("Uniform head fit");
            var face=Instantiate(fitting,head,false);
            face.name="Player facial features";
            face.localPosition=Vector3.zero;
            face.localRotation=Quaternion.identity;
            face.localScale=Vector3.one;
            CopyColours(fitting,face);
            var cap=face.Find("Modular baseball cap");
            cap.gameObject.SetActive(true);
            DodgeWardrobe.Tint(cap.Find("Cap crown").GetComponent<Renderer>(),Rib);
            DodgeWardrobe.Tint(cap.Find("Cap brim").GetComponent<Renderer>(),Jacket);
            face.Find("Woven sweatband").gameObject.SetActive(false);
            var hair=face.Find("Swept hair");
            hair.gameObject.SetActive(true);
            DodgeWardrobe.Tint(hair.GetComponent<Renderer>(),Grey);
            mouth=face.Find("Crooked game face");
            for(int s=-1;s<=1;s+=2)
            {
                Trim(head,"Silver moustache",new Vector3(s*.014f,-.071f,.381f),new Vector3(s*.12f,-.089f,.362f),.048f,Grey);
                Oval(head,"Ear",new Vector3(s*.407f,-.032f,0),new Vector3(.13f,.17f,.11f),Skin);
            }

            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                var arm=Joint(hips,"Sleeve",new Vector3(s*.37f,.66f,0));
                if(i==0)leftArm=arm;else rightArm=arm;
                var elbow=new Vector3(s*.13f,-.31f,0);
                var wrist=new Vector3(s*.09f,-.47f,.18f);
                Oval(arm,"Raglan sleeve",elbow*.5f,new Vector3(.28f,.43f,.30f),Jacket).localRotation=Quaternion.Euler(0,0,s*19);
                Oval(arm,"Forearm",Vector3.Lerp(elbow,wrist,.45f),new Vector3(.233f,.33f,.244f),Jacket).localRotation=Quaternion.Euler(-42,0,0);
                Trim(arm,"Sleeve stripe",new Vector3(s*.105f,-.01f,0),elbow+new Vector3(s*.11f,0,.02f),.032f,Cream);
                Oval(arm,"Cuff",wrist,new Vector3(.228f,.12f,.216f),Rib).localRotation=Quaternion.Euler(-40,0,0);
                Oval(arm,"Hand",wrist+new Vector3(0,-.05f,.062f),new Vector3(.206f,.215f,.202f),Skin);
                thighs[i]=Joint(hips,"Hip",new Vector3(s*.216f,0,0));
                var leg=thighs[i];
                Oval(leg,"Tracksuit leg",new Vector3(0,-.16f,0),new Vector3(.315f,.47f,.32f),Navy);
                Trim(leg,"Side piping",new Vector3(s*.144f,-.045f,0),new Vector3(s*.132f,-.29f,0),.026f,Cream);
                shins[i]=Joint(leg,"Knee",Vector3.down*.32f);
                Oval(shins[i],"Trouser cuff",new Vector3(0,-.14f,-.014f),new Vector3(.26f,.38f,.26f),Navy);
                var shoe=Oval(shins[i],"Track shoe",new Vector3(0,-.27f,.073f),new Vector3(.34f,.21f,.46f),Navy);
                DodgeWardrobe.Sneaker(shoe,s,cloth);
            }
            ball=Oval(hips,"Coach's tucked dodgeball",new Vector3(-.43f,.36f,.22f),Vector3.one*.41f,Cream);
            ball.GetComponent<MeshRenderer>().sharedMaterial=DodgeGame.Instance.ballMaterial;
            ball.GetComponent<MeshRenderer>().SetPropertyBlock(null);
            paper=Joint(hips,"Folded college sports pages",new Vector3(0,.65f,.55f));
            for(int sign=-1;sign<=1;sign+=2) BuildPage(sign);
            Pose();
        }

        void BuildPage(int sign)
        {
            var leaf=Joint(paper,"Fold",Vector3.zero);
            leaf.localRotation=Quaternion.Euler(0,sign*13,0);
            float center=sign*.243f;
            var newsprint=new Color32(236,224,190,255);
            Block(leaf,"Newsprint",new Vector3(center,0,0),new Vector3(.49f,.62f,.018f),newsprint);
            Block(leaf,"Masthead",new Vector3(center,.212f,.018f),new Vector3(.423f,.068f,.011f),Navy);
            if(sign<0)
            {
                Block(leaf,"Team photo",new Vector3(center+.061f,.035f,.017f),new Vector3(.22f,.181f,.009f),new Color32(85,122,116,255));
                Oval(leaf,"Sports ball print",new Vector3(center+.039f,.034f,.025f),new Vector3(.105f,.10f,.012f),Cream);
            }
            for(int col=0;col<2;col++)
                for(int row=0;row<8;row++)
                {
                    if(sign<0 && col==1 && row<4)continue;
                    float x=center+(col==0?-.111f:.111f);
                    Block(leaf,"Scores column",new Vector3(x,.124f-row*.05f,.016f),new Vector3(row%3==2?.132f:.182f,.009f,.008f),Navy);
                }
        }

        void Pose()
        {
            float stride=walking?Mathf.Sin(walk*Mathf.PI*12)*Mathf.Sin(walk*Mathf.PI):0;
            float chat=Speaking && !lineComplete?1f:0f;
            float seated=AtChair?1f:0f;
            hips.localPosition=Vector3.up*(.70f+Mathf.Abs(stride)*.044f-seated*.11f);
            hips.localRotation=Quaternion.Euler(2+readAmount*5,0,stride*2);
            head.localRotation=Quaternion.Euler(Mathf.Sin(clock*6.4f)*chat*3+readAmount*25,
                Mathf.Sin(clock*1.46f)*3+readAmount*14,-3+Mathf.Sin(clock*3.15f)*chat*2);
            mouth.localScale=new Vector3(.126f,.032f+(.5f+.5f*Mathf.Sin(clock*33))*chat*.061f,.048f);
            leftArm.localRotation=Quaternion.Euler(Mathf.Lerp(-22f,-63f,readAmount),0,Mathf.Lerp(-12,8,readAmount));
            rightArm.localRotation=Quaternion.Euler(Mathf.Lerp(-12f+stride*26-Mathf.Max(0,Mathf.Sin(clock*4))*chat*26,-63f,readAmount),0,Mathf.Lerp(-6,-13,readAmount));
            for(int i=0;i<2;i++)
            {
                float swing=(i==0?1:-1)*stride;
                thighs[i].localRotation=Quaternion.Euler(-swing*32-seated*77,0,0);
                shins[i].localRotation=Quaternion.Euler(Mathf.Max(0,swing)*21+seated*74,0,0);
            }
            ball.gameObject.SetActive(!AtChair);
            paper.gameObject.SetActive(AtChair);
            paper.localPosition=new Vector3(0,.36f+readAmount*.52f,.49f+readAmount*.013f);
            paper.localRotation=Quaternion.Euler(Mathf.Lerp(52,7,readAmount),
                Mathf.Sin(clock*1.7f)*readAmount*3,Mathf.Sin(clock*2.8f)*readAmount*1.9f);
        }
    }
}
