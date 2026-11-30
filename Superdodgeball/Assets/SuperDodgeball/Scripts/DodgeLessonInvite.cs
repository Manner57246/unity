using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeApp
    {
        enum LessonPrompt { None, Invite, Recommend, LastChance }
        LessonPrompt lessonPrompt;

        void RequestGameStart()
        {
            if (Page != DodgePage.Home) return;
            if (PlayerPrefs.GetInt(LessonPreference, 0) != 0) BeginParty();
            else lessonPrompt = LessonPrompt.Invite;
        }

        void ChooseLesson()
        {
            lessonPrompt = LessonPrompt.None;
            if (LessonActive) SetPaused(false);
            else BeginLesson();
        }

        void ChooseSkipLesson()
        {
            if (lessonPrompt == LessonPrompt.LastChance)
            {
                lessonPrompt = LessonPrompt.None;
                if (LessonActive) EndLesson(true);
                else
                {
                    PlayerPrefs.SetInt(LessonPreference, 1);
                    PlayerPrefs.Save();
                    BeginParty();
                }
                return;
            }
            lessonPrompt = lessonPrompt == LessonPrompt.Recommend ? LessonPrompt.LastChance : LessonPrompt.Recommend;
        }

        void CancelLessonPrompt()
        {
            if (LessonActive || lessonPrompt == LessonPrompt.Invite) lessonPrompt = LessonPrompt.None;
            else lessonPrompt = LessonPrompt.Invite;
        }

        void LessonPausePage()
        {
            Card(428,201,424,280);
            Label("新生课 · 暂停",467,225,346,49,headingStyle);
            if (Button("继续上课",466,296,348,65,true)) SetPaused(false);
            if (Button("跳过教程",536,386,208,48)) ChooseSkipLesson();
        }

        void LessonInvitePage()
        {
            Card(206,151,868,403);
            HomeInk(new Rect(242,185,53,6), MatchOrange);
            string title = lessonPrompt == LessonPrompt.Invite ? "要上教练的新生课吗？"
                : lessonPrompt == LessonPrompt.Recommend ? "确定吗？强烈推荐先游玩教程。"
                : "如果跳过教程不会玩别怪我。";
            Label(title,265,212,778,59,headingStyle);
            string note = lessonPrompt == LessonPrompt.LastChance ? "最后一次确认。再点跳过，就直接去选队。"
                : "（你随时可以打开菜单跳过教程）";
            Label(note,267,280,728,40,labelStyle);

            var primary = new Rect(397,377,360,78);
            float pulse = Mathf.Sin(Time.unscaledTime * 3f) * 4f;
            DrawLessonArrow(new Vector2(303+pulse,416),64,0,8,PosterGreen);
            DrawLessonArrow(new Vector2(424+pulse,333+pulse),43,44,6,MatchOrange);
            DrawLessonArrow(new Vector2(623,500-pulse),36,-89,5,PosterGreen);
            DrawLessonArrow(new Vector2(796-pulse,341+pulse),41,138,5,MatchOrange);
            HomeInk(new Rect(primary.x+4,primary.y+6,primary.width,primary.height),PosterGreen);
            HomeInk(primary,primary.Contains(Event.current.mousePosition) ? new Color32(255,189,111,255) : MatchOrange);
            Label(LessonActive ? "继续上课" : "开始教程",primary.x+113,primary.y+16,214,46,matchAction);
            if (GUI.Button(primary,GUIContent.none,GUIStyle.none)) ChooseLesson();
            var skip = new Rect(817,392,145,48);
            Label(lessonPrompt == LessonPrompt.LastChance ? "确认跳过" : "跳过教程",skip.x+12,skip.y+9,120,36,smallStyle);
            if (GUI.Button(skip,GUIContent.none,GUIStyle.none)) ChooseSkipLesson();
        }

        static void DrawLessonArrow(Vector2 start,float length,float angle,float width,Color color)
        {
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(start,Quaternion.Euler(0,0,angle),Vector3.one);
            HomeInk(new Rect(0,-width*.5f,length,width),color);
            var axis = GUI.matrix;
            foreach (float degrees in arrowHeadAngles)
            {
                GUI.matrix = axis * Matrix4x4.TRS(Vector3.right*length,Quaternion.Euler(0,0,degrees),Vector3.one);
                HomeInk(new Rect(-width*2.6f,-width*.5f,width*2.6f,width),color);
            }
            GUI.matrix = matrix;
        }
        static readonly float[] arrowHeadAngles = { 36f, -36f };
    }
}
