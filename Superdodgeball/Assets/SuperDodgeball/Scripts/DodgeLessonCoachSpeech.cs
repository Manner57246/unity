using UnityEngine;
using UnityEngine.InputSystem;

namespace SuperDodgeball
{
    internal sealed partial class DodgeLessonCoach
    {
        string[] dialogue;
        int lineIndex, visibleChars, lineFrame;
        float letterDelay, quipLeft, voiceWait;
        string line = "", visible = "";
        bool lineComplete => visibleChars >= line.Length;
        public bool Speaking => dialogue != null;
        AudioSource voice;
        AudioClip syllable;
        GUIStyle words, caption;
        static readonly Color Ink = new Color32(35,54,57,255), Stock = new Color32(255,247,225,255);

        public void Speak(params string[] lines)
        {
            dialogue=lines;
            lineIndex=0;
            if(lines==null || lines.Length==0){ClearSpeech();return;}
            StartLine(lines[0]);
        }

        public void Quip(string text)
        {
            if(Speaking || string.IsNullOrEmpty(text))return;
            StartLine(text);
            quipLeft=2.1f;
        }

        void StartLine(string text)
        {
            line=text??"";
            visible="";
            visibleChars=0;
            letterDelay=voiceWait=0;
            lineFrame=Time.frameCount;
        }

        public void AdvanceSpeech()
        {
            if(!Speaking)return;
            if(!lineComplete){visibleChars=line.Length; visible=line;return;}
            if(++lineIndex<dialogue.Length)StartLine(dialogue[lineIndex]);
            else ClearSpeech();
        }

        void ClearSpeech()
        {
            dialogue=null;
            line=visible="";
            quipLeft=0;
        }

        void InitializeVoice()
        {
            // A short pitch glide through three partials gives the coach his own syllable.
            const int rate=22050, samples=1190;
            var pcm=new float[samples];
            float phase=0;
            for(int i=0;i<samples;i++)
            {
                float t=i/(float)samples;
                phase+=2*Mathf.PI*Mathf.Lerp(158,134,t)/rate;
                float envelope=Mathf.Clamp01(t/.07f)*Mathf.Pow(1-t,1.7f);
                pcm[i]=envelope*(.60f*Mathf.Sin(phase)+.26f*Mathf.Sin(3*phase)+.14f*Mathf.Sin(5*phase));
            }
            syllable=AudioClip.Create("Coach speech syllable",samples,1,rate,false);
            syllable.SetData(pcm,0);
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.spatialBlend=0;
            voice.volume=.19f;
        }

        void TickSpeech(float dt)
        {
            if(line.Length==0 && !Speaking)return;
            if(Speaking && Time.frameCount!=lineFrame)
            {
                var k=Keyboard.current;
                if((k!=null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) ||
                    (Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame))
                { AdvanceSpeech(); return; }
            }
            if(lineComplete)
            {
                if(!Speaking && (quipLeft-=dt)<=0)ClearSpeech();
                return;
            }
            voiceWait-=dt;
            letterDelay-=dt;
            int start=visibleChars;
            while(letterDelay<=0 && !lineComplete)
            {
                char c=line[visibleChars++];
                if(char.IsPunctuation(c)){letterDelay+=.145f; continue;}
                letterDelay+=char.IsWhiteSpace(c)?.014f:.040f;
                if(!char.IsWhiteSpace(c) && voiceWait<=0)
                {
                    voice.pitch=.89f+(c%9)*.037f;
                    voice.PlayOneShot(syllable);
                    voiceWait=.068f;
                }
            }
            if(start!=visibleChars)visible=line.Substring(0,visibleChars);
        }

        public void DrawSpeech()
        {
            if(line.Length==0 || !Camera.main)return;
            if(words==null)
            {
                var font=DodgeApp.CreateUiFont(26);
                words=new GUIStyle(GUI.skin.label){font=font,fontSize=25,wordWrap=true,alignment=TextAnchor.UpperLeft};
                caption=new GUIStyle(words){fontSize=17,fontStyle=FontStyle.Bold};
                words.normal.textColor=Ink;
                caption.normal.textColor=new Color32(133,71,41,255);
            }
            var screen=Camera.main.WorldToScreenPoint(HeadWorld+Vector3.up*.08f);
            var headGui=GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(screen.x,Screen.height-screen.y,0));
            // Offscreen heckles still appear at the edge facing the coach.
            if(screen.z<=0)headGui.x=headGui.x<640?1230:50;
            headGui.x=Mathf.Clamp(headGui.x,40,1240);
            headGui.y=Mathf.Clamp(headGui.y,85,605);
            float width=Mathf.Clamp(70+line.Length*22,296,486);
            float height=Mathf.Max(50,words.CalcHeight(new GUIContent(line),width-52))+75;
            float gap=Speaking?162:43;
            bool right=headGui.x+gap+width<=1248 || headGui.x<640;
            float x=Mathf.Clamp(right?headGui.x+gap:headGui.x-gap-width,28,1252-width);
            var box=new Rect(x,Mathf.Clamp(headGui.y-height*.66f,77,666-height),width,height);
            float ty=Mathf.Clamp(headGui.y,box.y+32,box.yMax-22);
            Vector2 tail=new Vector2(right?box.x+3:box.xMax-3,ty);
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(tail.x,tail.y,0),Quaternion.Euler(0,0,45),Vector3.one);
            Rounded(new Rect(-13,-13,26,26),Ink,1);
            Rounded(new Rect(-10,-10,20,20),Stock,1);
            GUI.matrix=old;
            Rounded(box,Ink,20);
            Rounded(new Rect(box.x+3,box.y+3,box.width-6,box.height-6),Stock,18);
            GUI.Label(new Rect(box.x+25,box.y+10,width-50,28),"教练",caption);
            GUI.Label(new Rect(box.x+25,box.y+39,width-50,height-45),visible,words);
            if(Speaking)
            {
                string key=lineComplete?"空格 / 点击  继续":"空格 / 点击  快读";
                var size=caption.CalcSize(new GUIContent(key));
                GUI.Label(new Rect(box.xMax-size.x-21,box.yMax-29,size.x+4,24),key,caption);
            }
        }

        static void Rounded(Rect r,Color color,float radius) =>
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
}
