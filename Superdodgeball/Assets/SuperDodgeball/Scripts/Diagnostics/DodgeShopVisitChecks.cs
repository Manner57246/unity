#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeLockerShop
    {
        internal static IEnumerator CheckCounterVisit(DodgeApp app,Action<bool,string> check,string folder)
        {
            CheckLockerCamera(app, check);
            bool capture=!Application.isBatchMode && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
            int slot=app.LocalSlot, side=app.Room.seats[slot].team;
            var actor=app.Actors[slot];
            var store=counters[side];
            int before=app.Room.funds[side];
            check(store && actor.Kit.Item==DodgeItem.None,"Each customer starts the equipment-counter drill with a free item slot");
            app.SetPaused(false);
            app.PlaceActor(slot,store.transform.TransformPoint(new Vector3(.1f,.06f,-2.9f)),store.transform.eulerAngles.y);
            yield return null;
            yield return null;
            foreach(var counter in counters)
            {
                var facade=counter.transform;
                Vector3 eye=facade.TransformPoint(new Vector3(1.8f,3.12f,-1.5f));
                Vector3 sign=facade.TransformPoint(new Vector3(1.8f,3.12f,-.24f));
                check(!Physics.Linecast(eye,sign,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),
                    "Shop "+counter.team+" has a clear sightline through the aisle to its overhead sign");
            }
            if(capture)
            {
                yield return new WaitForEndOfFrame();
                WriteCounterFrame(folder,"counter.png");
            }
            store.OpenCatalogue();
            check(current==store && !DodgeGame.InputCaptured,"Equipment counter opens its interactive catalogue");
            store.SelectStock(true,(int)DodgeItem.Banana);
            store.TrySample();
            check(!current && DodgeTrainingRange.IsOpen,"Item detail opens the practice court");
            if(capture)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                WriteCounterFrame(folder,"practice.png");
            }
            DodgeTrainingRange.Close(true);
            check(current==store && store.Item==DodgeItem.Banana && !DodgeGame.InputCaptured && !DodgeTrainingRange.IsOpen &&
                before==app.Room.funds[side] && actor.Kit.Item==DodgeItem.None,"Leaving practice restores the selected product without changing pocket or funds");
            store.Checkout(false);
            check(store.success && store.receipt.Contains("已购入") && actor.Kit.Item==DodgeItem.Banana &&
                app.Room.funds[side]==before-DodgeApp.ShopPrice(store.Weapon,store.Item),"Checkout shows the purchase receipt for the selected item");
            if(capture)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                WriteCounterFrame(folder,"shop.png");
            }
            store.Checkout(true);
            check(store.success && store.receipt.Contains("已回售") && actor.Kit.Item==DodgeItem.None &&
                app.Room.funds[side]==before-DodgeApp.ShopPrice(store.Weapon,store.Item)+DodgeApp.SellPrice(store.Weapon,store.Item),
                "Selling the same product shows the credit and empties the pocket");
            store.Close(true);
        }

        internal static void CheckLockerCamera(DodgeApp app, Action<bool,string> check)
        {
            var camera = DodgeGame.Instance.view;
            var player = app.Actors[app.LocalSlot];
            var original = player.transform.position;
            float yaw = camera.Yaw, pitch = camera.Pitch;
            var facing = player.transform.eulerAngles.y;
            try
            {
                foreach (var counter in counters)
                {
                    var rack = counter.transform;
                    var room = rack.parent;
                    // Face the aisle with the actual camera boom crossing the upper rack.
                    app.PlaceActor(app.LocalSlot, rack.TransformPoint(new Vector3(1.7f, .06f, -1.72f)), rack.eulerAngles.y + 180);
                    var cameraInRackSpace = rack.InverseTransformPoint(camera.transform.position);
                    check(cameraInRackSpace.z < -.72f, "Team " + counter.team + " camera stays in front of the stocked shelves at " + cameraInRackSpace);

                    // The follow pivot itself overlaps the shelf after a tight turn or respawn.
                    app.PlaceActor(app.LocalSlot, rack.TransformPoint(new Vector3(1.7f, .06f, -.62f)), rack.eulerAngles.y + 180);
                    check(rack.InverseTransformPoint(camera.transform.position).z < -.72f,
                        "Team " + counter.team + " camera escapes an initially overlapping shelf at " + rack.InverseTransformPoint(camera.transform.position));

                    app.PlaceActor(app.LocalSlot, room.TransformPoint(new Vector3(8.8f, .06f, 4.36f)), room.eulerAngles.y + 180);
                    var atWall = room.InverseTransformPoint(camera.transform.position);
                    check(atWall.z < 4.68f && camera.transform.position.y > player.Puppet.HeadSocket.position.y + .12f,
                        "Team " + counter.team + " tight-wall view clears the player's head and rear wall at " + atWall);
                }
            }
            finally
            {
                app.PlaceActor(app.LocalSlot, original, facing);
                camera.SetView(yaw, pitch);
            }
        }

        static void WriteCounterFrame(string folder,string name)
        {
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            try {File.WriteAllBytes(Path.Combine(folder,name),image.EncodeToPNG());}
            finally {Destroy(image);}
        }
    }
}
#endif
