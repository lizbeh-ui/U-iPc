using UnityEngine;
namespace PcFixLab
{
    public sealed class OrbitCameraRig : MonoBehaviour
    {
        float yaw,pitch,distance;Vector3 previousMouse;
        public void ResetView(){yaw=-20;pitch=48;distance=6.2f;previousMouse=Input.mousePosition;}
        public void Move(Camera camera,Vector3 target,bool allowInput)
        {
            Vector3 delta=Input.mousePosition-previousMouse;previousMouse=Input.mousePosition;
            if(allowInput)
            {if(Input.GetMouseButton(1)&&!Input.GetMouseButtonDown(1)){yaw+=delta.x*.22f;pitch=Mathf.Clamp(pitch-delta.y*.22f,24,76);}
             distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*.38f,3.6f,8.5f);}
            float a=yaw*Mathf.Deg2Rad,b=pitch*Mathf.Deg2Rad;
            camera.transform.position=target+new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Cos(a)*Mathf.Cos(b))*distance;
            camera.transform.LookAt(target);
        }
    }
}
