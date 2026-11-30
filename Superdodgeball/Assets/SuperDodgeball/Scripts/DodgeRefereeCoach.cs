using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeReferee
    {
        DodgeRoom coachRoom;
        Transform coachFace;
        int coachSeriesStart;

        internal void DressAsCoach(DodgeLessonCoach coach)
        {
            if (!coach || !official || app.Room.leg < 1) return;
            RestoreOfficial();
            coachFace = coach.CopyPortrait(head);
            coachRoom = app.Room;
            coachSeriesStart = coachRoom.round - coachRoom.leg;
            head.GetComponent<Renderer>().enabled = false;
            official.Find("Cap").gameObject.SetActive(false);
            DodgeWardrobe.Tint(official.Find("Body").GetComponent<Renderer>(), DodgeLessonCoach.Jacket);
        }

        void CheckCoachSeries()
        {
            if (coachRoom == null) return;
            if (coachRoom != app.Room || app.Page == DodgePage.Lobby || app.Page == DodgePage.Home ||
                app.Room.round-app.Room.leg != coachSeriesStart) RestoreOfficial();
        }

        void RestoreOfficial()
        {
            if (coachFace)
            {
                coachFace.gameObject.SetActive(false);
                Destroy(coachFace.gameObject);
                head.GetComponent<Renderer>().enabled = true;
                official.Find("Cap").gameObject.SetActive(true);
                official.Find("Body").GetComponent<Renderer>().SetPropertyBlock(null);
            }
            coachFace = null;
            coachRoom = null;
        }
    }
}
