using System;
using UnityEngine;
namespace PcFixLab
{
    public sealed class PartPlacementController : MonoBehaviour
    {
        RepairGame game;RepairablePart held;MountZone zone;Rigidbody body;Vector3 origin;
        Material material;bool dragging;
        public bool Active=>held!=null;
        public int TriggerEntries {get;private set;}
        public void Initialize(RepairGame owner){Cancel();game=owner;}
        public bool Begin(RepairablePart part)
        {
            Cancel();
            if(game.Session==null||part==null||game.Session.Connected||game.Session.Powered||!game.Session.CoverOpen||!part.Condition.CanPerform(RepairAction.Reinstall))return false;
            held=part;origin=part.transform.position;game.World.DraggingPart=part;
            body=part.GetComponent<Rigidbody>();if(body==null)body=part.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var target=new GameObject("Zona de montaje · "+part.Kind);target.transform.SetParent(game.World.transform);target.transform.position=part.MountedPosition+Vector3.up*.12f;
            zone=target.AddComponent<MountZone>();zone.Configure(part.Kind);
            zone.PartEntered+=p=>{if(p.Kind==zone.Kind)game.ShowNotice("Zona de montaje detectada. Suelta el clic para asentar la pieza.");};
            var sensor=target.AddComponent<BoxCollider>();sensor.isTrigger=true;sensor.size=new Vector3(.66f,.65f,.70f);
            material=new Material(Shader.Find("Sprites/Default"));material.color=new Color(.3f,1,.7f);
            var outline=target.AddComponent<LineRenderer>();outline.sharedMaterial=material;outline.widthMultiplier=.018f;outline.positionCount=5;outline.useWorldSpace=false;
            outline.SetPositions(new[]{new Vector3(-.34f,-.1f,-.36f),new Vector3(.34f,-.1f,-.36f),new Vector3(.34f,-.1f,.36f),new Vector3(-.34f,-.1f,.36f),new Vector3(-.34f,-.1f,-.36f)});
            dragging=false;return true;
        }
        public void Tick(bool canWork,bool overUi)
        {
            if(!Active)return;
            if(!canWork||game.Session.Connected||!game.Session.CoverOpen){Cancel();return;}
            if(Input.GetMouseButtonDown(0)&&!overUi)dragging=true;
            if(dragging&&Input.GetMouseButton(0)&&!overUi)
            {var plane=new Plane(Vector3.up,held.MountedPosition);var ray=game.World.SceneCamera.ScreenPointToRay(Input.mousePosition);if(plane.Raycast(ray,out float distance)){Vector3 p=ray.GetPoint(distance);p.x=Mathf.Clamp(p.x,-2.8f,2.8f);p.z=Mathf.Clamp(p.z,-1.65f,1.65f);body.MovePosition(p);}}
            if(dragging&&Input.GetMouseButtonUp(0))CompleteDrop();
        }
        public void MoveForVerification(Vector3 position){if(held!=null)body.position=position;}
        public bool CompleteDrop()
        {
            if(!Active)return false;var part=held;bool accepted=zone.Accepts(part);TriggerEntries+=zone.EnterCount;
            Cancel();if(accepted)return game.InstallPhysically(part);
            game.ShowNotice("Fuera de la zona de montaje. Vuelve a intentarlo; no se consumió ninguna pieza.");return false;
        }
        public void Cancel()
        {
            if(held!=null)held.transform.position=origin;
            if(game!=null&&game.World!=null)game.World.DraggingPart=null;
            held=null;dragging=false;if(zone!=null)Destroy(zone.gameObject);zone=null;if(material!=null)Destroy(material);material=null;
        }
        void OnDestroy(){Cancel();}
    }
}
